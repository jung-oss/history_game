using System;
using System.Collections.Generic;
using HistoryGame.Abilities;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 영웅: 기력, 능력 목록, 그리고 "대상에게 걸어가서 → (시전) → 실행" 흐름을 맡는다.
    /// 능력 컴포넌트(HeroAbility)는 같은 오브젝트에 붙이며, 붙인 순서가 단축키 순서다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class Hero : MonoBehaviour
    {
        /// <summary>화면에 알릴 일 (물건을 찾음 등). HeroHud가 듣는다</summary>
        public static event Action<Unit, string> Notice;

        /// <summary>다른 곳(검문소, 은닉처 등)에서 화면에 알릴 때</summary>
        public static void Announce(Unit unit, string text) => Notice?.Invoke(unit, text);

        // ───────── HUD 신호 (⑤가 듣는다. 연결 규칙 4절) ─────────

        /// <summary>
        /// 기력이 바뀌었을 때 (영웅, 지금 기력, 최대 기력).
        /// 회복은 매 프레임 조금씩이라, 정수 값이 바뀔 때와 가득 찼을 때만 보낸다. 쓸 때는 바로 보낸다.
        /// </summary>
        public static event Action<Hero, float, float> EnergyChanged;

        /// <summary>시전을 시작했을 때 (영웅, 화면 이름, 걸리는 시간 초). 진행은 받는 쪽이 시간으로 채운다</summary>
        public static event Action<Hero, string, float> ChannelStarted;

        /// <summary>시전이 끝났을 때 (영웅, 끝까지 마쳤는가). 움직이거나 붙잡혀 취소되면 false</summary>
        public static event Action<Hero, bool> ChannelEnded;

        [SerializeField] HeroData data;

        [SerializeField, Tooltip("구출할 때 다가가야 하는 거리(m)")]
        float rescueRange = 1.6f;

        [SerializeField, Tooltip("구출에 걸리는 시간(초)")]
        float rescueSeconds = 2f;

        [SerializeField, Tooltip("포박한 적을 뒤지는 시간(초)")]
        float searchSeconds = 1.5f;


        Unit unit;
        readonly List<HeroAbility> abilities = new();

        // 다가가기
        Func<Vector3> approachPosition;
        Func<bool> approachStillValid;
        Action approachArrived;
        float approachRange;
        float repathTimer;

        // 시전
        Action channelDone;
        float channelTime;
        float channelTotal;
        Vector3 channelStartPosition;

        int lastReportedEnergy = int.MinValue;

        public HeroData Data => data;
        public Unit Unit => unit;
        public IReadOnlyList<HeroAbility> Abilities => abilities;
        public float Energy { get; private set; }
        public float MaxEnergy => data != null ? data.maxEnergy : 100f;
        public string DisplayName => data != null ? data.displayName : unit.DisplayName;

        public bool IsChanneling => channelDone != null;

        /// <summary>시전 중 몸동작 (애니메이션용). 시전 중이 아니면 None</summary>
        public ChannelAnim CurrentChannelAnim { get; private set; }

        /// <summary>능력이 실제로 실행된 순간 (애니메이션 등이 듣는다)</summary>
        public event Action<HeroAbility> AbilityExecuted;

        /// <summary>HeroAbility.Execute가 부른다</summary>
        public void NotifyAbilityExecuted(HeroAbility ability) => AbilityExecuted?.Invoke(ability);
        public string ChannelLabel { get; private set; }
        public float ChannelProgress => channelTotal > 0f ? Mathf.Clamp01(channelTime / channelTotal) : 0f;
        public bool IsBusy => IsChanneling || approachArrived != null;

        void Awake()
        {
            unit = GetComponent<Unit>();
            // 개 먹이를 줍는 맵이면 먹이 던지기를 붙인다 (마지막 능력 칸)
            if (!TryGetComponent<DogFoodAbility>(out _) && SceneHasDogFood())
                gameObject.AddComponent<DogFoodAbility>();

            // 밧줄을 걸 수 있는 인물이고 맵에 밧줄 자리가 있으면 밧줄 걸기를 붙인다
            if (data != null && data.canHangRope && !TryGetComponent<RopeAbility>(out _) && SceneHasRopePoint())
                gameObject.AddComponent<RopeAbility>();

            GetComponents(abilities);
            Energy = MaxEnergy;

            // 감시 카드는 모든 영웅이 한 장씩 가진다 (씬에 손으로 붙이지 않음)
            if (!TryGetComponent<SurveillanceCard>(out _))
                gameObject.AddComponent<SurveillanceCard>();

            // 발소리 판정도 모든 영웅에게
            if (!TryGetComponent<FootstepNoise>(out _))
                gameObject.AddComponent<FootstepNoise>();

            // 이동 지점(담·창문·사다리) 지나기도 모든 영웅에게
            if (!TryGetComponent<TraversalMover>(out _))
                gameObject.AddComponent<TraversalMover>();
        }

        static bool SceneHasRopePoint()
        {
            foreach (var p in FindObjectsByType<TraversalPoint>(FindObjectsInactive.Exclude))
                if (p.Kind == TraversalKind.Rope)
                    return true;
            return false;
        }

        static bool SceneHasDogFood()
        {
            foreach (var p in FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude))
                if (p.Kind == ItemKind.DogFood)
                    return true;
            return false;
        }

        /// <summary>곁의 동료와 암호문 맞춰 보기를 할 수 있는가 (할 수 있으면 그 동료)</summary>
        public Hero CipherPartner { get; private set; }

        void Start()
        {
            // Unit.Awake가 끝난 뒤에 속도를 정해야 하므로 Start에서
            if (data != null)
            {
                unit.SetMoveSpeed(data.moveSpeed);
                unit.SetCrouchSpeed(data.crouchSpeed);
            }
            ReportEnergy(true);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float regen = data != null ? data.energyRegenPerSecond : 4f;
            Energy = Mathf.Min(MaxEnergy, Energy + regen * dt);
            ReportEnergy(false);
            UpdateCipherPartner();

            if (unit.IsCaptured)
            {
                CancelActions();
                return;
            }

            if (IsChanneling)
            {
                UpdateChannel(dt);
                return;
            }

            if (approachArrived != null)
                UpdateApproach(dt);
        }

        // ───────── 능력 쓰기 ─────────

        /// <summary>
        /// 능력을 쓴다. 대상이 멀면 걸어가서 쓴다. 바로 쓸 수 없으면 false와 이유.
        /// </summary>
        public bool TryUse(HeroAbility ability, AbilityTarget target, out string reason)
        {
            if (!ability.CanUse(out reason))
                return false;
            if (!ability.IsValidTarget(target, out reason))
                return false;

            CancelActions();

            if (ability.TargetType == AbilityTargetType.Self)
            {
                Begin(ability, target);
                return true;
            }

            float range = ability.Data != null ? ability.Data.range : 2f;
            Approach(() => target.Position, range,
                () => ability.IsValidTarget(target, out _),
                () => Begin(ability, target));
            return true;
        }

        /// <summary>붙잡힌 동료에게 가서 구출한다.</summary>
        public bool TryRescue(Unit captive)
        {
            if (captive == null || captive == unit || !captive.IsCaptured || unit.IsCaptured)
                return false;

            CancelActions();
            Approach(() => captive.transform.position, rescueRange,
                () => captive != null && captive.IsCaptured,
                () => StartChannel("구출", rescueSeconds, captive.Release));
            return true;
        }

        /// <summary>포박한 적에게 가서 몸을 뒤진다 (1.5초). 나온 물건은 바로 이 영웅이 갖는다.</summary>
        public bool TrySearch(EnemyController enemy)
        {
            if (enemy == null || !enemy.CanBeSearched || unit.IsCaptured)
                return false;

            CancelActions();
            Approach(() => enemy.transform.position, rescueRange,
                () => enemy != null && enemy.CanBeSearched,
                () => StartChannel("뒤지는 중", searchSeconds, () => ReceiveLoot(enemy.TakeLoot(), enemy)));
            return true;
        }

        /// <summary>열쇠가 있으면 잠긴 문에 가서 연다 (열쇠 하나를 쓴다)</summary>
        public bool TryOpenWithKey(Door door)
        {
            if (door == null || !door.IsLocked || unit.Keys <= 0 || unit.IsCaptured)
                return false;

            CancelActions();
            Approach(() => door.transform.position, rescueRange,
                () => door != null && door.IsLocked && unit.Keys > 0,
                () => StartChannel("열쇠로 여는 중", 0.6f, () =>
                {
                    if (!door.IsLocked || unit.Keys <= 0)
                        return;
                    unit.Keys--;
                    door.Unlock();
                    Notice?.Invoke(unit, "열쇠로 문을 열었다");
                }, ChannelAnim.Lockpick));
            return true;
        }

        void ReceiveLoot(LootType loot, EnemyController from)
        {
            string who = from != null && from.Data != null ? from.Data.displayName : "적";
            switch (loot)
            {
                case LootType.Key:
                    unit.Keys++;
                    Notice?.Invoke(unit, $"{who}에게서 열쇠를 찾았다 — 잠긴 문에 오른쪽 클릭(패드 A)으로 연다");
                    break;
                case LootType.Pass:
                {
                    var j = from != null && from.Data != null ? from.Data.jurisdiction : Jurisdiction.JapanesePolice;
                    unit.AddPass(j, from);
                    Notice?.Invoke(unit, $"{who}에게서 진짜 통행증({JurisdictionInfo.Name(j)}용)을 찾았다 — 같은 관할 검문소에서 한 번 통과. 주인이 깨어나면 무효");
                    break;
                }
                case LootType.SpyNotebook:
                    unit.HasSpyNotebook = true;
                    Notice?.Invoke(unit, $"{who}의 수첩을 빼앗았다 — 누구를 밀고했는지 적혀 있다");
                    break;
                default:
                    Notice?.Invoke(unit, $"{who}에게서 아무것도 나오지 않았다");
                    break;
            }
        }

        public void SpendEnergy(float amount)
        {
            Energy = Mathf.Max(0f, Energy - amount);
            ReportEnergy(true);
        }

        void UpdateCipherPartner()
        {
            CipherMatch.CheckActive();
            var partner = CipherMatch.InProgress ? null : CipherMatch.FindPartner(this);
            if (partner == CipherPartner)
                return;
            var old = CipherPartner;
            CipherPartner = partner;
            CipherMatch.NotifyAvailability(this, partner != null ? partner : old, partner != null);
        }

        /// <summary>
        /// 맵 물체가 시키는 손 작업(엿듣기 등). 시전 막대가 뜨고, 움직이거나 붙잡히면 취소된다.
        /// 이미 다른 일을 하고 있으면 false.
        /// </summary>
        public bool BeginWork(string label, float seconds, Action done, ChannelAnim anim = ChannelAnim.KneelWork)
        {
            if (unit.IsCaptured || IsChanneling)
                return false;
            StartChannel(label, seconds, done, anim);
            return true;
        }

        /// <summary>기력 신호를 보낸다. force가 아니면 정수 값이 바뀌었을 때만</summary>
        void ReportEnergy(bool force)
        {
            int now = Mathf.FloorToInt(Energy);
            if (!force && now == lastReportedEnergy)
                return;
            lastReportedEnergy = now;
            EnergyChanged?.Invoke(this, Energy, MaxEnergy);
        }

        /// <summary>진행 중인 다가가기·시전을 모두 취소 (새 이동 명령을 받았을 때 등)</summary>
        public void CancelActions() => ClearActions(false);

        /// <summary>다가가기·시전을 지운다. 시전 중이었으면 ChannelEnded(completed)를 보낸다</summary>
        void ClearActions(bool channelCompleted)
        {
            bool wasChanneling = channelDone != null;
            approachArrived = null;
            approachPosition = null;
            approachStillValid = null;
            channelDone = null;
            CurrentChannelAnim = ChannelAnim.None;
            ChannelLabel = null;
            channelTime = 0f;
            channelTotal = 0f;
            if (wasChanneling)
                ChannelEnded?.Invoke(this, channelCompleted);
        }

        void Begin(HeroAbility ability, AbilityTarget target)
        {
            if (ability.Data != null && ability.Data.channelSeconds > 0f)
            {
                StartChannel(ability.DisplayName, ability.Data.channelSeconds, () =>
                {
                    // 시전하는 동안 상황이 바뀌었을 수 있으니 다시 확인
                    if (ability.CanUse(out _) && ability.IsValidTarget(target, out _))
                        ability.Execute(target);
                }, ability.ChannelAnim);
            }
            else
            {
                ability.Execute(target);
            }
        }

        // ───────── 다가가기 ─────────

        void Approach(Func<Vector3> position, float range, Func<bool> stillValid, Action arrived)
        {
            approachPosition = position;
            approachRange = range;
            approachStillValid = stillValid;
            approachArrived = arrived;
            repathTimer = 0f;
            UpdateApproach(0f);
        }

        void UpdateApproach(float dt)
        {
            if (approachStillValid != null && !approachStillValid())
            {
                CancelActions();
                unit.Stop();
                return;
            }

            Vector3 target = approachPosition();
            Vector3 flat = target - transform.position;
            flat.y = 0f;

            if (flat.magnitude <= approachRange)
            {
                unit.Stop();
                if (flat.sqrMagnitude > 0.001f)
                    transform.rotation = Quaternion.LookRotation(flat);

                var arrived = approachArrived;
                approachArrived = null;
                approachPosition = null;
                approachStillValid = null;
                arrived();
                return;
            }

            // 움직이는 대상을 따라가도록 가끔 길을 다시 찾는다
            repathTimer -= dt;
            if (repathTimer <= 0f)
            {
                repathTimer = 0.3f;
                unit.MoveTo(target);
            }
        }

        // ───────── 시전 ─────────

        void StartChannel(string label, float seconds, Action done, ChannelAnim anim = ChannelAnim.KneelWork)
        {
            unit.Stop();
            CurrentChannelAnim = anim;
            ChannelLabel = label;
            channelTotal = Mathf.Max(0.01f, seconds);
            channelTime = 0f;
            channelDone = done;
            channelStartPosition = transform.position;
            ChannelStarted?.Invoke(this, label, channelTotal);
        }

        void UpdateChannel(float dt)
        {
            // 움직이면 취소
            if ((transform.position - channelStartPosition).sqrMagnitude > 0.25f)
            {
                CancelActions();
                return;
            }

            channelTime += dt;
            if (channelTime >= channelTotal)
            {
                var done = channelDone;
                ClearActions(true);
                done();
            }
        }
    }
}
