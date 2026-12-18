using HistoryGame.Units;
namespace HistoryGame.Abilities
{
    /// <summary>
    /// 기절 (침투 요원). 나를 보고 있지 않은 적에게 다가가 기절시킨다.
    /// 경보 중인 적이나 나를 보고 있는 적에게는 쓸 수 없다.
    /// duration = 적이 기절해 있는 시간(초). 깨어나면 그 자리를 수색한다 → 포박으로 묶어 두자.
    /// </summary>
    public class KnockoutAbility : HeroAbility
    {
        public override string ExecuteAnim => AnimNames.Strike;

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (!base.IsValidTarget(target, out reason))
                return false;
            if (target.Enemy.IsAnimal)
            {
                reason = "동물은 해치지 않습니다";
                return false;
            }
            if (!target.Enemy.IsConscious)
            {
                reason = "이미 쓰러져 있습니다";
                return false;
            }
            if (!target.Enemy.CanBeKnockedOutBy(unit))
            {
                reason = "나를 보고 있는 적은 기절시킬 수 없습니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            target.Enemy.KnockOut(data.duration);
        }
    }
}
