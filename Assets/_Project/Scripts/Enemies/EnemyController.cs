using System;
using System.Collections.Generic;
using HistoryGame.Units;
using HistoryGame.CameraRig;
using HistoryGame.UI;
using UnityEngine;
using UnityEngine.AI;

namespace HistoryGame.Enemies
{
    public enum AlertState
    {
        Patrol,      // 순찰
        Suspicious,  // 의심: 멈춰 서서 바라보며 경계도가 오른다
        Search,      // 수색: 마지막으로 본 곳에 가서 둘러본다
        Alarm,       // 경보: 대상을 쫓아 붙잡는다
        Distracted,  // 대화 중: 변장 요원에게 말이 붙잡혀 그쪽만 본다
        Reviving,    // 동료 구하기: 쓰러지거나 묶인 동료를 보고 달려가 풀어 준다
        Unconscious, // 기절: 아무것도 못 본다. 시간이 지나면 깨어나 수색
        TiedUp,      // 포박: 스스로는 못 일어난다. 다른 적이 발견하면 풀어 준다
        Confined     // 갇힘 (동물만): 개집에 갇혀 아무것도 못 보고 못 듣는다. 끝까지 그대로 (번호 8 — 끝에만 더함)
    }

    /// <summary>포박한 적을 뒤지면 나오는 물건</summary>
    public enum LootType
    {
        None,         // 아무것도 없음
        Key,          // 열쇠 (순사): 잠긴 문을 바로 연다
        Pass,         // 진짜 통행증 (헌병): 잠시 검문소를 지나갈 수 있다
        SpyNotebook   // 밀정 수첩 (밀정): 밀고 기록. 결과 화면에 남는다
    }

    /// <summary>
    /// 순사·헌병·밀정 공통 두뇌. 시야로 유닛과 쓰러진 동료를 찾고, 경계 상태를 바꾼다.
    /// 경계도(Awareness)는 0~1. 보이는 동안 오르고, 1이 되면 경보.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyController : MonoBehaviour
    {
        static readonly List<EnemyController> all = new();

        /// <summary>현재 씬의 모든 적</summary>
        public static IReadOnlyList<EnemyController> All => all;

        /// <summary>어떤 적이든 상태가 바뀌면 알린다. (UI, 미션 판정이 듣는다)</summary>
        public static event Action<EnemyController, AlertState> AlertStateChanged;

        /// <summary>
        /// 경계 단계가 바뀔 때 자세한 정보와 함께 알린다 (발견한 적의 위치, 발견된 요원, 쫓는 곳).
        /// 경보 화면 연출(⑤)·호루라기(③)·경보 음악(④)이 듣는다. AlertStateChanged와 같은 순간에 나간다.
        /// </summary>
        public static event Action<AlertChange> AlertChanged;

        /// <summary>
        /// 개가 짖었을 때 (개, 개의 위치, 소리가 들리는 반지름 m). ③이 짖는 소리를 붙인다.
        /// 판정(경비가 듣고 오는 것)은 이미 끝난 뒤에 나간다. 흰 소리 고리는 ②가 띄운다.
        /// </summary>
        public static event Action<EnemyController, Vector3, float> Barked;

        /// <summary>순찰 경로 끝에서 몸을 돌려 비추기 시작 (적, 각도, 초) — 철교 등불 보초 등 (EnemyData.endSweepDegrees)</summary>
        public static event Action<EnemyController, float, float> SweepStarted;

        /// <summary>몸수색을 하러 요원에게 다가가기 시작했을 때 (경비, 요원). 그동안 동료에게 물건을 건넬 수 있다</summary>
        public static event Action<EnemyController, Unit> FriskApproaching;

        /// <summary>몸수색 검사를 시작했을 때 (경비, 요원, 검사 시간 초) → ③ 몸수색 동작, ⑤ 진행 표시</summary>
        public static event Action<EnemyController, Unit, float> FriskStarted;

        /// <summary>몸수색이 끝났을 때 (경비, 요원, 결과)</summary>
        public static event Action<EnemyController, Unit, FriskResult> FriskEnded;

        /// <summary>지금 경보(Alarm) 중인 적의 수. 0이면 경보가 아니다</summary>
        public static int AlarmCount
        {
            get
            {
                int n = 0;
                foreach (var e in all)
                    if (e.State == AlertState.Alarm)
                        n++;
                return n;
            }
        }

        [SerializeField] EnemyData data;

        [SerializeField, Tooltip("동물만: 처음 자리에서 이 거리(m) 밖으로 나가지 않는다 (마당 경계). 0이면 제한 없음. ④가 맵 빌더에서 정한다")]
        float leashRadius;

        [SerializeField, Tooltip("비워 두면 제자리를 지키는 보초가 된다")]
        PatrolRoute route;

        [SerializeField, Tooltip("시야를 가리는 것들의 레이어 (벽, 상자, 연막)")]
        LayerMask obstacleMask = 1; // Default

        [SerializeField, Tooltip("쓰러진 동료를 풀어 주는 데 걸리는 시간(초)")]
        float reviveSeconds = 2.5f;

        [SerializeField, Tooltip("포박한 뒤 뒤지면 나오는 물건")]
        LootType loot = LootType.None;

        [SerializeField, Tooltip("머리 위에 상태와 경계도 막대를 표시 (회색 상자 단계용)")]
        bool showDebugHud = true;

        NavMeshAgent agent;
        Collider bodyCollider;
        Unit seenUnit;
        Unit spottedUnit; // 지금 단계의 원인이 된 요원 (신호용). 소리·동료 발견이면 null
        Vector3 lastKnownPosition;
        float stateTimer;
        bool searchArrived;
        float searchBaseYaw;
        int waypointIndex;
        int waypointDirection = 1;
        float waitTimer;
        bool arrivalHandled;     // 이번 순찰 지점에 닿았을 때 할 일(돌려 비추기)을 정했는가
        float sweepDegreesLeft;  // 돌려 비추기로 남은 각도
        Quaternion homeRotation;
        Vector3 homePosition;
        float footOffset = -1f;
        Transform distractor;
        float barkTimer;
        DogFoodBait bait;
        bool baitReached;

        // 몸수색
        Unit friskTarget;
        bool friskChecking;
        float friskTimer;
        Vector3 friskStartPosition;
        Vector3 friskDestination;
        readonly Dictionary<Unit, float> friskCooldownUntil = new();

        /// <summary>지금 몸수색하러 가거나 검사하는 요원 (없으면 null)</summary>
        public Unit FriskTarget => friskTarget;

        /// <summary>몸수색 검사 중인가 (다가가는 중이 아니라 손으로 검사하는 중)</summary>
        public bool IsFrisking => friskTarget != null && friskChecking;

        // 동료 구하기
        EnemyController reviveTarget;
        EnemyController claimedBy;
        bool reviveArrived;

        public EnemyData Data => data;
        public LayerMask ObstacleMask => obstacleMask;
        public AlertState State { get; private set; }
        public float Awareness { get; private set; }
        public Unit SeenUnit => seenUnit;

        /// <summary>깨어 있는가 (기절·포박이 아님)</summary>
        public bool IsConscious => State != AlertState.Unconscious && State != AlertState.TiedUp && State != AlertState.Confined;

        /// <summary>먹이를 먹고 있는가 (동물). 먹는 동안은 보지도 듣지도 못한다</summary>
        public bool IsEating => bait != null && State == AlertState.Distracted && baitReached;

        /// <summary>지금 끌려가거나 먹고 있는 먹이 (없으면 null)</summary>
        public DogFoodBait Bait => bait;

        /// <summary>쓰러져 있는가 (기절 또는 포박)</summary>
        public bool IsDown => State == AlertState.Unconscious || State == AlertState.TiedUp; // 갇힌 개는 쓰러진 동료가 아니다

        /// <summary>요원이 업어 옮기는 중인가</summary>
        public bool IsCarried { get; private set; }

        /// <summary>이미 뒤졌는가</summary>
        public bool Searched { get; private set; }

        /// <summary>뒤질 수 있는가 (포박됐고, 업혀 있지 않고, 아직 안 뒤졌다)</summary>
        public bool CanBeSearched => State == AlertState.TiedUp && !IsCarried && !Searched;

        /// <summary>변장 요원이 말을 걸 수 있는 상태인가</summary>
        public bool CanBeDistracted => !IsAnimal && (State == AlertState.Patrol || State == AlertState.Distracted);

        /// <summary>동물인가 (경비견 등). 해치지 않으므로 기절·포박·업기·말 걸기 대상이 아니고, 요원을 붙잡지도 않는다</summary>
        public bool IsAnimal => data != null && data.isAnimal;

        /// <summary>발밑 높이 (서 있을 때 오브젝트 중심 기준, 보통 음수)</summary>
        public float FootOffset => footOffset;

        /// <summary>눈 위치 (월드 좌표)</summary>
        public Vector3 EyePosition => transform.position + Vector3.up * (footOffset + data.eyeHeight);

        float LyingHeight => 0.5f * transform.localScale.x;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            // 적은 TraversalRules.enemiesCan에 없는 이동 지점(담·창문 등)을 길찾기에서 뺀다
            agent.areaMask = TraversalRules.Current.EnemyMask(agent.areaMask);
            bodyCollider = GetComponent<Collider>();
            homePosition = transform.position;
            homeRotation = transform.rotation;

            // 몸(Renderer)의 가장 낮은 곳 = 발밑
            var body = GetComponent<Renderer>();
            if (body != null)
                footOffset = body.bounds.min.y - transform.position.y;

            if (data == null)
            {
                Debug.LogWarning($"{name}: EnemyData가 비어 있어 기본값을 씁니다.", this);
                data = ScriptableObject.CreateInstance<EnemyData>();
            }
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start() => EnterState(AlertState.Patrol);

        void Update()
        {
            float dt = Time.deltaTime;

            if (State == AlertState.TiedUp || State == AlertState.Confined)
                return;

            if (State == AlertState.Unconscious)
            {
                stateTimer -= dt;
                if (stateTimer <= 0f && !IsCarried)
                    StandUp();
                return;
            }

            // 먹이를 먹는 동안은 아무것도 보지 못한다
            float rate = 0f;
            seenUnit = IsEating ? null : FindBestVisibleUnit(out rate);
            if (friskTarget != null)
            {
                // 몸수색 중에는 그 사람에게만 집중한다: 경계도가 오르내리지 않는다
            }
            else if (seenUnit != null)
            {
                lastKnownPosition = seenUnit.transform.position;
                spottedUnit = seenUnit;
                Awareness = Mathf.Min(1f, Awareness + rate * dt);
            }
            else if (State != AlertState.Alarm)
            {
                Awareness = Mathf.Max(0f, Awareness - data.awarenessDecayPerSecond * dt);
            }

            // 요원이 안 보이는데 쓰러진 동료가 보이면 구하러 간다
            // 동물은 동료를 풀어 주지 않는다
            if (seenUnit == null && !IsAnimal && (State == AlertState.Patrol || State == AlertState.Search || State == AlertState.Distracted))
            {
                var downed = FindVisibleDownedAlly();
                if (downed != null)
                {
                    StartReviving(downed);
                    return;
                }
            }

            switch (State)
            {
                case AlertState.Patrol: UpdatePatrol(dt); break;
                case AlertState.Suspicious: UpdateSuspicious(dt); break;
                case AlertState.Search: UpdateSearch(dt); break;
                case AlertState.Alarm: UpdateAlarm(dt); break;
                case AlertState.Distracted: UpdateDistracted(dt); break;
                case AlertState.Reviving: UpdateReviving(dt); break;
            }
        }

        // ───────── 다른 시스템이 부르는 것 ─────────

        /// <summary>변장 요원이 말을 건다. seconds 동안 그쪽만 본다.</summary>
        public void Distract(Transform talker, float seconds)
        {
            if (!CanBeDistracted)
                return;
            distractor = talker;
            EnterState(AlertState.Distracted);
            stateTimer = seconds;
        }

        /// <summary>이 유닛이 나를 기절시킬 수 있는가 (경보 중이 아니고, 그 유닛을 보고 있지 않을 때)</summary>
        public bool CanBeKnockedOutBy(Unit attacker)
        {
            if (IsAnimal || !IsConscious || State == AlertState.Alarm)
                return false;
            return seenUnit != attacker;
        }

        public void KnockOut(float seconds)
        {
            if (!IsConscious || IsAnimal)
                return;
            LieDown();
            EnterState(AlertState.Unconscious);
            stateTimer = seconds;
        }

        public void TieUp()
        {
            if (State == AlertState.Unconscious)
                EnterState(AlertState.TiedUp);
        }

        /// <summary>
        /// 다른 시스템(검문소 등)이 경보를 울린다. 대상의 변장은 들통난다.
        /// </summary>
        public void RaiseAlarm(Unit target)
        {
            if (!IsConscious)
                return;
            if (target != null)
            {
                lastKnownPosition = target.transform.position;
                spottedUnit = target;
                target.BlowDisguise(); // 변장이 들통남 (감시 카드 변장 칸)
            }
            Awareness = 1f;
            EnterState(AlertState.Alarm);
        }

        /// <summary>요원이 업는다 (포박된 적만). 몸은 요원을 따라다닌다.</summary>
        public void PickUp(Transform carrier, Vector3 localOffset)
        {
            if (State != AlertState.TiedUp || IsCarried)
                return;

            ReleaseClaim();
            IsCarried = true;
            if (bodyCollider != null)
                bodyCollider.enabled = false;

            transform.SetParent(carrier, true);
            transform.localPosition = localOffset;
            transform.localRotation = Quaternion.Euler(0f, 0f, 90f); // 어깨에 가로로 걸친 자세
        }

        /// <summary>업고 있던 몸을 내려놓는다.</summary>
        public void PutDown(Vector3 groundPoint, float yaw)
        {
            if (!IsCarried)
                return;

            transform.SetParent(null, true);
            IsCarried = false;
            if (bodyCollider != null)
                bodyCollider.enabled = true;

            transform.SetPositionAndRotation(
                groundPoint + Vector3.up * LyingHeight,
                Quaternion.Euler(90f, yaw, 0f));
        }

        /// <summary>몸을 뒤져 소지품을 꺼낸다. 한 번만 나온다.</summary>
        public LootType TakeLoot()
        {
            if (!CanBeSearched)
                return LootType.None;
            Searched = true;
            var found = loot;
            loot = LootType.None;
            return found;
        }

        /// <summary>
        /// 소리를 들었다 (던진 돌 등). 경보 중이거나 동료를 구하는 중이 아니면 그곳으로 확인하러 간다.
        /// </summary>
        public void HearNoise(Vector3 point)
        {
            if (!IsConscious || IsEating || State == AlertState.Alarm || State == AlertState.Reviving)
                return;
            lastKnownPosition = point;
            spottedUnit = null;
            Awareness = Mathf.Max(Awareness, 0.35f);
            EnterState(AlertState.Search);
        }

        /// <summary>
        /// 요원의 발소리를 들었다 (FootstepNoise). 소리 난 쪽을 돌아보고(의심), 수색 중이면 그쪽으로 간다.
        /// 경계도는 awarenessCap까지만 오른다 — 소리만으로는 경보가 되지 않는다.
        /// 변장한 요원의 발소리는 변장을 알아보는 적(밀정·개)만 수상하게 여긴다.
        /// </summary>
        public void HearFootstep(Unit unit, Vector3 point, float awarenessGain, float awarenessCap)
        {
            if (!IsConscious || IsEating || State == AlertState.Alarm || State == AlertState.Reviving)
                return;
            if (unit != null && unit.IsDisguised && !data.seesThroughDisguise)
                return;

            lastKnownPosition = point;
            spottedUnit = unit;
            if (Awareness < awarenessCap)
                Awareness = Mathf.Min(awarenessCap, Awareness + awarenessGain);

            switch (State)
            {
                case AlertState.Patrol:
                case AlertState.Distracted:
                    EnterState(AlertState.Suspicious);
                    break;
                case AlertState.Suspicious:
                    stateTimer = 0f; // 계속 들리면 계속 그쪽을 본다
                    break;
                case AlertState.Search:
                    // 새 소리 난 곳으로 다시 간다 (단계는 그대로라 신호는 다시 나가지 않음)
                    searchArrived = false;
                    stateTimer = 0f;
                    MoveTo(point, data.investigateSpeed);
                    break;
            }
        }

        /// <summary>
        /// 개가 짖는 소리를 들었다. 사람 경비만 반응한다: 개가 요원을 본 곳으로 살피러 간다(수색).
        /// 경보 중이거나 동료를 구하는 중이면 하던 일을 계속한다.
        /// </summary>
        public void HearBark(Vector3 spotPoint, Unit spotted, float awareness)
        {
            if (IsAnimal || !IsConscious || State == AlertState.Alarm || State == AlertState.Reviving)
                return;
            lastKnownPosition = spotPoint;
            spottedUnit = spotted;
            Awareness = Mathf.Max(Awareness, awareness);
            EnterState(Awareness >= 1f ? AlertState.Alarm : AlertState.Search);
        }

        /// <summary>
        /// 이 사람을 의심한다 (위조 통행증이 들켰을 때 등). 바로 붙잡지는 않고, 수색 단계로 그 사람을 쫓기 시작한다.
        /// 다시 눈에 띄면 경보로 넘어간다.
        /// </summary>
        public void SuspectUnit(Unit unit)
        {
            if (!IsConscious || unit == null || State == AlertState.Alarm)
                return;
            lastKnownPosition = unit.transform.position;
            spottedUnit = unit;
            Awareness = Mathf.Max(Awareness, 0.8f);
            EnterState(AlertState.Search);
        }

        /// <summary>다른 적이 와서 풀어 준다 (기절이든 포박이든 일으켜 세운다)</summary>
        public void Revive()
        {
            if (IsConscious || IsCarried)
                return;
            StandUp();
        }

        // ───────── 상태별 행동 ─────────

        void UpdatePatrol(float dt)
        {
            if (seenUnit != null)
            {
                EnterState(AlertState.Suspicious);
                return;
            }

            if (route == null || route.Count == 0)
            {
                // 보초: 제자리로 돌아가 원래 방향을 본다
                if ((transform.position - homePosition).sqrMagnitude > 0.25f)
                {
                    if (!agent.hasPath || agent.isStopped)
                        MoveTo(homePosition, data.patrolSpeed);
                }
                else
                {
                    StopMoving();
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, homeRotation, data.turnSpeed * dt);
                }
                return;
            }

            if (Arrived())
            {
                if (!arrivalHandled)
                {
                    arrivalHandled = true;
                    if (data.endSweepDegrees > 0f && IsRouteEnd())
                    {
                        sweepDegreesLeft = data.endSweepDegrees;
                        StopMoving();
                        SweepStarted?.Invoke(this, data.endSweepDegrees, data.endSweepSeconds);
                    }
                }

                // 경로 끝: 몸을 돌려 비춘다 (다 돌 때까지 멈춤 시간은 세지 않음)
                if (sweepDegreesLeft > 0f)
                {
                    float speed = data.endSweepDegrees / Mathf.Max(0.1f, data.endSweepSeconds);
                    float step = Mathf.Min(sweepDegreesLeft, speed * dt);
                    transform.Rotate(0f, step, 0f, Space.World);
                    sweepDegreesLeft -= step;
                    return;
                }

                waitTimer += dt;
                if (waitTimer >= route.WaitSeconds)
                {
                    waitTimer = 0f;
                    arrivalHandled = false;
                    waypointIndex = route.Next(waypointIndex, ref waypointDirection);
                    MoveTo(route.GetPoint(waypointIndex), data.patrolSpeed);
                }
            }
        }

        void UpdateSuspicious(float dt)
        {
            if (friskTarget != null)
            {
                UpdateFrisk(dt);
                return;
            }

            // 변장한 사람이 수상해 보이면 경보 대신 다가가 몸수색한다 (결정 기록 12-18)
            if (seenUnit != null && Awareness < 1f && CanFrisk(seenUnit, false))
            {
                BeginFrisk(seenUnit);
                return;
            }

            StopMoving();
            FaceTowards(lastKnownPosition, dt);

            if (Awareness >= 1f)
            {
                EnterState(AlertState.Alarm);
                return;
            }

            if (seenUnit == null)
            {
                stateTimer += dt;
                if (stateTimer >= data.suspiciousGiveUpSeconds)
                    EnterState(AlertState.Search);
            }
            else
            {
                stateTimer = 0f;
            }
        }

        void UpdateSearch(float dt)
        {
            if (seenUnit != null)
            {
                EnterState(Awareness >= 1f ? AlertState.Alarm : AlertState.Suspicious);
                return;
            }

            if (!searchArrived)
            {
                if (Arrived())
                {
                    searchArrived = true;
                    searchBaseYaw = transform.eulerAngles.y;
                    stateTimer = 0f;
                    StopMoving();
                }
                return;
            }

            // 도착 후 좌우로 둘러본다
            stateTimer += dt;
            float yaw = searchBaseYaw + Mathf.Sin(stateTimer * 1.2f) * 70f;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.Euler(0f, yaw, 0f), data.turnSpeed * dt);

            if (stateTimer >= data.searchSeconds)
                EnterState(AlertState.Patrol);
        }

        void UpdateAlarm(float dt)
        {
            Awareness = 1f;

            if (IsAnimal)
            {
                UpdateAnimalAlarm(dt);
                return;
            }

            if (seenUnit != null)
            {
                stateTimer = 0f;

                if (!IsAnimal && FlatDistance(seenUnit.transform.position) <= data.captureDistance)
                {
                    BodySearch.Apply(seenUnit, null); // 붙잡으며 몸수색: 암호문+격자판이면 격자판을 빼앗음
                    seenUnit.Capture();
                    seenUnit = null;
                    EnterState(AlertState.Search);
                    return;
                }

                MoveTo(lastKnownPosition, data.chaseSpeed);
                return;
            }

            stateTimer += dt;
            if (stateTimer >= data.alarmLoseSightSeconds || Arrived())
                EnterState(AlertState.Search);
        }

        /// <summary>
        /// 동물의 경보: 쫓거나 붙잡지 않고 제자리에서 요원 쪽을 보며 짖는다 (적 유닛 문서 3-2 경비견).
        /// 요원이 보이는 동안 barkInterval마다 다시 짖고, 안 보이면 잠시 뒤 수색(냄새 맡기)으로 넘어간다.
        /// </summary>
        void UpdateAnimalAlarm(float dt)
        {
            StopMoving();
            FaceTowards(lastKnownPosition, dt);

            if (seenUnit != null)
            {
                stateTimer = 0f;
                barkTimer -= dt;
                if (barkTimer <= 0f)
                    Bark();
                return;
            }

            stateTimer += dt;
            if (stateTimer >= data.alarmLoseSightSeconds)
                EnterState(AlertState.Search);
        }

        /// <summary>짖는다: 소리 반지름 안의 사람 경비가 개가 요원을 본 곳으로 살피러 온다</summary>
        void Bark()
        {
            barkTimer = Mathf.Max(0.5f, data.barkInterval);
            Vector3 here = transform.position;
            foreach (var other in all)
            {
                if (other == this)
                    continue;
                if (other.FlatDistance(here) <= data.barkRadius)
                    other.HearBark(lastKnownPosition, spottedUnit, data.barkAwareness);
            }
            NoiseRing.Spawn(here + Vector3.up * footOffset, data.barkRadius);
            Barked?.Invoke(this, here, data.barkRadius);
        }

        // ───────── 몸수색 (결정 기록 12-18) ─────────

        /// <summary>
        /// 이 요원을 몸수색할 수 있는가. forced = 검문소처럼 변장 여부와 상관없이 하는 몸수색.
        /// 동물·밀정(변장을 꿰뚫어 봄 → 몸수색 대신 경보)은 하지 않는다.
        /// </summary>
        public bool CanFrisk(Unit unit, bool forced)
        {
            if (unit == null || unit.IsCaptured || IsAnimal || !IsConscious || data.seesThroughDisguise)
                return false;
            if (friskTarget != null || State == AlertState.Alarm || State == AlertState.Reviving)
                return false;
            if (friskCooldownUntil.TryGetValue(unit, out float until) && Time.time < until)
                return false;
            if (!forced && SpycraftRules.Current.friskOnlyDisguised && !unit.IsDisguised)
                return false;
            return true;
        }

        /// <summary>몸수색을 시작한다 (다가간 뒤 검사). 검문소는 forced로 부른다. 시작했으면 true</summary>
        public bool BeginFrisk(Unit unit, bool forced = false)
        {
            if (!CanFrisk(unit, forced))
                return false;
            if (State != AlertState.Suspicious)
                EnterState(AlertState.Suspicious);
            friskTarget = unit;
            friskChecking = false;
            spottedUnit = unit;
            lastKnownPosition = unit.transform.position;
            friskDestination = unit.transform.position;
            MoveTo(friskDestination, data.investigateSpeed);
            FriskApproaching?.Invoke(this, unit);
            Hero.Announce(unit, $"{data.displayName}이(가) 다가온다 — 몸수색하려는 것 같다");
            return true;
        }

        void UpdateFrisk(float dt)
        {
            var rules = SpycraftRules.Current;
            var target = friskTarget;
            if (target == null || target.IsCaptured || !target.isActiveAndEnabled)
            {
                EndFrisk(FriskResult.Clean);
                EnterState(AlertState.Patrol);
                return;
            }

            Vector3 targetPos = target.transform.position;
            lastKnownPosition = targetPos;

            if (!friskChecking)
            {
                // 다가가는 중: 요원이 너무 멀어지면 그만두고 수색
                if (FlatDistance(targetPos) > rules.friskGiveUpDistance)
                {
                    EndFrisk(FriskResult.Fled);
                    EnterState(AlertState.Search);
                    return;
                }
                if ((targetPos - friskDestination).sqrMagnitude > 0.25f)
                {
                    friskDestination = targetPos;
                    MoveTo(friskDestination, data.investigateSpeed);
                }
                FaceTowards(targetPos, dt);
                if (FlatDistance(targetPos) <= rules.friskReachDistance)
                {
                    friskChecking = true;
                    friskTimer = rules.friskSeconds;
                    friskStartPosition = targetPos;
                    StopMoving();
                    target.Stop();
                    var hero = target.GetComponent<Hero>();
                    if (hero != null)
                        hero.CancelActions();
                    FriskStarted?.Invoke(this, target, rules.friskSeconds);
                    Hero.Announce(target, $"몸수색 — {rules.friskSeconds:0}초 동안 움직이지 마세요 (달아나면 경보)");
                }
                return;
            }

            // 검사 중: 달아나면 경보
            StopMoving();
            FaceTowards(targetPos, dt);
            Vector3 moved = targetPos - friskStartPosition;
            moved.y = 0f;
            if (moved.magnitude > rules.friskFleeDistance)
            {
                EndFrisk(FriskResult.Fled);
                RaiseAlarm(target);
                return;
            }

            friskTimer -= dt;
            if (friskTimer > 0f)
                return;

            bool found = BodySearch.Apply(target, null);
            friskCooldownUntil[target] = Time.time + rules.friskCooldownSeconds;
            EndFrisk(found ? FriskResult.Found : FriskResult.Clean);
            if (found)
            {
                SuspectUnit(target); // 의심 최대 (수색 단계로 쫓음)
            }
            else
            {
                Hero.Announce(target, "몸수색이 끝났다 — 아무것도 나오지 않았다");
                Awareness = 0f;
                EnterState(AlertState.Patrol);
            }
        }

        void EndFrisk(FriskResult result)
        {
            var target = friskTarget;
            if (target == null && result != FriskResult.Fled)
                return;
            friskTarget = null;
            friskChecking = false;
            if (target != null)
            {
                friskCooldownUntil[target] = Mathf.Max(
                    friskCooldownUntil.TryGetValue(target, out float t) ? t : 0f,
                    Time.time + SpycraftRules.Current.friskCooldownSeconds);
            }
            FriskEnded?.Invoke(this, target, result);
        }

        // ───────── 개 먹이·개집 (동물만) ─────────

        /// <summary>
        /// 먹이에 끌려간다 (DogFoodBait가 부른다). 동물이고 깨어 있고 경계 반지름 안이면 true.
        /// 가는 동안은 보고 듣는다(요원이 보이면 먹이를 두고 의심). 먹기 시작하면 보지도 듣지도 못한다.
        /// </summary>
        public bool LureTo(DogFoodBait food)
        {
            if (!IsAnimal || !IsConscious || food == null || bait != null)
                return false;
            if (leashRadius > 0f && FlatDistanceFrom(homePosition, food.transform.position) > leashRadius + 0.5f)
                return false; // 마당 밖 먹이는 못 간다
            bait = food;
            baitReached = false;
            seenUnit = null;
            Awareness = 0f;
            EnterState(AlertState.Distracted);
            MoveTo(food.transform.position, data.investigateSpeed);
            return true;
        }

        /// <summary>개집에 가둔다 (DogKennel이 부른다). 끝까지 그대로</summary>
        public void Confine()
        {
            if (!IsAnimal)
                return;
            if (bait != null)
                bait.Finish();
            bait = null;
            StopMoving();
            agent.enabled = false;
            EnterState(AlertState.Confined);
        }

        void UpdateEating(float dt)
        {
            if (bait == null)
            {
                EnterState(AlertState.Patrol);
                return;
            }

            if (!baitReached)
            {
                if (seenUnit != null) // 가는 길에 요원을 봤다 → 먹이는 두고 의심
                {
                    bait.Release(this);
                    bait = null;
                    EnterState(AlertState.Suspicious);
                    return;
                }
                if (FlatDistance(bait.transform.position) <= 1.0f || Arrived())
                {
                    baitReached = true;
                    stateTimer = StealthRules.Current.baitEatSeconds;
                    StopMoving();
                    bait.StartEating(this);
                }
                return;
            }

            StopMoving();
            FaceTowards(bait.transform.position, dt);
            stateTimer -= dt;
            if (stateTimer <= 0f)
            {
                bait.Finish();
                bait = null;
                EnterState(AlertState.Patrol);
            }
        }

        static float FlatDistanceFrom(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            d.y = 0f;
            return d.magnitude;
        }

        void UpdateDistracted(float dt)
        {
            if (bait != null)
            {
                UpdateEating(dt);
                return;
            }

            // 대화 중에도 다른 요원이 눈앞에 보이면 의심한다
            if (seenUnit != null)
            {
                EnterState(AlertState.Suspicious);
                return;
            }

            StopMoving();
            if (distractor != null)
                FaceTowards(distractor.position, dt);

            stateTimer -= dt;
            bool talkerLeft = distractor == null || FlatDistance(distractor.position) > 4f;
            if (stateTimer <= 0f || talkerLeft)
                EnterState(AlertState.Patrol);
        }

        void StartReviving(EnemyController downed)
        {
            reviveTarget = downed;
            downed.claimedBy = this;
            spottedUnit = null;
            lastKnownPosition = downed.transform.position;
            Awareness = Mathf.Max(Awareness, 0.5f); // 동료가 쓰러진 걸 봤으니 긴장한다
            EnterState(AlertState.Reviving);
        }

        void UpdateReviving(float dt)
        {
            if (seenUnit != null)
            {
                EnterState(Awareness >= 1f ? AlertState.Alarm : AlertState.Suspicious);
                return;
            }

            // 몸이 사라졌다 (요원이 업어 갔거나 이미 일어남) → 그 자리를 수색
            if (reviveTarget == null || reviveTarget.IsCarried || reviveTarget.IsConscious)
            {
                EnterState(AlertState.Search);
                return;
            }

            Vector3 bodyPos = reviveTarget.transform.position;
            lastKnownPosition = bodyPos;

            if (!reviveArrived)
            {
                if (FlatDistance(bodyPos) <= 1.4f)
                {
                    reviveArrived = true;
                    stateTimer = 0f;
                    StopMoving();
                }
                else if (!agent.hasPath || agent.isStopped)
                {
                    MoveTo(bodyPos, data.investigateSpeed);
                }
                return;
            }

            FaceTowards(bodyPos, dt);
            stateTimer += dt;
            if (stateTimer >= reviveSeconds)
            {
                var saved = reviveTarget;
                saved.Revive();
                Awareness = Mathf.Max(Awareness, 0.8f);
                EnterState(AlertState.Search); // 범인을 찾아 주변을 수색
            }
        }

        void EnterState(AlertState next)
        {
            // 몸수색 중에 다른 단계로 바뀌면 몸수색은 끊긴다 (경보·기절 등)
            if (next != AlertState.Suspicious && friskTarget != null)
                EndFrisk(FriskResult.Interrupted);

            // 먹이에 끌려가던 개가 다른 일로 바뀌면 먹이를 놓아준다 (다른 개가 올 수 있게)
            if (next != AlertState.Distracted && bait != null)
            {
                bait.Release(this);
                bait = null;
            }

            if (State == AlertState.Reviving && next != AlertState.Reviving)
            {
                if (reviveTarget != null && reviveTarget.claimedBy == this)
                    reviveTarget.claimedBy = null;
                reviveTarget = null;
            }

            var previous = State;
            State = next;
            stateTimer = 0f;

            switch (next)
            {
                case AlertState.Patrol:
                    waitTimer = 0f;
                    arrivalHandled = false;
                    sweepDegreesLeft = 0f;
                    distractor = null;
                    spottedUnit = null;
                    if (route != null && route.Count > 0)
                        MoveTo(route.GetPoint(waypointIndex), data.patrolSpeed);
                    break;

                case AlertState.Suspicious:
                case AlertState.Distracted:
                    StopMoving();
                    break;

                case AlertState.Search:
                    searchArrived = false;
                    MoveTo(lastKnownPosition, data.investigateSpeed);
                    break;

                case AlertState.Alarm:
                    // 경보가 되면 알아챈 요원의 변장은 들통난다 (밀정이 꿰뚫어 본 경우 등. RaiseAlarm과 같음)
                    if (spottedUnit != null && !IsAnimal)
                        spottedUnit.BlowDisguise();
                    if (IsAnimal)
                        StopMoving(); // 짖기는 아래 신호를 보낸 뒤에 (Bark)
                    else
                        MoveTo(lastKnownPosition, data.chaseSpeed);
                    break;

                case AlertState.Reviving:
                    reviveArrived = false;
                    MoveTo(lastKnownPosition, data.investigateSpeed);
                    break;

                case AlertState.Unconscious:
                case AlertState.TiedUp:
                    seenUnit = null;
                    spottedUnit = null;
                    Awareness = 0f;
                    break;
            }

            AlertStateChanged?.Invoke(this, next);
            AlertChanged?.Invoke(new AlertChange(this, previous, next,
                transform.position, spottedUnit, lastKnownPosition));

            // 개는 경보가 되는 순간 바로 짖는다 (단계 신호가 먼저 나간 뒤 — 경비가 반응하는 순서가 꼬이지 않게)
            if (IsAnimal && next == AlertState.Alarm && previous != AlertState.Alarm)
                Bark();
        }

        void ReleaseClaim()
        {
            if (claimedBy != null)
            {
                claimedBy.reviveTarget = null; // 구하러 오던 적은 다음 프레임에 수색으로 바뀐다
                claimedBy = null;
            }
        }

        // ───────── 눕기·일어나기 ─────────

        void LieDown()
        {
            if (IsAnimal)
            {
                // 동물은 눕히지 않는다: 엎드리는 동작(Dog_Lie)이 스스로 몸을 낮춘다 (③ 요청 12-16)
                agent.enabled = false;
                return;
            }
            Vector3 p = transform.position;
            float groundY = p.y + footOffset;
            agent.enabled = false;
            transform.SetPositionAndRotation(
                new Vector3(p.x, groundY + LyingHeight, p.z),
                Quaternion.Euler(90f, transform.eulerAngles.y, 0f));
        }

        void StandUp()
        {
            if (IsAnimal)
            {
                agent.enabled = true;
                agent.Warp(transform.position);
                claimedBy = null;
                Awareness = data.awarenessAfterWaking;
                lastKnownPosition = transform.position;
                EnterState(AlertState.Search);
                return;
            }

            // 누운 자리(옮겨졌을 수도 있음)에서 일어선다
            Vector3 p = transform.position;
            float groundY = p.y - LyingHeight;
            var standPos = new Vector3(p.x, groundY - footOffset, p.z);
            if (NavMesh.SamplePosition(standPos, out var hit, 2f, NavMesh.AllAreas))
                standPos = hit.position - Vector3.up * footOffset;

            transform.SetPositionAndRotation(standPos, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            agent.enabled = true;
            agent.Warp(standPos);
            claimedBy = null;

            Awareness = data.awarenessAfterWaking;
            lastKnownPosition = standPos;
            EnterState(AlertState.Search);
        }

        // ───────── 시야 ─────────

        /// <summary>
        /// 지금 보이는 유닛 중 가장 빨리 발견되는 유닛. rate는 1초당 오르는 경계도.
        /// </summary>
        Unit FindBestVisibleUnit(out float rate)
        {
            rate = 0f;
            Unit best = null;

            foreach (var unit in Unit.All)
            {
                float r = GetDetectionRate(unit);
                if (r > rate)
                {
                    rate = r;
                    best = unit;
                }
            }
            return best;
        }

        /// <summary>이 유닛이 보이면 1초당 오르는 경계도, 안 보이면 0.</summary>
        public float GetDetectionRate(Unit unit)
        {
            if (unit == null || !IsConscious)
                return 0f;

            float detectability = unit.Detectability;
            if (detectability <= 0f)
                return 0f;

            // 변장: 밀정이 아니면 수상한 행동(웅크림, 사람을 업고 있음)을 할 때만 눈에 띈다
            if (unit.IsDisguised && !data.seesThroughDisguise && !unit.IsCrouched && !unit.IsCarrying)
                return 0f;

            Vector3 target = unit.SightPoint; // 포복이면 낮아서 낮은 담·상자에 가린다
            if (!CanSeePoint(target, out float distance))
                return 0f;

            float seconds = distance <= data.nearDistance ? data.nearDetectSeconds : data.farDetectSeconds;
            float rate = detectability / Mathf.Max(0.05f, seconds);

            // 감시 카드 인상착의 칸: 신분 간파 적은 더 빨리 알아본다 (하얼빈부터. MVP는 배율 1)
            if (data.seesThroughDisguise && SpycraftRules.Current.effectsEnabled)
            {
                var card = unit.GetComponent<SurveillanceCard>();
                if (card != null)
                    rate *= card.SuspicionMultiplier(data);
            }
            return rate;
        }

        /// <summary>쓰러진 동료 중 보이는 것 (다른 적이 이미 구하러 가는 중이면 제외)</summary>
        EnemyController FindVisibleDownedAlly()
        {
            foreach (var other in all)
            {
                if (other == this || !other.IsDown || other.IsCarried)
                    continue;
                if (other.claimedBy != null && other.claimedBy != this)
                    continue;

                Vector3 body = other.transform.position;
                if (ShadowZone.Contains(body))
                    continue; // 그림자에 숨긴 몸은 보이지 않는다
                if (CanSeePoint(body + Vector3.up * 0.3f, out _))
                    return other;
            }
            return null;
        }

        /// <summary>시야 거리·각도 안이고 가리는 것이 없는가</summary>
        bool CanSeePoint(Vector3 point, out float distance)
        {
            distance = FlatDistance(point);
            if (distance > data.farDistance)
                return false;

            Vector3 flat = point - transform.position;
            flat.y = 0f;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            if (distance > 0.01f && Vector3.Angle(forward, flat) > data.viewAngle * 0.5f)
                return false;

            return !Physics.Linecast(EyePosition, point, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        // ───────── 이동 도우미 ─────────

        float FlatDistance(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        void MoveTo(Vector3 destination, float speed)
        {
            if (!agent.enabled || !agent.isOnNavMesh)
                return;
            // 동물은 마당 경계(leashRadius) 밖으로 나가지 않는다: 목적지를 경계 안으로 당긴다
            if (IsAnimal && leashRadius > 0f)
            {
                Vector3 off = destination - homePosition;
                off.y = 0f;
                if (off.magnitude > leashRadius)
                    destination = homePosition + off.normalized * leashRadius + Vector3.up * (destination.y - homePosition.y);
            }
            agent.speed = speed;
            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        void StopMoving()
        {
            if (agent.enabled && agent.isOnNavMesh)
                agent.isStopped = true;
        }

        /// <summary>지금 순찰 지점이 경로의 끝인가 (왕복 경로는 처음·마지막, 도는 경로는 첫 지점)</summary>
        bool IsRouteEnd()
        {
            if (route == null || route.Count == 0)
                return false;
            if (route.Loop)
                return waypointIndex == 0;
            return waypointIndex == 0 || waypointIndex == route.Count - 1;
        }

        bool Arrived()
        {
            if (!agent.enabled || !agent.isOnNavMesh || agent.pathPending)
                return false;
            return agent.remainingDistance <= agent.stoppingDistance + 0.2f;
        }

        void FaceTowards(Vector3 point, float dt)
        {
            Vector3 dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
                return;
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation, Quaternion.LookRotation(dir), data.turnSpeed * dt);
        }

        // ───────── 회색 상자 단계용 머리 위 표시 ─────────

        static GUIStyle hudStyle;

        void OnGUI()
        {
            GameFont.Apply();
            if (!showDebugHud || IsCarried)
                return;

            float height = IsConscious ? footOffset + data.eyeHeight + 0.3f : 0.8f;
            if (!SplitScreen.WorldToScreen(transform.position + Vector3.up * height, out var sp))
                return;

            hudStyle ??= GameFont.Fix(new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = 14
            });

            float x = sp.x;
            float y = Screen.height - sp.y;

            string label = State switch
            {
                AlertState.Patrol => data.displayName,
                AlertState.Suspicious when friskTarget != null => friskChecking ? "몸수색 중" : "몸수색하러 감",
                AlertState.Suspicious => "?",
                AlertState.Search => "수색 중",
                AlertState.Alarm => "!",
                AlertState.Distracted when bait != null => baitReached ? "먹는 중" : "먹이 냄새",
                AlertState.Distracted => "대화 중",
                AlertState.Reviving => reviveArrived ? "동료 푸는 중" : "동료 발견!",
                AlertState.Unconscious => $"기절 {Mathf.CeilToInt(stateTimer)}",
                AlertState.TiedUp => CanBeSearched ? "포박됨 (뒤지기 가능)" : "포박됨",
                AlertState.Confined => "갇힘",
                _ => ""
            };

            var old = GUI.color;
            GUI.color = VisionConeView.StateColor(State, 1f);
            GUI.Label(new Rect(x - 60f, y - 34f, 120f, 20f), label, hudStyle);

            if (IsConscious)
            {
                // 경계도 막대 (동료를 푸는 중이면 진행 막대)
                const float w = 40f;
                const float h = 5f;
                float fill = State == AlertState.Reviving && reviveArrived
                    ? Mathf.Clamp01(stateTimer / reviveSeconds)
                    : Awareness;
                GUI.color = new Color(0f, 0f, 0f, 0.6f);
                GUI.DrawTexture(new Rect(x - w * 0.5f, y - 12f, w, h), Texture2D.whiteTexture);
                GUI.color = VisionConeView.StateColor(State, 1f);
                GUI.DrawTexture(new Rect(x - w * 0.5f, y - 12f, w * fill, h), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }
    }
}
