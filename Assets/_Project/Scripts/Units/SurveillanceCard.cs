using System;
using HistoryGame.Abilities;
using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 감시 카드 (역사 장치 A, 결정 기록 2026-12-18). 요원마다 한 장, 일제 경찰이 그 요원에 대해 적어 둔 것.
    /// Hero가 스스로 붙이므로 씬에 손으로 붙이지 않는다.
    ///
    /// 칸이 차는 때 (수치는 SpycraftRules):
    ///  1 인상착의 — 수색 단계 이상인 적에게 3초 넘게 계속 보임
    ///  2 변장     — 변장 중 간파(적이 알아보고 경보)되거나 위조 통행증이 들킴. 그 변장 이름을 기록
    ///  3 가명     — 위조 통행증을 빼앗기거나 붙잡힘
    ///  4 사진     — 한 미션에서 두 번째로 붙잡힘 (하얼빈부터, photoSlotEnabled)
    /// MVP: 칸이 차면 SlotFilled 신호만 보낸다(⑤ 결과 화면이 받음). 저장과 효과는 하얼빈부터(effectsEnabled).
    /// 지금은 미션(씬)마다 빈 카드로 시작한다 — 미션을 넘어 이어 가는 저장은 ⑤가 이 값을 읽고 써서 한다.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public class SurveillanceCard : MonoBehaviour
    {
        /// <summary>칸이 찼을 때 (요원, 칸, 덧붙임 — 변장 칸이면 변장 이름, 아니면 빈 글)</summary>
        public static event Action<Hero, SurveillanceSlot, string> SlotFilled;

        Hero hero;
        Unit unit;
        readonly bool[] filled = new bool[5]; // 1~4 칸을 쓴다
        float seenTimer;
        int capturesThisMission;

        /// <summary>변장 칸에 기록된 변장 이름 (없으면 빈 글)</summary>
        public string RecordedDisguise { get; private set; } = "";

        public Hero Hero => hero;

        static SpycraftRules Rules => SpycraftRules.Current;

        void Awake()
        {
            hero = GetComponent<Hero>();
            unit = GetComponent<Unit>();
        }

        void OnEnable()
        {
            Unit.DisguiseBlown += OnDisguiseBlown;
            Unit.Captured += OnCaptured;
            ForgedPassAbility.ForgeryDetected += OnForgeryDetected;
        }

        void OnDisable()
        {
            Unit.DisguiseBlown -= OnDisguiseBlown;
            Unit.Captured -= OnCaptured;
            ForgedPassAbility.ForgeryDetected -= OnForgeryDetected;
        }

        /// <summary>그 칸이 찼는가</summary>
        public bool IsFilled(SurveillanceSlot slot)
        {
            int i = (int)slot;
            return i > 0 && i < filled.Length && filled[i];
        }

        /// <summary>찬 칸 수</summary>
        public int FilledCount
        {
            get
            {
                int n = 0;
                for (int i = 1; i < filled.Length; i++)
                    if (filled[i])
                        n++;
                return n;
            }
        }

        void Update()
        {
            if (IsFilled(SurveillanceSlot.Appearance) || unit.IsCaptured)
            {
                seenTimer = 0f;
                return;
            }

            if (SeenByAlertedEnemy())
            {
                seenTimer += Time.deltaTime;
                if (seenTimer > Rules.appearanceSeconds)
                    Fill(SurveillanceSlot.Appearance, "");
            }
            else
            {
                seenTimer = 0f; // "계속" 보여야 한다
            }
        }

        bool SeenByAlertedEnemy()
        {
            int min = (int)Rules.appearanceMinState;
            foreach (var e in EnemyController.All)
            {
                if (e == null || e.SeenUnit != unit)
                    continue;
                int s = (int)e.State;
                // 경계 단계는 순찰 → 의심 → 수색 → 경보 순서. 대화 중·기절 등은 세지 않는다
                if (s >= min && s <= (int)AlertState.Alarm)
                    return true;
            }
            return false;
        }

        void OnDisguiseBlown(Unit who, string disguiseName)
        {
            if (who != unit)
                return;
            Fill(SurveillanceSlot.Disguise, disguiseName ?? "");
        }

        void OnForgeryDetected(Unit who)
        {
            if (who != unit)
                return;
            // 위조 통행증은 변장 중에만 낼 수 있다 → 변장도 함께 기록
            if (unit.IsDisguised || !string.IsNullOrEmpty(unit.DisguiseName))
                Fill(SurveillanceSlot.Disguise, unit.DisguiseName ?? "");
            Fill(SurveillanceSlot.Alias, "");
        }

        void OnCaptured(Unit who)
        {
            if (who != unit)
                return;
            capturesThisMission++;
            Fill(SurveillanceSlot.Alias, "");
            if (Rules.photoSlotEnabled && capturesThisMission >= Rules.photoCaptureCount)
                Fill(SurveillanceSlot.Photo, "");
        }

        void Fill(SurveillanceSlot slot, string detail)
        {
            if (slot == SurveillanceSlot.Photo && !Rules.photoSlotEnabled)
                return;
            int i = (int)slot;
            if (filled[i])
                return;
            filled[i] = true;
            if (slot == SurveillanceSlot.Disguise)
                RecordedDisguise = detail ?? "";
            SlotFilled?.Invoke(hero, slot, detail ?? "");
        }

        /// <summary>
        /// 저장에서 되살릴 때(⑤, 하얼빈부터) 칸을 채운다. 신호는 보내지 않는다.
        /// </summary>
        public void Restore(SurveillanceSlot slot, string detail)
        {
            int i = (int)slot;
            if (i <= 0 || i >= filled.Length)
                return;
            filled[i] = true;
            if (slot == SurveillanceSlot.Disguise)
                RecordedDisguise = detail ?? "";
        }

        // ───────── 효과 (하얼빈부터. effectsEnabled가 꺼져 있으면 모두 0·1) ─────────

        /// <summary>
        /// 위조 통행증 발각 확률에 더할 감시 보정(%p). 합계는 maxSurveillanceRisk까지.
        /// disguiseReused가 true면 부르는 쪽은 변장 보정(−5%p)을 빼지 않는다 — 그 대신 이 값에 +5%p가 들어 있다.
        /// </summary>
        public float ForgeryRiskBonus(bool spyWatching, out bool disguiseReused)
        {
            disguiseReused = false;
            var r = Rules;
            if (!r.effectsEnabled)
                return 0f;

            float bonus = 0f;
            if (IsFilled(SurveillanceSlot.Disguise) && unit.IsDisguised &&
                !string.IsNullOrEmpty(RecordedDisguise) && unit.DisguiseName == RecordedDisguise)
            {
                disguiseReused = true;
                bonus += r.reusedDisguiseRisk;
            }
            if (IsFilled(SurveillanceSlot.Alias))
                bonus += r.aliasRisk;
            if (IsFilled(SurveillanceSlot.Photo))
                bonus += spyWatching ? r.photoSpyRisk : r.photoGeneralRisk;
            return Mathf.Min(bonus, r.maxSurveillanceRisk);
        }

        /// <summary>이 적의 의심이 오르는 속도 배율 (인상착의 칸 + 신분 간파 적일 때만 1보다 큼)</summary>
        public float SuspicionMultiplier(EnemyData enemy)
        {
            var r = Rules;
            if (!r.effectsEnabled || enemy == null || !enemy.seesThroughDisguise)
                return 1f;
            return IsFilled(SurveillanceSlot.Appearance) ? r.spySuspicionMultiplier : 1f;
        }
    }
}
