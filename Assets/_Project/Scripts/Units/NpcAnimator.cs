using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 조작하지 않는 인물(연락원, 실존 인물 자리 등)의 3D 모델 Animator에 이동 속도를 넘긴다.
    ///  · MoveSpeed: 실제 이동 속도(m/s) → 대기·걷기·달리기
    ///  · 3D 모델이 있으면 원래 캡슐 몸통을 화면에서 숨긴다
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
                if (p.name == AnimNames.MoveSpeed)
                    hasMoveSpeed = true;
            if (hidePlaceholderBody && TryGetComponent<Renderer>(out var body))
                body.enabled = false;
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
