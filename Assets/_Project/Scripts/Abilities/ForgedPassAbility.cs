using System;
using HistoryGame.Interactables;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 위조 통행증 (변장 요원). 변장한 채 검문소 초소에 위조 통행증을 보여 주고, 시간 안에 검문 구역을 지나간다.
    /// 통행증은 보여 줄 때 그 검문소의 관할로 만든다. 한 장씩 쓰며 장수는 도구 칸에 보인다.
    /// duration = 통과 허가 시간(초)
    ///
    /// 위조 서류는 확률로 들킨다 (2026-12-12 확정, 특수기술·아이템 문서 5-2).
    ///  - 시작값: 일반 검문 10%, 밀정이 보는 검문 40%
    ///  - 관할 언어를 하면 −5, 변장 중 −5, 헌병이 의심 중이면 +15, 전달물을 몸에 지니면 +10, 근처 경보 중이면 +20
    ///  - 최소 0%, 최대 80%. 화면에는 위험 3단계(낮음·보통·높음)로만 보인다
    ///  - 들키면 위조 통행증을 빼앗기고, 헌병이 수색 단계로 쫓아온다 (바로 붙잡히지는 않음)
    /// </summary>
    public class ForgedPassAbility : HeroAbility
    {
        /// <summary>위조 통행증이 들켰을 때 (유닛). 감시 카드(변장·가명 칸)가 듣는다</summary>
        public static event Action<Unit> ForgeryDetected;

        [SerializeField, Tooltip("일반 검문에서 들킬 확률(%)")]
        float baseRisk = 10f;

        [SerializeField, Tooltip("밀정이 보는 검문에서 들킬 확률(%)")]
        float spyRisk = 40f;

        [SerializeField, Tooltip("관할 언어(일본어·중국어)를 하는가. 윤서진은 한다")]
        bool speaksLanguage = true;

        public override string ToolName => "위조 통행증";
        protected override int DefaultCharges => 2;
        public override string ExecuteAnim => AnimNames.ShowPass;
        public override ChannelAnim ChannelAnim => ChannelAnim.Talk;

        public override bool CanUse(out string reason)
        {
            if (!base.CanUse(out reason))
                return false;
            if (!unit.IsDisguised)
            {
                reason = "변장해야 통행증을 보여 줄 수 있습니다";
                return false;
            }
            return true;
        }

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            if (!target.Checkpoint.IsManned)
            {
                reason = "검문하는 헌병이 없습니다";
                return false;
            }
            return true;
        }

        /// <summary>이 검문소에 지금 위조 통행증을 내면 들킬 확률(%)</summary>
        public float RiskAt(Checkpoint checkpoint)
        {
            if (checkpoint == null)
                return 0f;
            float risk = checkpoint.SpyWatching ? spyRisk : baseRisk;
            if (speaksLanguage && checkpoint.Jurisdiction != Jurisdiction.RussianRailway)
                risk -= 5f;
            // 감시 카드 보정 (하얼빈부터. MVP는 0)
            float surveillance = 0f;
            bool disguiseReused = false;
            var card = unit.GetComponent<SurveillanceCard>();
            if (card != null)
                surveillance = card.ForgeryRiskBonus(checkpoint.SpyWatching, out disguiseReused);

            if (unit.IsDisguised && !disguiseReused)
                risk -= 5f;
            risk += surveillance;
            if (checkpoint.GuardsSuspicious)
                risk += 15f;
            if (unit.CarriesDocuments)
                risk += 10f;
            if (checkpoint.AreaAlarmed)
                risk += 20f;
            return Mathf.Clamp(risk, 0f, 80f);
        }

        /// <summary>위험 3단계: 0 낮음(0~10%) / 1 보통(11~30%) / 2 높음(31% 이상)</summary>
        public static int RiskLevel(float percent) => percent <= 10f ? 0 : percent <= 30f ? 1 : 2;

        public static string RiskLabel(int level) => level switch { 0 => "낮음", 1 => "보통", _ => "높음" };

        protected override void OnExecute(AbilityTarget target)
        {
            var checkpoint = target.Checkpoint;
            float risk = RiskAt(checkpoint);
            float roll = checkpoint.NextRoll();

            if (roll < risk)
            {
                // 들켰다: 위조 통행증은 이미 한 장 줄었다(빼앗김)
                checkpoint.ReportForgery(unit);
                ForgeryDetected?.Invoke(unit);
                BodySearch.Apply(unit, null); // 검문 경비는 이미 쫓기 시작했다 (ReportForgery)
                Hero.Announce(unit, $"{checkpoint.DisplayName}: 위조 통행증이 들켰다! 빼앗기고 헌병이 쫓아온다");
                return;
            }

            unit.GrantPass(data.duration);
            checkpoint.RequestFrisk(unit); // 통과해도 몸수색은 받는다 (결정 기록 12-18)
            Hero.Announce(unit, $"{checkpoint.DisplayName}: 위조 통행증({JurisdictionInfo.Name(checkpoint.Jurisdiction)}용)이 통했다 — {data.duration:0}초 안에 지나가세요");
        }
    }
}
