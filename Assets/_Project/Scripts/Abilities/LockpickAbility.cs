using HistoryGame.Units;
namespace HistoryGame.Abilities
{
    /// <summary>
    /// 자물쇠 따기 (침투 요원). 잠긴 문을 연다. 시전 시간이 걸린다.
    /// </summary>
    public class LockpickAbility : HeroAbility
    {
        public override ChannelAnim ChannelAnim => ChannelAnim.Lockpick;

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            if (!target.Door.IsLocked)
            {
                reason = "잠겨 있지 않은 문입니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            target.Door.Unlock();
        }
    }
}
