using System.Collections.Generic;
using HistoryGame.Abilities;
using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 영웅의 움직임·상태·능력을 3D 모델의 Animator에 넘긴다.
    ///  · MoveSpeed: 실제 이동 속도(m/s) → 대기·걷기·달리기 / 웅크려 대기·걷기
    ///  · Crouch, Captured(붙잡힘), Channel(시전 중 몸동작)
    ///  · 능력 실행 순간의 트리거(던지기, 내려치기, 줍기, 변장, 통행증, 말 걸기)
    ///  · 업고 있으면 Carry 레이어(상체)를 켠다
    ///  · 문서를 줍거나 은닉처에 두면 줍기 동작
    /// 컨트롤러에 없는 파라미터는 건너뛴다 (경고가 쏟아지지 않게).
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class UnitAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("비워 두면 자식에서 찾는다")]
        Animator animator;

        [SerializeField, Tooltip("값이 바뀌는 부드러움(초)")]
        float speedDamping = 0.1f;

        [SerializeField, Tooltip("업기 상체 레이어가 켜지고 꺼지는 속도(초당)")]
        float carryBlendSpeed = 4f;

        [SerializeField, Tooltip("3D 모델이 있으면 원래 캡슐 몸통을 화면에서 숨긴다 (충돌·클릭은 그대로)")]
        bool hidePlaceholderBody = true;

        Unit unit;
        Hero hero;
        Vector3 lastPosition;
        bool lastCarriesDocuments;
        int carryLayer = -1;
        float carryWeight;
        readonly HashSet<string> parameters = new();

        void Awake()
        {
            unit = GetComponent<Unit>();
            hero = GetComponent<Hero>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            lastPosition = transform.position;
        }

        void OnEnable()
        {
            if (hero != null)
                hero.AbilityExecuted += OnAbilityExecuted;
            EnemyController.FriskStarted += OnFriskStarted;
            EnemyController.FriskEnded += OnFriskEnded;
        }

        void OnDisable()
        {
            if (hero != null)
                hero.AbilityExecuted -= OnAbilityExecuted;
            EnemyController.FriskStarted -= OnFriskStarted;
            EnemyController.FriskEnded -= OnFriskEnded;
            beingFrisked = false;
        }

        // 몸수색 받는 동안 두 손 들기 (②의 신호)
        bool beingFrisked;
        void OnFriskStarted(EnemyController guard, Unit target, float seconds)
        {
            if (target == unit) beingFrisked = true;
        }
        void OnFriskEnded(EnemyController guard, Unit target, FriskResult result)
        {
            if (target == unit) beingFrisked = false;
        }

        void Start()
        {
            if (animator == null)
                return;

            foreach (var p in animator.parameters)
                parameters.Add(p.name);
            carryLayer = animator.GetLayerIndex(AnimNames.CarryLayer);
            lastCarriesDocuments = unit.CarriesDocuments;

            // 캡슐은 끄지 않고 그리기만 멈춘다. 발밑 선택 원판 위치 계산(Renderer.bounds)이 그대로 동작한다.
            if (hidePlaceholderBody)
            {
                var body = GetComponent<MeshRenderer>();
                if (body != null)
                    body.forceRenderingOff = true;
            }
        }

        void Update()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            float speed = unit.IsCaptured ? 0f : delta.magnitude / dt;

            if (Has(AnimNames.MoveSpeed))
                animator.SetFloat(AnimNames.MoveSpeed, speed, speedDamping, dt);
            if (Has(AnimNames.Crouch))
                animator.SetBool(AnimNames.Crouch, unit.IsCrouched && !unit.IsCarrying);
            if (Has(AnimNames.Captured))
                animator.SetBool(AnimNames.Captured, unit.IsCaptured);
            if (Has(AnimNames.Traverse))
                animator.SetInteger(AnimNames.Traverse, unit.IsCaptured ? 0 : (int)traversal);
            if (Has(AnimNames.Channel))
            {
                var ch = hero != null && hero.IsChanneling ? hero.CurrentChannelAnim : ChannelAnim.None;
                if (ch == ChannelAnim.None && beingFrisked && !unit.IsCaptured)
                    ch = ChannelAnim.Frisked;
                animator.SetInteger(AnimNames.Channel, (int)ch);
            }

            // 업고 있으면 상체 레이어
            if (carryLayer >= 0)
            {
                float target = unit.IsCarrying && !unit.IsCaptured ? 1f : 0f;
                carryWeight = Mathf.MoveTowards(carryWeight, target, carryBlendSpeed * dt);
                animator.SetLayerWeight(carryLayer, carryWeight);
            }

            // 문서를 줍거나 내려놓은 순간
            if (unit.CarriesDocuments != lastCarriesDocuments)
            {
                lastCarriesDocuments = unit.CarriesDocuments;
                Trigger(AnimNames.PickUp);
            }
        }

        void OnAbilityExecuted(HeroAbility ability)
        {
            Trigger(ability.ExecuteAnim);
        }

        /// <summary>
        /// 이동 지점을 지나는 동안의 동작 (②의 이동 규칙이 부른다). 시작할 때 그 번호, 끝나면 None.
        /// 1~3(담·창문)은 한 번 나오는 동작이라 지나는 시간을 동작 길이(0.8·1.6·1.2초)에 맞추면 자연스럽다.
        /// 4~7(사다리·트러스·밧줄·개구멍)은 반복 동작 — 오를 때·내려갈 때 같은 동작을 쓴다.
        /// </summary>
        public void SetTraversal(TraversalKind kind) => traversal = kind;

        public TraversalKind CurrentTraversal => traversal;
        TraversalKind traversal;

        /// <summary>한 번 나오는 동작을 튼다 (다른 스크립트에서도 쓸 수 있다)</summary>
        public void Trigger(string name)
        {
            if (animator == null || string.IsNullOrEmpty(name) || !Has(name))
                return;
            animator.SetTrigger(name);
        }

        bool Has(string name) => parameters.Contains(name);
    }
}
