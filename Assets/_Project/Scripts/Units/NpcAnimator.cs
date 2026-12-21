using HistoryGame.Interactables;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 조작하지 않는 인물(연락원, 실존 인물 자리 등)의 3D 모델 Animator에 이동 속도를 넘긴다.
    ///  · MoveSpeed: 실제 이동 속도(m/s) → 대기·걷기·달리기
    ///  · 3D 모델이 있으면 원래 캡슐 몸통을 화면에서 숨긴다
    ///  · 접선 후보(LiaisonCandidate)가 머뭇거리면(Hesitated) Hesitate 동작 (밀정만)
    ///  · 암구호 반응(Spoke): 답례(Countersign, 진짜만) / 어깨 으쓱(Puzzled, 둘 다 같음)
    /// Unit이 붙은 협력자(뱃사공 등)는 이것 대신 UnitAnimator를 쓴다.
    /// CharacterAnimationSetup이 모델을 붙일 때 함께 붙인다.
    /// </summary>
    public class NpcAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("비워 두면 자식에서 찾는다")]
        Animator animator;

        [SerializeField, Tooltip("값이 바뀌는 부드러움(초)")]
        float speedDamping = 0.1f;

        [SerializeField, Tooltip("3D 모델이 있으면 원래 캡슐 몸통을 화면에서 숨긴다")]
        bool hidePlaceholderBody = true;

        Vector3 lastPosition;
        bool hasMoveSpeed;
        readonly System.Collections.Generic.HashSet<string> triggers = new();

        void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            lastPosition = transform.position;
        }

        void Start()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
                return;
            foreach (var p in animator.parameters)
            {
                if (p.name == AnimNames.MoveSpeed)
                    hasMoveSpeed = true;
                else if (p.type == AnimatorControllerParameterType.Trigger)
                    triggers.Add(p.name);
            }
            if (hidePlaceholderBody && TryGetComponent<Renderer>(out var body))
                body.enabled = false;
        }

        void OnEnable()
        {
            LiaisonCandidate.Hesitated += OnHesitated;
            LiaisonCandidate.Spoke += OnSpoke;
        }

        void OnDisable()
        {
            LiaisonCandidate.Hesitated -= OnHesitated;
            LiaisonCandidate.Spoke -= OnSpoke;
        }

        bool IsMe(LiaisonCandidate c) =>
            c != null && (c.gameObject == gameObject || c.transform.IsChildOf(transform));

        void Fire(string trigger)
        {
            if (animator != null && triggers.Contains(trigger))
                animator.SetTrigger(trigger);
        }

        // 암구호를 들은 반응: 맞으면 진짜만 답례, 틀리면 둘 다 똑같이 어깨 으쓱 (겉으로 구분되지 않게)
        void OnSpoke(Hero hero, LiaisonCandidate candidate, int index, LiaisonReply reply)
        {
            if (!IsMe(candidate))
                return;
            if (reply == LiaisonReply.Countersign) Fire(AnimNames.Countersign);
            else if (reply == LiaisonReply.Puzzled) Fire(AnimNames.Puzzled);
            // Hesitant(밀정 + 맞는 암구호)는 Hesitated 신호로 따로 온다
        }

        void OnHesitated(LiaisonCandidate candidate, float seconds)
        {
            // 동작 길이 1.5초 = ② SpycraftRules.hesitationSeconds 기본값. 값이 달라도 동작은 한 번만 한다.
            if (IsMe(candidate))
                Fire(AnimNames.Hesitate);
        }

        void Update()
        {
            if (animator == null || !hasMoveSpeed)
                return;
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            lastPosition = transform.position;
            animator.SetFloat(AnimNames.MoveSpeed, delta.magnitude / dt, speedDamping, dt);
        }
    }
}
