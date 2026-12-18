using HistoryGame.Enemies;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 포박 (침투 요원). 기절한 적을 묶어 깨어나지 못하게 한다. 시전 시간이 걸린다.
    /// </summary>
    public class TieUpAbility : HeroAbility
    {
        public override string ToolName => "포박 끈"; // 무제한

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            if (target.Enemy.State != AlertState.Unconscious)
            {
                reason = "기절한 적만 묶을 수 있습니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            target.Enemy.TieUp();
        }
    }
}
