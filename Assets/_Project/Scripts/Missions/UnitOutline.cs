using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 인물 테두리·실루엣 색을 정한다 (건물 가림 처리 1단계 B, 기획 7절).
    /// - 그리기는 URP 렌더러 기능 "Render Objects"가 한다(가이드 10). 이 컴포넌트는 인물마다 색만 넣는다.
    /// - 아군(Unit): OwnerIndex로 1P·2P 색. 적(EnemyController): 경계 단계(State)가 바뀔 때마다 색.
    /// - 값은 OutlineColors 데이터. 색약 모드가 바뀌면 다시 칠한다.
    /// - 맵 빌더가 씬을 만들 때 영웅·아군·적에 붙인다. 손으로 붙이지 않는다.
    /// 다른 갈래가 같은 렌더러에 MaterialPropertyBlock을 쓰더라도 지우지 않도록, 읽고-고치고-쓴다.
    /// </summary>
    public class UnitOutline : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_OutlineColor");
        static readonly int FillId = Shader.PropertyToID("_OutlineFill");
        static readonly int RimId = Shader.PropertyToID("_OutlineRim");

        [SerializeField] OutlineColors colors;

        Unit unit;
        EnemyController enemy;
        Renderer[] renderers;
        MaterialPropertyBlock block;
        OutlineStyle style;

        void Awake()
        {
            unit = GetComponent<Unit>();
            enemy = GetComponent<EnemyController>();
            block = new MaterialPropertyBlock();
        }

        void OnEnable()
        {
            EnemyController.AlertStateChanged += OnAlertStateChanged;
            OutlineColors.ModeChanged += Refresh;
        }

        void OnDisable()
        {
            EnemyController.AlertStateChanged -= OnAlertStateChanged;
            OutlineColors.ModeChanged -= Refresh;
        }

        // 모델(③)은 씬을 만들 때 이미 붙어 있다. 그래도 Start에서 한 번 더 모아 늦게 붙은 것도 잡는다
        void Start()
        {
            CollectRenderers();
            Refresh();
        }

        /// <summary>모델이 바뀌었을 때 다시 모은다</summary>
        public void CollectRenderers()
        {
            // 몸(모델)만: ③의 모델 붙이기가 모델을 주인과 같은 레이어(Unit·Enemy)에 넣는다.
            // 시야 원뿔·소리 고리처럼 레이어가 다른 표시는 건드리지 않는다
            int layer = gameObject.layer;
            var all = GetComponentsInChildren<Renderer>(true);
            var list = new System.Collections.Generic.List<Renderer>(all.Length);
            foreach (var r in all)
                if ((r is SkinnedMeshRenderer || r is MeshRenderer) && r.gameObject.layer == layer)
                    list.Add(r);
            renderers = list.ToArray();
        }

        void OnAlertStateChanged(EnemyController who, AlertState state)
        {
            if (who == enemy)
                Refresh();
        }

        void Refresh()
        {
            if (colors == null || renderers == null)
                return;
            if (enemy != null)
                style = colors.Enemy(enemy.State);
            else if (unit != null)
                style = colors.Hero(unit.OwnerIndex);
            else
                return;
            Apply(style.color.a);
        }

        void Update()
        {
            if (style.blinkHz <= 0f)
                return;
            // 깜빡임: 초당 3번 이하 (효과 공통 규칙). 꺼지지 않고 옅어지기만 한다
            float hz = Mathf.Min(style.blinkHz, 3f);
            float wave = 0.5f + 0.5f * Mathf.Cos(Time.unscaledTime * hz * 2f * Mathf.PI);
            Apply(style.color.a * Mathf.Lerp(0.35f, 1f, wave));
        }

        void Apply(float alpha)
        {
            var c = style.color;
            c.a = alpha;
            foreach (var r in renderers)
            {
                if (r == null)
                    continue;
                r.GetPropertyBlock(block);
                block.SetColor(ColorId, c);
                block.SetFloat(FillId, style.fill);
                block.SetFloat(RimId, style.rim);
                r.SetPropertyBlock(block);
            }
        }
    }
}
