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
        [SerializeField] protected AbilityData data;

        protected Hero hero;
        protected Unit unit;

        public AbilityData Data => data;
        public virtual AbilityTargetType TargetType => data != null ? data.targetType : AbilityTargetType.Self;
        public string DisplayName => data != null ? data.displayName : GetType().Name;
        public float CooldownLeft { get; private set; }

        /// <summary>지금 쓰면 드는 기력 (켜고 끄는 능력은 끌 때 0)</summary>
        public virtual float CurrentCost => data != null ? data.energyCost : 0f;

        /// <summary>켜져 있는 능력인가 (변장 등). 화면 표시에 쓴다</summary>
        public virtual bool IsActive => false;

        protected virtual void Awake()
        {
            hero = GetComponent<Hero>();
            unit = GetComponent<Unit>();
            if (data == null)
                Debug.LogWarning($"{name}의 {GetType().Name}: AbilityData가 비어 있습니다.", this);
        }

        protected virtual void Update()
        {
            if (CooldownLeft > 0f)
                CooldownLeft = Mathf.Max(0f, CooldownLeft - Time.deltaTime);
        }

        /// <summary>대상과 상관없이 지금 쓸 수 있는가. 안 되면 reason에 화면에 보일 이유.</summary>
        public virtual bool CanUse(out string reason)
        {
            reason = null;
            if (data == null) { reason = "능력 데이터 없음"; return false; }
            if (unit.IsCaptured) { reason = "붙잡혀 있음"; return false; }
            if (CooldownLeft > 0f) { reason = $"재사용 대기 {CooldownLeft:0.0}초"; return false; }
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
            OnExecute(target);
        }

        protected abstract void OnExecute(AbilityTarget target);
    }
}
