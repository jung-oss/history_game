using HistoryGame.Units;
using HistoryGame.Enemies;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 시선 끌기 (변장 요원). 변장한 채 적에게 말을 걸어 잠시 자기 쪽만 보게 한다.
    /// 그동안 동료가 적의 등 뒤로 지나가거나 기절시킬 수 있다.
    /// duration = 적이 말에 붙잡혀 있는 시간(초)
    /// </summary>
    public class DistractAbility : HeroAbility
    {
        public override string ExecuteAnim => AnimNames.Talk;

        public override bool CanUse(out string reason)
        {
            if (!base.CanUse(out reason))
                return false;
            if (!unit.IsDisguised)
            {
                reason = "변장해야 말을 걸 수 있습니다";
                return false;
            }
            return true;
        }

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            if (!target.Enemy.CanBeDistracted)
            {
                reason = "지금은 말을 걸 수 없는 상대입니다";
                return false;
            }
            if (target.Enemy.Data.seesThroughDisguise)
            {
                reason = "밀정은 변장을 알아봅니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            target.Enemy.Distract(transform, data.duration);
        }
    }
}
