using HistoryGame.Units;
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

        // 소방관식 업기 (③ 12-16): 업힌 적의 엉덩이(오브젝트 중심)가 업는 사람 어깨 높이·몸 중심선 위에 온다.
        // 회전(Z축 90도, 머리가 왼쪽)은 EnemyController.PickUp이 정하고 바꾸지 않는다.
        // 예전 carryOffset(영웅 중심 기준 0.9)과 이름을 달리해, 씬에 저장된 옛 값 대신 새 기본값을 쓴다.
        [SerializeField, Tooltip("업힌 적 엉덩이의 위치. 업는 사람 발밑 기준(m). 떠 보이거나 몸에 파묻히면 y만 고친다 (키 1.72m 기준 어깨 약 1.45)")]
        Vector3 carriedHipFromFeet = new(0f, 1.45f, 0f);

        EnemyController carried;

        public EnemyController Carried => carried;
        public override bool IsActive => carried != null;
        public override AbilityTargetType TargetType => carried != null ? AbilityTargetType.Self : AbilityTargetType.Enemy;
        public override float CurrentCost => 0f;
        public override string ExecuteAnim => AnimNames.PickUp;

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
            // 영웅 오브젝트 중심은 발밑보다 NavMeshAgent 바닥 띄움만큼 위에 있다
            float feetToCenter = transform.position.y - unit.FootPosition.y;
            var localOffset = carriedHipFromFeet - new Vector3(0f, feetToCenter / Mathf.Max(0.01f, transform.lossyScale.y), 0f);
            carried.PickUp(transform, localOffset);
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
