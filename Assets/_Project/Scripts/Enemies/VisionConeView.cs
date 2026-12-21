using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 적의 시야 원뿔을 땅 위에 그린다. 벽에 가린 부분은 잘린다.
    /// 진한 부분 = 가까운 시야(빨리 발견), 옅은 부분 = 먼 시야. 색 = 경계 상태.
    /// 적 오브젝트(EnemyController)에 붙이면 자식으로 그림 오브젝트를 만든다.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public class VisionConeView : MonoBehaviour
    {
        [SerializeField, Range(8, 120), Tooltip("원뿔을 나누는 칸 수. 클수록 벽 경계가 매끄럽다")]
        int segments = 40;

        [SerializeField, Tooltip("땅에서 띄우는 높이(m). 땅과 겹쳐 깜빡이면 올린다")]
        float groundOffset = 0.05f;

        EnemyController enemy;
        Transform view;
        Mesh mesh;

        Vector3[] vertices;
        Color[] colors;
        int[] triangles;

        void Awake()
        {
            enemy = GetComponent<EnemyController>();

            var go = new GameObject("VisionCone");
            view = go.transform;
            view.SetParent(transform, false);

            mesh = new Mesh { name = "VisionConeMesh" };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // 정점 색과 투명도를 그대로 쓰는 셰이더
            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            renderer.sharedMaterial = new Material(shader) { name = "VisionConeMaterial" };

            // 정점: 광선마다 [가까운 안쪽, 가까운 바깥쪽(먼 색), 먼 끝] + 중심 1개
            int rays = segments + 1;
            vertices = new Vector3[1 + rays * 3];
            colors = new Color[vertices.Length];
            triangles = new int[segments * 9];

            for (int i = 0; i < segments; i++)
            {
                int a = 1 + i * 3;
                int b = 1 + (i + 1) * 3;
                int t = i * 9;
                // 가까운 부채꼴 조각
                triangles[t] = 0;
                triangles[t + 1] = a;
                triangles[t + 2] = b;
                // 먼 띠 조각 (사각형 = 삼각형 2개)
                triangles[t + 3] = a + 1;
                triangles[t + 4] = a + 2;
                triangles[t + 5] = b + 2;
                triangles[t + 6] = a + 1;
                triangles[t + 7] = b + 2;
                triangles[t + 8] = b + 1;
            }
        }

        void Start()
        {
            // 발밑 높이 맞추기 (적의 Scale은 LateUpdate에서 상쇄)
            view.localPosition = Vector3.zero;
        }

        void LateUpdate()
        {
            var data = enemy.Data;
            if (data == null)
                return;

            // 기절·포박 중에는 시야가 없다
            if (!enemy.IsConscious)
            {
                if (mesh.vertexCount > 0)
                    mesh.Clear();
                return;
            }

            // 적의 크기(Scale)가 원뿔 크기에 섞이지 않게
            Vector3 s = transform.lossyScale;
            view.localScale = new Vector3(1f / Mathf.Max(0.001f, s.x), 1f / Mathf.Max(0.001f, s.y), 1f / Mathf.Max(0.001f, s.z));
            view.position = transform.position + Vector3.up * (enemy.FootOffset + groundOffset);

            float half = data.viewAngle * 0.5f;
            Vector3 eye = enemy.EyePosition;
            Color nearColor = StateColor(enemy.State, 0.35f);
            Color farColor = StateColor(enemy.State, 0.15f);

            vertices[0] = Vector3.zero;
            colors[0] = nearColor;

            for (int i = 0; i <= segments; i++)
            {
                float angle = -half + data.viewAngle * i / segments;
                Vector3 localDir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 worldDir = transform.rotation * localDir;
                worldDir.y = 0f;
                worldDir.Normalize();

                float reach = data.farDistance;
                if (Physics.Raycast(eye, worldDir, out var hit, data.farDistance, enemy.ObstacleMask, QueryTriggerInteraction.Ignore))
                    reach = hit.distance;

                float nearReach = Mathf.Min(data.nearDistance, reach);

                int v = 1 + i * 3;
                vertices[v] = localDir * nearReach;
                vertices[v + 1] = localDir * nearReach;
                vertices[v + 2] = localDir * reach;
                colors[v] = nearColor;
                colors[v + 1] = farColor;
                colors[v + 2] = farColor;
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// 상태별 색 — 연결 규칙 3-1 색 예약표(경계 단계 흰 → 노랑 → 주황 → 빨강)를 따른다.
        /// 순찰·대화 중 흰, 의심 노랑, 수색·동료 구하기 주황, 경보 빨강, 기절·포박·갇힘 회색.
        /// (파랑은 아군 색, 초록·보라는 예약표에 없어 쓰지 않는다)
        /// </summary>
        public static Color StateColor(AlertState state, float alpha)
        {
            Color c = state switch
            {
                AlertState.Patrol => new Color(1f, 1f, 1f),
                AlertState.Suspicious => new Color(1f, 0.9f, 0.25f),
                AlertState.Search => new Color(1f, 0.6f, 0.15f),
                AlertState.Alarm => new Color(1f, 0.2f, 0.2f),
                AlertState.Distracted => new Color(1f, 1f, 1f),
                AlertState.Reviving => new Color(1f, 0.6f, 0.15f),
                AlertState.Unconscious => new Color(0.7f, 0.7f, 0.7f),
                AlertState.TiedUp => new Color(0.6f, 0.6f, 0.6f),
                AlertState.Confined => new Color(0.6f, 0.6f, 0.6f),
                _ => Color.white
            };
            c.a = alpha;
            return c;
        }

        void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
