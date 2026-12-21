using System.Collections.Generic;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 적의 움직임·상태를 3D 모델의 Animator에 넘긴다.
    ///  · MoveSpeed (m/s): 순찰 2 → 걷기, 추격 4.5 → 달리기
    ///  · Knocked: 기절 1 / 포박 2 / 업힘 3 → 늘어진 자세·묶인 자세
    ///  · Channel: 동료를 풀어 주는 중(다가가 멈췄을 때) → 무릎 꿇고 손 작업 / 몸수색 중 → 더듬기
    ///  · 개: 먹이 먹는 중 → 냄새 맡기, 개집에 갇힘 → 엎드림
    ///  · 철교 등불 보초: SweepStarted → 등불 들어 비추기 (LanternSweep)
    /// 쓰러질 때 적 오브젝트가 통째로 눕는데, 캡슐 중심 높이만큼 떠 보이지 않도록 모델을 바닥 쪽으로 내린다.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class EnemyAnimator : MonoBehaviour
    {
        [SerializeField, Tooltip("비워 두면 자식에서 찾는다")]
        Animator animator;

        [SerializeField, Tooltip("값이 바뀌는 부드러움(초)")]
        float speedDamping = 0.1f;

        [SerializeField, Tooltip("누웠을 때 몸 두께의 절반(m). 모델이 바닥에 닿도록 내리는 양에 쓴다")]
        float lyingHalfThickness = 0.12f;

        [SerializeField, Tooltip("3D 모델이 있으면 원래 캡슐 몸통을 화면에서 숨긴다 (충돌·시야는 그대로)")]
        bool hidePlaceholderBody = true;

        EnemyController enemy;
        Transform model;
        Vector3 modelBasePosition;
        Vector3 lastPosition;
        readonly HashSet<string> parameters = new();

        void Awake()
        {
            enemy = GetComponent<EnemyController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            lastPosition = transform.position;
        }

        void OnEnable() => EnemyController.SweepStarted += OnSweepStarted;
        void OnDisable() => EnemyController.SweepStarted -= OnSweepStarted;

        void OnSweepStarted(EnemyController who, float degrees, float seconds)
        {
            if (who == enemy && animator != null && Has(AnimNames.LanternSweep))
                animator.SetTrigger(AnimNames.LanternSweep);
        }

        void Start()
        {
            if (animator == null)
                return;

            model = animator.transform;
            modelBasePosition = model.localPosition;
            foreach (var p in animator.parameters)
                parameters.Add(p.name);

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

            bool down = enemy.IsDown;
            float speed = down ? 0f : delta.magnitude / dt;
            if (Has(AnimNames.MoveSpeed))
                animator.SetFloat(AnimNames.MoveSpeed, speed, speedDamping, dt);

            if (Has(AnimNames.Knocked))
            {
                var d = KnockedAnim.None;
                if (enemy.IsCarried) d = KnockedAnim.Carried;
                else if (enemy.IsAnimal && enemy.State == AlertState.Confined) d = KnockedAnim.Unconscious; // 갇힌 개: 엎드림(Dog_Lie)
                else if (enemy.State == AlertState.TiedUp) d = KnockedAnim.TiedUp;
                else if (enemy.State == AlertState.Unconscious) d = KnockedAnim.Unconscious;
                animator.SetInteger(AnimNames.Knocked, (int)d);
            }

            if (Has(AnimNames.Alert))
            {
                var a = AlertAnim.None;
                if (!down)
                {
                    if (enemy.IsEating) a = AlertAnim.Sniff;   // 먹이 먹는 중: 먹는 동작 대신 냄새 맡기(고개 숙임)
                    else if (enemy.State == AlertState.Alarm) a = AlertAnim.Bark;
                    else if (enemy.State == AlertState.Suspicious || enemy.State == AlertState.Search) a = AlertAnim.Sniff;
                }
                animator.SetInteger(AnimNames.Alert, (int)a);
            }

            if (Has(AnimNames.Channel))
            {
                // 동료에게 다가가 멈춰 서면 풀어 주는 중
                bool reviving = enemy.State == AlertState.Reviving && speed < 0.2f;
                var ch = ChannelAnim.None;
                if (enemy.IsFrisking) ch = ChannelAnim.Frisk;            // 몸수색 (②, 3초)
                else if (reviving) ch = ChannelAnim.KneelWork;
                animator.SetInteger(AnimNames.Channel, (int)ch);
            }

            // 누운 상태: 오브젝트가 X축으로 90도 돌아 있으므로 모델의 로컬 +Z가 세계 아래쪽이다
            // 오브젝트가 서 있는 채로 쓰러진 경우(동물 — 눕는 동작이 스스로 몸을 낮춤)에는 내리지 않는다
            if (down && !enemy.IsCarried && transform.up.y < 0.5f)
            {
                float lyingCenter = 0.5f * transform.localScale.x;           // EnemyController.LyingHeight와 같은 값
                float drop = Mathf.Max(0f, lyingCenter - lyingHalfThickness);
                model.localPosition = modelBasePosition + new Vector3(0f, 0f, drop / Mathf.Max(0.01f, transform.localScale.z));
            }
            else
            {
                model.localPosition = modelBasePosition;
            }
        }

        bool Has(string name) => parameters.Contains(name);
    }
}
