using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 영웅 능력의 공통 틀. 능력마다 이 클래스를 이어받아 OnExecute만 채운다.
    /// 영웅 오브젝트에 붙이며, 붙인 순서가 단축키 순서(1, 2, 3, 4)가 된다.
    /// </summary>
    [RequireComponent(typeof(Hero))]
    public abstract class HeroAbility : MonoBehaviour
    {
        // ───────── HUD 신호 (⑤가 듣는다. 연결 규칙 4절) ─────────

        /// <summary>재사용 대기가 시작됐을 때 (능력, 대기 시간 초). 능력 아이콘·이름은 ability.Data에서 읽는다</summary>
        public static event Action<HeroAbility, float> CooldownStarted;

        /// <summary>재사용 대기가 끝나 다시 쓸 수 있을 때</summary>
        public static event Action<HeroAbility> CooldownEnded;

        /// <summary>도구 개수가 바뀌었을 때 (능력, 남은 개수). 무제한 도구는 보내지 않는다</summary>
        public static event Action<HeroAbility, int> ChargesChanged;

        [SerializeField] protected AbilityData data;

        protected Hero hero;
        protected Unit unit;

        public AbilityData Data => data;
        public virtual AbilityTargetType TargetType => data != null ? data.targetType : AbilityTargetType.Self;
        public string DisplayName => data != null ? data.displayName : GetType().Name;
        public float CooldownLeft { get; private set; }

        // ───────── 도구 개수 (특수기술·아이템 문서 5-3: 횟수 제한은 도구 개수로 보여 준다) ─────────

        /// <summary>이 능력이 쓰는 도구 이름 (예: 돌멩이). null이면 도구 칸에 보이지 않는다</summary>
        public virtual string ToolName => null;

        /// <summary>도구 기본 개수. -1 = 무제한. AbilityData.charges가 0이면 이 값을 쓴다</summary>
        protected virtual int DefaultCharges => -1;

        /// <summary>최대 개수. -1 = 무제한</summary>
        public int MaxCharges => data != null && data.charges != 0 ? data.charges : DefaultCharges;

        /// <summary>개수 제한이 있는가</summary>
        public bool HasCharges => MaxCharges >= 0;

        /// <summary>남은 개수 (무제한이면 의미 없음)</summary>
        public int Charges
        {
            get => charges;
            private set
            {
                if (charges == value)
                    return;
                charges = value;
                if (HasCharges)
                    ChargesChanged?.Invoke(this, charges);
            }
        }
        int charges = -1;

        /// <summary>도구를 최대 개수까지 채운다</summary>
        public void Refill() => Charges = Mathf.Max(0, MaxCharges);

        /// <summary>지금 쓰면 드는 기력 (켜고 끄는 능력은 끌 때 0)</summary>
        public virtual float CurrentCost => data != null ? data.energyCost : 0f;

        // ───────── 애니메이션 (애니메이션 구조 문서) ─────────

        /// <summary>실행하는 순간 한 번 나오는 동작 (Animator 트리거 이름, AnimNames). null이면 없음</summary>
        public virtual string ExecuteAnim => null;

        /// <summary>시전 시간(channelSeconds) 동안 반복하는 몸동작</summary>
        public virtual ChannelAnim ChannelAnim => ChannelAnim.KneelWork;

        /// <summary>켜져 있는 능력인가 (변장 등). 화면 표시에 쓴다</summary>
        public virtual bool IsActive => false;

        protected virtual void Awake()
        {
            hero = GetComponent<Hero>();
            unit = GetComponent<Unit>();
            if (data == null)
                Debug.LogWarning($"{name}의 {GetType().Name}: AbilityData가 비어 있습니다.", this);
            Refill();
        }

        protected virtual void Update()
        {
            if (CooldownLeft > 0f)
            {
                CooldownLeft = Mathf.Max(0f, CooldownLeft - Time.deltaTime);
                if (CooldownLeft <= 0f)
                    CooldownEnded?.Invoke(this);
            }
        }

        /// <summary>대상과 상관없이 지금 쓸 수 있는가. 안 되면 reason에 화면에 보일 이유.</summary>
        public virtual bool CanUse(out string reason)
        {
            reason = null;
            if (data == null) { reason = "능력 데이터 없음"; return false; }
            if (unit.IsCaptured) { reason = "붙잡혀 있음"; return false; }
            if (CooldownLeft > 0f) { reason = $"재사용 대기 {CooldownLeft:0.0}초"; return false; }
            if (HasCharges && Charges <= 0) { reason = $"{ToolName ?? "도구"} 없음"; return false; }
            if (hero.Energy < CurrentCost) { reason = "기력 부족"; return false; }
            return true;
        }

        /// <summary>이 대상에 쓸 수 있는가</summary>
        public virtual bool IsValidTarget(AbilityTarget target, out string reason)
        {
            reason = null;
            switch (TargetType)
            {
                case AbilityTargetType.Enemy when target.Enemy == null:
                    reason = "적을 골라야 합니다";
                    return false;
                case AbilityTargetType.Door when target.Door == null:
                    reason = "문을 골라야 합니다";
                    return false;
                case AbilityTargetType.Checkpoint when target.Checkpoint == null:
                    reason = "검문소 초소를 골라야 합니다";
                    return false;
            }
            return true;
        }

        /// <summary>실제로 쓴다. Hero가 범위·시전 시간을 다 처리한 뒤 부른다.</summary>
        public void Execute(AbilityTarget target)
        {
            hero.SpendEnergy(CurrentCost);
            CooldownLeft = data != null ? data.cooldown : 0f;
            if (CooldownLeft > 0f)
                CooldownStarted?.Invoke(this, CooldownLeft);
            if (HasCharges)
                Charges = Mathf.Max(0, Charges - 1);
            OnExecute(target);
            hero.NotifyAbilityExecuted(this);
        }

        protected abstract void OnExecute(AbilityTarget target);
    }
}
