using HistoryGame.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 업기·내려놓기 (침투 요원). 포박한 적을 어깨에 메고 옮긴다.
    /// 다른 적에게 발견되면 풀려나므로, 그림자 구역이나 눈에 안 띄는 곳에 숨긴다.
    /// 업는 동안 느려지고, 변장했어도 수상하게 보인다. 다시 누르면 앞에 내려놓는다.
    /// </summary>
    public class CarryAbility : HeroAbility
    {
        [SerializeField, Tooltip("업고 있을 때 이동 속도 배율")]
        float carrySpeedMultiplier = 0.6f;

        [SerializeField, Tooltip("업은 몸의 위치 (영웅 기준)")]
        Vector3 carryOffset = new(0f, 0.9f, 0f);

        EnemyController carried;

        public EnemyController Carried => carried;
        public override bool IsActive => carried != null;
        public override AbilityTargetType TargetType => carried != null ? AbilityTargetType.Self : AbilityTargetType.Enemy;
        public override float CurrentCost => 0f;

        protected override void Update()
        {
            base.Update();

            // 붙잡히면 떨어뜨린다
            if (carried != null && unit.IsCaptured)
                Drop();
        }

        public override bool IsValidTarget(AbilityTarget target, out string reason)
        {
            if (carried != null)
            {
                reason = null;
                return true; // 내려놓기
            }

            if (!base.IsValidTarget(target, out reason))
                return false;
            if (target.Enemy.State != AlertState.TiedUp)
            {
                reason = "포박한 적만 업을 수 있습니다";
                return false;
            }
            if (target.Enemy.IsCarried)
            {
                reason = "이미 누가 업고 있습니다";
                return false;
            }
            return true;
        }

        protected override void OnExecute(AbilityTarget target)
        {
            if (carried != null)
            {
                Drop();
                return;
            }

            carried = target.Enemy;
            carried.PickUp(transform, carryOffset);
            unit.SetCarrying(true, carrySpeedMultiplier);
        }

        void Drop()
        {
            if (carried == null)
                return;

            Vector3 spot = transform.position + transform.forward * 0.9f;
            float groundY = transform.position.y - 1f;
            if (NavMesh.SamplePosition(spot, out var hit, 2f, NavMesh.AllAreas))
            {
                spot = hit.position;
                groundY = hit.position.y;
            }
            spot.y = groundY;

            carried.PutDown(spot, transform.eulerAngles.y + 90f);
            carried = null;
            unit.SetCarrying(false, 1f);
        }
    }
}
