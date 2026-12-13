namespace HistoryGame.Abilities
{
    /// <summary>
    /// 위조 통행증 (변장 요원). 변장한 채 검문소 초소에 통행증을 보여 주고 시간 안에 검문 구역을 지나간다.
    /// 통행증은 이 요원에게만 유효하다. 동료는 다른 길(언 강)로 건너야 한다.
    /// duration = 통행증이 유효한 시간(초)
    /// </summary>
    public class ForgedPassAbility : HeroAbility
    {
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

        protected override void OnExecute(AbilityTarget target)
        {
            unit.GrantPass(data.duration);
        }
    }
}
