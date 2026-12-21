using System;
using System.Collections.Generic;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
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

        /// <summary>
        /// 선택이 바뀌었을 때 (유닛, 지금 선택됐는가). HUD 신호 — ⑤가 듣는다.
        /// 어느 플레이어의 선택인지는 unit.OwnerIndex(0 = 1P, 1 = 2P).
        /// </summary>
        public static event Action<Unit, bool> SelectionChanged;

        /// <summary>
        /// 소지품·전달물이 바뀌었을 때 (진짜 통행증, 열쇠, 밀정 수첩, 기밀문서). HUD 신호 — ⑤가 듣는다.
        /// 바뀐 뒤의 값은 unit.Passes, Keys, HasSpyNotebook, CarriesDocuments, HasCipherGrid, DogFood로 읽는다.
        /// </summary>
        public static event Action<Unit> InventoryChanged;

        /// <summary>
        /// 변장이 들통났을 때 (유닛, 그 변장 이름). 적이 알아보고 경보를 울린 순간.
        /// 감시 카드(변장 칸)가 듣는다. 변장 시간이 끝나거나 스스로 벗은 것은 들어가지 않는다.
        /// </summary>
        public static event Action<Unit, string> DisguiseBlown;

        [SerializeField] string displayName = "요원";

        [SerializeField, Tooltip("이 유닛을 조작하는 플레이어. 0 = 1P, 1 = 2P")]
        int ownerIndex;

        [SerializeField, Tooltip("비워 두면 발밑에 초록 원판을 자동으로 만든다")]
        GameObject selectionMarker;

        // 웅크림(Crouch) = 게임 안에서는 엎드려 기는 "포복" (2026-12-16, ③ 동작 기준).
        // 코드·Animator 이름은 Crouch 그대로 쓴다.
        [Header("포복 (코드 이름: Crouch)")]
        [SerializeField, Tooltip("포복 이동 속도(m/s)가 정해지지 않았을 때 쓰는 배율 (영웅은 HeroData.crouchSpeed를 쓴다)")]
        float crouchSpeedMultiplier = 0.5f;

        [SerializeField, Tooltip("포복할 때 적에게 보이는 정도 (1 = 보통). 그림자 안에서는 0")]
        float crouchDetectability = 0.5f;

        [Header("적이 보는 몸 높이 (발밑 기준, m)")]
        [SerializeField, Tooltip("서 있을 때 적의 시선이 닿는 높이. 이 점이 가려지면 안 보인다")]
        float standSightHeight = 1.0f;

        [SerializeField, Tooltip("포복할 때 적의 시선이 닿는 높이. 낮은 담(1m)·상자 뒤에 숨을 수 있다")]
        float proneSightHeight = 0.25f;

        [Header("붙잡힘")]
        [SerializeField, Tooltip("붙잡힌 뒤 이 시간(초) 안에 구출하지 못하면 작전 실패")]
        float rescueTimeLimit = 30f;

        NavMeshAgent agent;
        float normalSpeed;
        float crouchSpeed = -1f; // m/s. 0보다 작으면 배율을 쓴다
        float carrySpeedMultiplier = 1f;
        float environmentSpeedMultiplier = 1f;
        bool timedOut;

        public string DisplayName => displayName;
        public int OwnerIndex => ownerIndex;
        public bool IsSelected { get; private set; }
        public bool IsCrouched { get; private set; }
        public bool IsDisguised { get; private set; }

        /// <summary>지금(또는 마지막으로) 쓴 변장 이름. 감시 카드에 기록된다</summary>
        public string DisguiseName { get; private set; }

        public bool IsCaptured { get; private set; }

        /// <summary>쓰러진 적을 업고 있는가</summary>
        public bool IsCarrying { get; private set; }
        public float CaptureTimeLeft { get; private set; }
        public bool InShadow => ShadowZone.Contains(transform.position);

        /// <summary>이동 지점(담·창문·사다리 등)을 지나는 중인가 (TraversalMover가 정한다)</summary>
        public bool IsTraversing { get; internal set; }

        /// <summary>지나는 중이면 그 종류, 아니면 None</summary>
        public TraversalKind CurrentTraversal { get; internal set; }

        /// <summary>최근(0.15초 안) 게임패드 직접 이동 방향. 없으면 0</summary>
        public Vector3 RecentDirectInput => Time.time - lastDirectTime < 0.15f ? lastDirectInput : Vector3.zero;

        Vector3 lastDirectInput;
        float lastDirectTime = -1f;
        float directLockUntil = -1f;
        bool hasPendingDestination;
        Vector3 pendingDestination;

        /// <summary>걸어가는 중인가 (목적지가 남았거나 아직 움직이고 있음, 이동 지점을 지나는 중 포함)</summary>
        public bool IsMoving => IsTraversing ||
            agent != null && agent.enabled && agent.isOnNavMesh &&
            (agent.pathPending || agent.remainingDistance > agent.stoppingDistance + 0.05f || agent.velocity.sqrMagnitude > 0.04f);

        /// <summary>안전 구역(이륭양행 안 등)에 있는가. 안에서는 적에게 보이지 않는다</summary>
        public bool InSafeZone => SafeZone.Contains(transform.position);

        /// <summary>얼음 위에서 미끄러워 느려진 상태인가 (뱃사공이 가까이 있으면 아님)</summary>
        public bool SlowedOnIce => environmentSpeedMultiplier < 0.99f;

        /// <summary>기밀문서를 갖고 있는가 (전달물)</summary>
        public bool CarriesDocuments
        {
            get => carriesDocuments;
            set
            {
                if (carriesDocuments == value)
                    return;
                carriesDocuments = value;
                InventoryChanged?.Invoke(this);
            }
        }
        bool carriesDocuments;

        /// <summary>검문을 통과해도 되는 남은 시간(초). 통행증을 내고 통과 허가를 받으면 생긴다</summary>
        public float PassTimeLeft { get; private set; }
        public bool HasPass => PassTimeLeft > 0f;

        /// <summary>적에게서 빼앗은 진짜 통행증 한 장</summary>
        public readonly struct HeldPass
        {
            public readonly Jurisdiction Jurisdiction;
            public readonly EnemyController Owner;

            public HeldPass(Jurisdiction jurisdiction, EnemyController owner)
            {
                Jurisdiction = jurisdiction;
                Owner = owner;
            }

            /// <summary>주인이 깨어나면 그 통행증은 무효가 된다 (신고됨)</summary>
            public bool IsValid => Owner == null || !Owner.IsConscious;
        }

        readonly List<HeldPass> passes = new();

        /// <summary>갖고 있는 진짜 통행증들 (소지품 칸)</summary>
        public IReadOnlyList<HeldPass> Passes => passes;

        public void AddPass(Jurisdiction jurisdiction, EnemyController owner)
        {
            passes.Add(new HeldPass(jurisdiction, owner));
            InventoryChanged?.Invoke(this);
        }

        /// <summary>이 관할의 유효한 진짜 통행증이 있는가</summary>
        public bool HasValidPass(Jurisdiction jurisdiction)
        {
            foreach (var p in passes)
                if (p.Jurisdiction == jurisdiction && p.IsValid)
                    return true;
            return false;
        }

        /// <summary>이 관할의 유효한 진짜 통행증 한 장을 낸다 (쓰면 사라진다)</summary>
        public bool TryUsePass(Jurisdiction jurisdiction)
        {
            for (int i = 0; i < passes.Count; i++)
            {
                if (passes[i].Jurisdiction == jurisdiction && passes[i].IsValid)
                {
                    passes.RemoveAt(i);
                    InventoryChanged?.Invoke(this);
                    return true;
                }
            }
            return false;
        }

        /// <summary>주인이 깨어나 무효가 된 통행증을 버린다. 버린 장수를 돌려준다</summary>
        public int DropInvalidPasses()
        {
            int removed = passes.RemoveAll(p => !p.IsValid);
            if (removed > 0)
                InventoryChanged?.Invoke(this);
            return removed;
        }

        /// <summary>적에게서 빼앗은 열쇠 수 (잠긴 문 하나에 하나씩 쓴다)</summary>
        public int Keys
        {
            get => keys;
            set
            {
                value = Mathf.Max(0, value);
                if (keys == value)
                    return;
                keys = value;
                InventoryChanged?.Invoke(this);
            }
        }
        int keys;

        /// <summary>밀정 수첩을 빼앗았는가</summary>
        public bool HasSpyNotebook
        {
            get => hasSpyNotebook;
            set
            {
                if (hasSpyNotebook == value)
                    return;
                hasSpyNotebook = value;
                InventoryChanged?.Invoke(this);
            }
        }
        bool hasSpyNotebook;

        /// <summary>
        /// 격자판(구멍 뚫린 종이)을 갖고 있는가 — 소지품. 기밀문서 속 암호문을 푸는 풀이표.
        /// 기밀문서(전달물)와 한 사람이 둘 다 지닌 채 몸수색에 걸리면 빼앗긴다 (BodySearch).
        /// </summary>
        public bool HasCipherGrid
        {
            get => hasCipherGrid;
            set
            {
                if (hasCipherGrid == value)
                    return;
                hasCipherGrid = value;
                InventoryChanged?.Invoke(this);
            }
        }
        bool hasCipherGrid;

        /// <summary>개 먹이 개수 — 소지품. 던져 경비견을 끈다 (던지기는 다음 작업)</summary>
        public int DogFood
        {
            get => dogFood;
            set
            {
                value = Mathf.Max(0, value);
                if (dogFood == value)
                    return;
                dogFood = value;
                InventoryChanged?.Invoke(this);
            }
        }
        int dogFood;

        /// <summary>발밑 위치 (NavMeshAgent의 바닥 띄움만큼 아래)</summary>
        public Vector3 FootPosition
        {
            get
            {
                float offset = agent != null ? agent.baseOffset * transform.lossyScale.y : 1f;
                return transform.position - Vector3.up * offset;
            }
        }

        /// <summary>
        /// 적의 시선이 닿는 몸의 점. 이 점과 적의 눈 사이가 가려지면 안 보인다.
        /// 포복이면 낮아서 낮은 담·상자 뒤에 숨는다.
        /// </summary>
        public Vector3 SightPoint => FootPosition + Vector3.up * (IsCrouched ? proneSightHeight : standSightHeight);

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

        void OnEnable()
        {
            all.Add(this);
            HistoryGame.Missions.OutlineColors.ModeChanged += RefreshMarkerColor;
        }

        void Start() => RefreshMarkerColor(); // 테두리 색 데이터는 씬이 다 올라온 뒤에 찾는다

        void OnDisable()
        {
            all.Remove(this);
            HistoryGame.Missions.OutlineColors.ModeChanged -= RefreshMarkerColor;
            SetSelected(false);
        }

        void Update()
        {
            if (PassTimeLeft > 0f)
                PassTimeLeft = Mathf.Max(0f, PassTimeLeft - Time.deltaTime);

            // 통행증 주인이 깨어나면(동료가 풀어 줌) 그 통행증은 무효
            if (passes.Count > 0 && DropInvalidPasses() > 0)
                Hero.Announce(this, "통행증 주인이 깨어나 신고했다 — 그 통행증은 무효가 되었다");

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
            bool changed = IsSelected != selected;
            IsSelected = selected;
            if (selectionMarker != null)
                selectionMarker.SetActive(selected);
            if (changed)
                SelectionChanged?.Invoke(this, selected);
        }

        /// <summary>목적지로 이동한다. 붙잡혔거나 근처에 걸을 수 있는 곳이 없으면 false.</summary>
        public bool MoveTo(Vector3 destination)
        {
            if (IsCaptured || !agent.isOnNavMesh)
                return false;

            if (NavMesh.SamplePosition(destination, out var hit, 2f, NavMesh.AllAreas))
            {
                if (IsTraversing)
                {
                    // 담·사다리를 지나는 중에는 끝난 뒤에 간다
                    pendingDestination = hit.position;
                    hasPendingDestination = true;
                    return true;
                }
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
            lastDirectInput = direction;
            lastDirectTime = Time.time;
            // 이동 지점을 지나는 중이거나 그리로 가는 중이면 스틱으로 길을 끊지 않는다
            if (IsTraversing || Time.time < directLockUntil)
                return;
            if (agent.hasPath)
                agent.ResetPath();

            agent.Move(direction * (agent.speed * Time.deltaTime));
            if (direction.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(direction), 720f * Time.deltaTime);
        }

        public void Stop()
        {
            hasPendingDestination = false;
            directLockUntil = -1f;
            if (IsTraversing)
                return; // 지나는 중에는 끝까지 간 뒤 멈춘다
            if (agent.isOnNavMesh)
                agent.ResetPath();
        }

        /// <summary>게임패드 직접 이동이 이 시간(초) 동안 길을 끊지 않게 한다 (스틱으로 이동 지점에 들어갈 때)</summary>
        internal void LockDirectInput(float seconds) => directLockUntil = seconds > 0f ? Time.time + seconds : -1f;

        /// <summary>지나는 동안 받은 목적지를 꺼낸다 (TraversalMover가 지나기를 끝낸 뒤 부른다)</summary>
        internal bool TakePendingDestination(out Vector3 destination)
        {
            destination = pendingDestination;
            bool had = hasPendingDestination;
            hasPendingDestination = false;
            return had;
        }

        /// <summary>평소 이동 속도 설정 (영웅 데이터에서 부른다)</summary>
        public void SetMoveSpeed(float speed)
        {
            normalSpeed = speed;
            ApplySpeed();
        }

        /// <summary>포복 이동 속도(m/s) 설정 (영웅 데이터에서 부른다). 0 이하면 배율을 쓴다</summary>
        public void SetCrouchSpeed(float speed)
        {
            crouchSpeed = speed;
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

        /// <summary>검문 통과 허가를 받는다 (통행증을 낸 뒤)</summary>
        public void GrantPass(float seconds) => PassTimeLeft = Mathf.Max(PassTimeLeft, seconds);

        public void SetDisguised(bool disguised) => SetDisguised(disguised, null);

        /// <summary>변장을 켜고 끈다. 켤 때 이름을 주면 그 변장으로 기록한다</summary>
        public void SetDisguised(bool disguised, string disguiseName)
        {
            IsDisguised = disguised && !IsCaptured;
            if (IsDisguised && !string.IsNullOrEmpty(disguiseName))
                DisguiseName = disguiseName;
        }

        /// <summary>적이 변장을 알아봤다: 변장이 벗겨지고 DisguiseBlown 신호가 나간다</summary>
        public void BlowDisguise()
        {
            if (!IsDisguised)
                return;
            IsDisguised = false;
            DisguiseBlown?.Invoke(this, DisguiseName);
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
            float speed = normalSpeed;
            if (IsCrouched)
                speed = crouchSpeed > 0f ? crouchSpeed : normalSpeed * crouchSpeedMultiplier;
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
            marker.GetComponent<Renderer>().material.color = PlayerColors.Get(ownerIndex);
            return marker;
        }

        /// <summary>선택 원판을 플레이어 대표 색으로 (색약 모드가 바뀌면 다시)</summary>
        void RefreshMarkerColor()
        {
            if (selectionMarker == null)
                return;
            var r = selectionMarker.GetComponent<Renderer>();
            if (r != null)
                r.material.color = PlayerColors.Get(ownerIndex);
        }
    }
}
