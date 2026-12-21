using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 개 먹이 던지기 (누구나, 적 유닛 문서 4절). 주운 먹이(Unit.DogFood)를 한 개씩 던진다.
    /// 떨어진 곳 둘레의 개가 와서 먹고, 먹는 동안 보지도 듣지도 못한다 (DogFoodBait).
    /// 먹이를 줍는 맵(ItemPickup 개 먹이가 있는 씬)에서는 Hero가 스스로 붙이므로 씬에 손으로 붙이지 않는다.
    /// 수치: 던지는 거리·기력·재사용은 Resources/Abilities/Ability_DogFood 데이터, 개가 오는 반지름·먹는 시간은 StealthRules.
    /// </summary>
    public class DogFoodAbility : HeroAbility
    {
        public override string ToolName => "개 먹이";
        public override string ExecuteAnim => AnimNames.Throw;

        protected override void Awake()
        {
            if (data == null)
                data = Resources.Load<AbilityData>("Abilities/Ability_DogFood");
            base.Awake();
        }

        public override bool CanUse(out string reason)
        {
            if (!base.CanUse(out reason))
                return false;
            if (unit.DogFood <= 0)
            {
                reason = "개 먹이가 없습니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            unit.DogFood -= 1;
            Vector3 from = transform.position + Vector3.up * 0.8f;
            DogFoodBait.Launch(from, target.Point);
        }
    }
}
