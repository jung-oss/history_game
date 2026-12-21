using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 밧줄 걸기 (강태오, 능력·이동 설계 6·8절). 밧줄 자리(TraversalPoint 6) 끝 가까이를 고르면
    /// 걸어가서 걸고, 그 뒤로 누구나 오르내린다. 적이 밧줄 끝을 보면 끊기니 다시 걸어야 한다.
    /// HeroData.canHangRope가 켜진 인물에게, 맵에 밧줄 자리가 있으면 Hero가 스스로 붙인다(씬에 손으로 붙이지 않음).
    /// 수치: Resources/Abilities/Ability_Rope 데이터(기력·재사용·시전 시간·거리).
    /// </summary>
    public class RopeAbility : HeroAbility
    {
        [SerializeField, Tooltip("고른 곳에서 이 거리(m) 안의 밧줄 자리 끝을 찾는다")]
        float pickRadius = 3f;

        TraversalPoint pending;

        public override ChannelAnim ChannelAnim => ChannelAnim.RopeThrow; // ③ HG@Rope_Throw 2초 (던지기 포함이라 ExecuteAnim 없음)

        protected override void Awake()
        {
            if (data == null)
                data = Resources.Load<AbilityData>("Abilities/Ability_Rope");
            base.Awake();
        }

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            pending = FindRopePoint(target.Point);
            if (pending == null)
            {
                reason = "밧줄을 걸 자리가 없습니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            var point = pending != null ? pending : FindRopePoint(target.Point);
            pending = null;
            if (point != null)
                point.HangRope();
        }

        /// <summary>그 지점 가까이에 끝이 있는, 아직 밧줄이 없는 밧줄 자리</summary>
        TraversalPoint FindRopePoint(Vector3 at)
        {
            TraversalPoint best = null;
            float bestDist = pickRadius;
            foreach (var p in TraversalPoint.All)
            {
                if (p.Kind != TraversalKind.Rope || p.Open || !p.TryGetEnds(out var a, out var b))
                    continue;
                float d = Mathf.Min(Vector3.Distance(at, a), Vector3.Distance(at, b));
                if (d <= bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            return best;
        }
    }
}
