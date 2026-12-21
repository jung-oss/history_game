using System;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace HistoryGame.Units
{
    /// <summary>
    /// 영웅이 이동 지점(NavMeshLink + TraversalPoint)을 지나는 규칙. Hero가 저절로 붙인다.
    /// - 누가: TraversalRules.everyoneCan + HeroData.traversals (능력·이동 설계 5절). 업고 있으면 TraversalRules.whileCarrying만.
    ///   못 쓰는 종류는 길찾기에서 빠지고(NavMesh 영역 마스크), 그래도 닿으면 그 앞에서 멈춘다(Refused 신호).
    /// - 얼마나: 낮은 담·높은 담·창문은 ③ 동작 길이(TraversalRules), 사다리·트러스·밧줄은 속도, 개구멍은 포복 속도.
    /// - 몸 옮기기: NavMeshLink 두 끝 사이를 이 스크립트가 직접 옮긴다 (③ 동작은 모두 제자리).
    ///   지나는 동안 UnitAnimator.SetTraversal(종류), 끝나면 None.
    /// - 게임패드 직접 이동: 지점 끝 가까이에서 건너편으로 밀면 넘어간다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class TraversalMover : MonoBehaviour
    {
        /// <summary>지나기 시작 (유닛, 종류, 걸리는 초)</summary>
        public static event Action<Unit, TraversalKind, float> Started;

        /// <summary>다 지남 (유닛, 종류)</summary>
        public static event Action<Unit, TraversalKind> Finished;

        /// <summary>이 인물은 이 지점을 못 지난다 — 그 앞에서 멈춤 (유닛, 종류)</summary>
        public static event Action<Unit, TraversalKind> Refused;

        /// <summary>받쳐 올리기 시작 (넘는 사람, 받쳐 주는 사람, 받쳐 주는 초). 그 뒤 높은 담 넘기(Started)가 이어진다</summary>
        public static event Action<Unit, Unit, float> Boosted;

        Unit unit;
        Hero hero;
        NavMeshAgent agent;
        UnitAnimator unitAnimator;
        Coroutine routine;
        bool lastCarrying;
        float snapCooldown;
        int baseAreaMask;
        bool boostNearby;   // 받쳐 줄 동료가 어느 높은 담 앞에 서 있는가 (길찾기에 높은 담을 넣을지)

        public bool IsTraversing => routine != null;

        void Awake()
        {
            unit = GetComponent<Unit>();
            hero = GetComponent<Hero>();
            agent = GetComponent<NavMeshAgent>();
            agent.autoTraverseOffMeshLink = false; // 링크 위 이동은 이 스크립트가 한다
            baseAreaMask = agent.areaMask;
        }

        void Start()
        {
            unitAnimator = GetComponent<UnitAnimator>();
            if (unitAnimator == null)
                unitAnimator = GetComponentInChildren<UnitAnimator>();
            lastCarrying = unit.IsCarrying;
            ApplyAreaMask();
        }

        void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
                EndState(unit.CurrentTraversal);
            }
        }

        /// <summary>이 인물이 지금 이 종류를 쓸 수 있는가 (업기 포함)</summary>
        public bool CanUse(TraversalKind kind)
        {
            if (kind == TraversalKind.None)
                return true;
            var rules = TraversalRules.Current;
            if (unit.IsCarrying && !rules.CanWhileCarrying(kind))
                return false;
            var data = hero != null ? hero.Data : null;
            return data != null ? data.CanTraverse(kind) : rules.EveryoneCan(kind);
        }

        /// <summary>이 지점을 이쪽 끝(near)에서 지날 수 있는가. 높은 담은 받쳐 줄 동료가 있으면 됨 (helper)</summary>
        public bool CanUseFrom(TraversalPoint point, Vector3 near, out Hero helper)
        {
            helper = null;
            if (point == null)
                return true;
            if (!point.Open)
                return false;
            if (CanUse(point.Kind))
                return true;
            if (point.Kind == TraversalKind.HighWall && !unit.IsCarrying)
            {
                helper = FindHelper(near);
                return helper != null;
            }
            return false;
        }

        /// <summary>그 자리 가까이 멈춰 서서 받쳐 줄 수 있는 동료 영웅</summary>
        Hero FindHelper(Vector3 at)
        {
            float r = TraversalRules.Current.boostRadius;
            foreach (var other in Unit.All)
            {
                if (other == unit || other.IsCaptured || other.IsTraversing || other.IsCarrying || other.IsMoving)
                    continue;
                var h = other.GetComponent<Hero>();
                if (h == null || h.IsBusy)
                    continue;
                Vector3 d = other.FootPosition - at;
                if (Mathf.Abs(d.y) > 1.2f)
                    continue;
                d.y = 0f;
                if (d.magnitude <= r)
                    return h;
            }
            return null;
        }

        bool AnyBoostNearby()
        {
            if (CanUse(TraversalKind.HighWall) || unit.IsCarrying)
                return false;
            foreach (var point in TraversalPoint.All)
            {
                if (point.Kind != TraversalKind.HighWall || !point.Open || !point.TryGetEnds(out var a, out var b))
                    continue;
                if (FindHelper(a) != null || (point.Bidirectional && FindHelper(b) != null))
                    return true;
            }
            return false;
        }

        void ApplyAreaMask()
        {
            agent.areaMask = TraversalRules.Current.MaskWithout(baseAreaMask,
                k => CanUse(k) || (k == TraversalKind.HighWall && boostNearby));
        }

        void Update()
        {
            if (routine != null)
                return;

            // 업기 상태가 바뀌면 쓸 수 있는 지점도 바뀐다
            // 업기 상태·받쳐 줄 동료가 바뀌면 쓸 수 있는 지점도 바뀐다
            bool boost = AnyBoostNearby();
            if (unit.IsCarrying != lastCarrying || boost != boostNearby)
            {
                lastCarrying = unit.IsCarrying;
                boostNearby = boost;
                ApplyAreaMask();
            }

            if (!agent.enabled || !agent.isOnNavMesh)
                return;

            if (agent.isOnOffMeshLink)
            {
                BeginLink();
                return;
            }

            if (snapCooldown > 0f)
                snapCooldown -= Time.deltaTime;
            else
                TrySnapFromStick();
        }

        void BeginLink()
        {
            var data = agent.currentOffMeshLinkData;
            TraversalPoint point = null;
            if (data.owner is Component c)
                point = c.GetComponent<TraversalPoint>();
            var kind = point != null ? point.Kind : TraversalKind.None;

            Hero helper = null;
            if (unit.IsCaptured || (point == null ? !CanUse(kind) : !CanUseFrom(point, data.startPos, out helper)))
            {
                // 못 지난다: 들어온 쪽 끝에 세우고 길을 지운다
                agent.Warp(data.startPos);
                agent.ResetPath();
                if (!unit.IsCaptured)
                    Refused?.Invoke(unit, kind);
                return;
            }
            routine = StartCoroutine(Traverse(data, kind, helper));
        }

        IEnumerator Traverse(OffMeshLinkData data, TraversalKind kind, Hero helper)
        {
            var rules = TraversalRules.Current;

            // 받쳐 올리기: 동료가 받쳐 주는 동안 기다린다. 동료가 움직여 끊기면 넘지 못한다
            if (helper != null)
            {
                unit.IsTraversing = true;
                unit.CurrentTraversal = kind;
                float boostSeconds = helper.Data != null ? helper.Data.boostSeconds : 2f;
                Vector3 look = transform.position - helper.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                    helper.transform.rotation = Quaternion.LookRotation(look);
                bool ok = helper.BeginWork("받쳐 올리기", boostSeconds, () => { }, ChannelAnim.Boost);
                if (ok)
                {
                    Boosted?.Invoke(unit, helper.Unit, boostSeconds);
                    float waited = 0f;
                    while (waited < boostSeconds)
                    {
                        if (unit.IsCaptured || !helper.IsChanneling)
                        {
                            ok = false;
                            break;
                        }
                        waited += Time.deltaTime;
                        yield return null;
                    }
                }
                if (!ok)
                {
                    agent.Warp(data.startPos);
                    agent.ResetPath();
                    routine = null;
                    EndState(TraversalKind.None);
                    if (!unit.IsCaptured)
                        Refused?.Invoke(unit, kind);
                    yield break;
                }
            }

            float lift = agent.baseOffset * transform.lossyScale.y;
            Vector3 from = transform.position;
            Vector3 to = data.endPos + Vector3.up * lift;
            float distance = Vector3.Distance(from, to);

            float seconds;
            float arc = 0f;
            switch (kind)
            {
                case TraversalKind.LowWall: seconds = rules.lowWallSeconds; arc = rules.lowWallArc; break;
                case TraversalKind.HighWall: seconds = rules.highWallSeconds; arc = rules.highWallArc; break;
                case TraversalKind.Window: seconds = rules.windowSeconds; arc = rules.windowArc; break;
                case TraversalKind.Ladder: seconds = distance / Mathf.Max(0.1f, rules.ladderSpeed); break;
                case TraversalKind.TrussHang: seconds = distance / Mathf.Max(0.1f, rules.trussSpeed); break;
                case TraversalKind.Rope: seconds = distance / Mathf.Max(0.1f, rules.ropeSpeed); break;
                case TraversalKind.DogHole:
                    float crawl = hero != null && hero.Data != null && hero.Data.crouchSpeed > 0f ? hero.Data.crouchSpeed : rules.dogHoleSpeed;
                    seconds = distance / Mathf.Max(0.1f, crawl);
                    break;
                default: seconds = distance / Mathf.Max(0.5f, agent.speed); break;
            }
            seconds = Mathf.Max(rules.minSeconds, seconds);

            // 건너편을 바라본다 (위아래로만 가는 사다리는 그대로)
            Vector3 flat = to - from;
            flat.y = 0f;
            if (flat.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(flat);

            unit.IsTraversing = true;
            unit.CurrentTraversal = kind;
            if (kind != TraversalKind.None && unitAnimator != null)
                unitAnimator.SetTraversal(kind);
            Started?.Invoke(unit, kind, seconds);

            // 넘는 종류는 두 끝 중 높은 쪽 위로 arc만큼 올라갔다 내려온다
            float topY = Mathf.Max(from.y, to.y) + arc;
            float t = 0f;
            while (t < 1f)
            {
                if (unit.IsCaptured)
                    break; // 붙잡히면 건너편에 내려놓고 끝
                t = Mathf.Min(1f, t + Time.deltaTime / seconds);
                Vector3 p = Vector3.Lerp(from, to, t);
                if (arc > 0f)
                {
                    // 0→1 사이 포물선: 가운데에서 topY
                    float baseY = Mathf.Lerp(from.y, to.y, t);
                    float bump = 4f * t * (1f - t);
                    p.y = baseY + (topY - Mathf.Lerp(from.y, to.y, 0.5f)) * bump;
                }
                transform.position = p;
                yield return null;
            }

            transform.position = to;
            agent.CompleteOffMeshLink();
            routine = null;
            EndState(kind);
            Finished?.Invoke(unit, kind);

            if (unit.IsCaptured)
                agent.ResetPath();
            else if (unit.TakePendingDestination(out var next))
                unit.MoveTo(next);
        }

        void EndState(TraversalKind kind)
        {
            unit.IsTraversing = false;
            unit.CurrentTraversal = TraversalKind.None;
            unit.LockDirectInput(0f);
            if (unitAnimator != null && kind != TraversalKind.None)
                unitAnimator.SetTraversal(TraversalKind.None);
        }

        /// <summary>게임패드: 지점 끝 가까이에서 건너편으로 밀면 그 지점을 지나도록 길을 낸다</summary>
        void TrySnapFromStick()
        {
            Vector3 input = unit.RecentDirectInput;
            if (input.sqrMagnitude < 0.25f || unit.IsCaptured)
                return;
            input.Normalize();

            var rules = TraversalRules.Current;
            Vector3 foot = unit.FootPosition;
            float best = rules.stickSnapDistance;
            Vector3 target = default;
            bool found = false;

            foreach (var point in TraversalPoint.All)
            {
                if (!point.Open || !point.TryGetEnds(out var a, out var b))
                    continue;
                if (CanUseFrom(point, a, out _))
                    Check(a, b);
                if (point.Bidirectional && CanUseFrom(point, b, out _))
                    Check(b, a);
            }

            if (!found)
                return;
            snapCooldown = 0.5f;
            if (unit.MoveTo(target))
                unit.LockDirectInput(1.5f);

            void Check(Vector3 near, Vector3 far)
            {
                Vector3 d = near - foot;
                if (Mathf.Abs(d.y) > 1.2f)
                    return;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist > best)
                    return;
                Vector3 across = far - near;
                across.y = 0f;
                // 위아래로만 가는 사다리는 지점 쪽으로 밀면 오른다
                Vector3 dir = across.sqrMagnitude > 0.04f ? across.normalized : (dist > 0.05f ? d / dist : input);
                if (Vector3.Dot(dir, input) < rules.stickSnapDot)
                    return;
                best = dist;
                target = far;
                found = true;
            }
        }
    }
}
