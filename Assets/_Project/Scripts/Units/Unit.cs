using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace HistoryGame.Units
{
    /// <summary>
    /// 모든 조작 가능 유닛(영웅, 협력자)의 공통 부분:
    /// 주인, 선택 상태, NavMesh 이동, 웅크림·변장·붙잡힘 상태, 적에게 보이는 정도.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Unit : MonoBehaviour
    {
        static readonly List<Unit> all = new();

        /// <summary>현재 씬에서 활성화된 모든 유닛.</summary>
        public static IReadOnlyList<Unit> All => all;

        /// <summary>유닛이 붙잡혔을 때</summary>
        public static event Action<Unit> Captured;

        /// <summary>붙잡힌 유닛이 구출되었을 때</summary>
        public static event Action<Unit> Released;

        /// <summary>구출 제한 시간이 지났을 때 (작전 실패)</summary>
        public static event Action<Unit> CaptureTimedOut;

        [SerializeField] string displayName = "요원";

        [SerializeField, Tooltip("이 유닛을 조작하는 플레이어. 0 = 1P, 1 = 2P")]
        int ownerIndex;

        [SerializeField, Tooltip("비워 두면 발밑에 초록 원판을 자동으로 만든다")]
        GameObject selectionMarker;

        [Header("웅크림")]
        [SerializeField, Tooltip("웅크렸을 때 이동 속도 배율")]
        float crouchSpeedMultiplier = 0.5f;

        [SerializeField, Tooltip("웅크렸을 때 적에게 보이는 정도 (1 = 보통). 그림자 안에서는 0")]
        float crouchDetectability = 0.5f;

        [Header("붙잡힘")]
        [SerializeField, Tooltip("붙잡힌 뒤 이 시간(초) 안에 구출하지 못하면 작전 실패")]
        float rescueTimeLimit = 30f;

        NavMeshAgent agent;
        float normalSpeed;
        float carrySpeedMultiplier = 1f;
        float environmentSpeedMultiplier = 1f;
        bool timedOut;

        public string DisplayName => displayName;
        public int OwnerIndex => ownerIndex;
        public bool IsSelected { get; private set; }
        public bool IsCrouched { get; private set; }
        public bool IsDisguised { get; private set; }
        public bool IsCaptured { get; private set; }

        /// <summary>쓰러진 적을 업고 있는가</summary>
        public bool IsCarrying { get; private set; }
        public float CaptureTimeLeft { get; private set; }
        public bool InShadow => ShadowZone.Contains(transform.position);

        /// <summary>안전 구역(이륭양행 안 등)에 있는가. 안에서는 적에게 보이지 않는다</summary>
        public bool InSafeZone => SafeZone.Contains(transform.position);

        /// <summary>얼음 위에서 미끄러워 느려진 상태인가 (뱃사공이 가까이 있으면 아님)</summary>
        public bool SlowedOnIce => environmentSpeedMultiplier < 0.99f;

        /// <summary>기밀문서를 갖고 있는가</summary>
        public bool CarriesDocuments { get; set; }

        /// <summary>검문소 통행증이 유효한 남은 시간(초)</summary>
        public float PassTimeLeft { get; private set; }
        public bool HasPass => PassTimeLeft > 0f;

        /// <summary>적에게서 빼앗은 열쇠 수 (잠긴 문 하나에 하나씩 쓴다)</summary>
        public int Keys { get; set; }

        /// <summary>밀정 수첩을 빼앗았는가</summary>
        public bool HasSpyNotebook { get; set; }

        /// <summary>
        /// 적에게 얼마나 잘 보이는가. 1 = 보통, 0 = 안 보임.
        /// 변장은 적 종류(밀정 여부)에 따라 다르므로 적 쪽에서 따로 판단한다.
        /// </summary>
        public float Detectability
        {
            get
            {
                if (IsCaptured || InSafeZone)
                    return 0f;
                if (IsCrouched)
                    return InShadow ? 0f : crouchDetectability;
                return 1f;
            }
        }

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            normalSpeed = agent.speed;
            if (selectionMarker == null)
                selectionMarker = CreateDefaultMarker();
            SetSelected(false);
        }

        void OnEnable() => all.Add(this);

        void OnDisable()
        {
            all.Remove(this);
            SetSelected(false);
        }

        void Update()
        {
            if (PassTimeLeft > 0f)
                PassTimeLeft = Mathf.Max(0f, PassTimeLeft - Time.deltaTime);

            // 얼음 위 속도 (뱃사공이 가까이 있으면 보통 속도)
            float env = IceZone.SpeedMultiplierAt(transform.position);
            if (!Mathf.Approximately(env, environmentSpeedMultiplier))
            {
                environmentSpeedMultiplier = env;
                ApplySpeed();
            }

            if (!IsCaptured || timedOut)
                return;

            CaptureTimeLeft -= Time.deltaTime;
            if (CaptureTimeLeft <= 0f)
            {
                CaptureTimeLeft = 0f;
                timedOut = true;
                CaptureTimedOut?.Invoke(this);
            }
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (selectionMarker != null)
                selectionMarker.SetActive(selected);
        }

        /// <summary>목적지로 이동한다. 붙잡혔거나 근처에 걸을 수 있는 곳이 없으면 false.</summary>
        public bool MoveTo(Vector3 destination)
        {
            if (IsCaptured || !agent.isOnNavMesh)
                return false;

            if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
                return true;
            }
            return false;
        }

        /// <summary>
        /// 게임패드 스틱으로 직접 움직인다. direction은 땅과 평행한 방향(길이 0~1 = 속도 비율).
        /// NavMesh 밖으로는 나가지 않는다.
        /// </summary>
        public void MoveDirect(Vector3 direction)
        {
            if (IsCaptured || !agent.isOnNavMesh)
                return;

            direction.y = 0f;
            direction = Vector3.ClampMagnitude(direction, 1f);
            if (agent.hasPath)
                agent.ResetPath();

            agent.Move(direction * (agent.speed * Time.deltaTime));
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(direction), 720f * Time.deltaTime);
        }

        public void Stop()
        {
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }

        /// <summary>평소 이동 속도 설정 (영웅 데이터에서 부른다)</summary>
        public void SetMoveSpeed(float speed)
        {
            normalSpeed = speed;
            ApplySpeed();
        }

        public void SetCrouched(bool crouched)
        {
            IsCrouched = crouched && !IsCaptured;
            ApplySpeed();
        }

        /// <summary>업기 상태와 그때 속도 배율</summary>
        public void SetCarrying(bool carrying, float speedMultiplier)
        {
            IsCarrying = carrying;
            carrySpeedMultiplier = carrying ? speedMultiplier : 1f;
            ApplySpeed();
        }

        /// <summary>검문소 통행증을 받는다 (위조 통행증 능력)</summary>
        public void GrantPass(float seconds) => PassTimeLeft = Mathf.Max(PassTimeLeft, seconds);

        public void SetDisguised(bool disguised)
        {
            IsDisguised = disguised && !IsCaptured;
        }

        /// <summary>적에게 붙잡힌다. 제한 시간 안에 동료가 구출해야 한다.</summary>
        public void Capture()
        {
            if (IsCaptured)
                return;

            IsCaptured = true;
            CaptureTimeLeft = rescueTimeLimit;
            timedOut = false;
            Stop();
            IsCrouched = false;
            IsDisguised = false;
            ApplySpeed();
            Captured?.Invoke(this);
        }

        /// <summary>동료가 구출한다.</summary>
        public void Release()
        {
            if (!IsCaptured)
                return;

            IsCaptured = false;
            timedOut = false;
            Released?.Invoke(this);
        }

        void ApplySpeed()
        {
            float speed = IsCrouched ? normalSpeed * crouchSpeedMultiplier : normalSpeed;
            agent.speed = speed * carrySpeedMultiplier * environmentSpeedMultiplier;
        }

        GameObject CreateDefaultMarker()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "SelectionMarker";
            Destroy(marker.GetComponent<Collider>());

            // 발밑 높이 계산: 유닛 모양(Renderer)의 가장 낮은 곳
            float footY = -1f;
            var body = GetComponent<Renderer>();
            if (body != null)
                footY = body.bounds.min.y - transform.position.y;

            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = new Vector3(0f, footY / Mathf.Max(0.001f, transform.lossyScale.y) + 0.02f, 0f);
            marker.transform.localScale = new Vector3(1.4f, 0.01f, 1.4f);
            marker.GetComponent<Renderer>().material.color = new Color(0.3f, 0.9f, 0.4f);
            return marker;
        }
    }
}
