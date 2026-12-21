using HistoryGame.Units;
namespace HistoryGame.Abilities
{
    /// <summary>
    /// 변장 (변장 요원). 켜면 순사·헌병이 의심하지 않는다. 밀정은 알아본다.
    /// 변장 중 웅크리면 수상하게 보여 의심받는다. 다시 누르면 끈다(기력 없음).
    /// duration = 변장이 유지되는 시간(초)
    /// </summary>
    public class DisguiseAbility : HeroAbility
    {
        float timeLeft;

        public override bool IsActive => unit != null && unit.IsDisguised;
        public float TimeLeft => IsActive ? timeLeft : 0f;
        public override float CurrentCost => IsActive ? 0f : base.CurrentCost;
        public override string ExecuteAnim => AnimNames.Disguise;

        protected override void Update()
        {
            base.Update();
            if (!IsActive)
                return;

            timeLeft -= UnityEngine.Time.deltaTime;
            if (timeLeft <= 0f)
                unit.SetDisguised(false);
        }

        protected override void OnExecute(AbilityTarget target)
        {
            if (IsActive)
            {
                unit.SetDisguised(false);
                return;
            }

            unit.SetCrouched(false);
            unit.SetDisguised(true, data.displayName); // 변장 이름 = 능력 데이터의 이름 (감시 카드에 기록)
            timeLeft = data.duration;
        }
    }
}
