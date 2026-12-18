using HistoryGame.Units;
using UnityEngine;
using UnityEngine.Rendering;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 잘라 보기·가림 숨기기: 영웅이
    ///   (1) 이 건물(2층·지붕) 아래에 들어가거나,
    ///   (2) 건물 북쪽 뒤 — 남쪽에서 내려다보는 카메라에서 이 건물에 가려지는 자리 — 에 있으면
    /// 이 부분을 숨긴다. 숨겨도 그림자는 남긴다(ShadowsOnly) — 갑자기 밝아지지 않게.
    /// Blender에서 이름이 Cutaway_ 또는 Occluder_ 로 시작하는 오브젝트에 "아트 입히기" 메뉴가 붙인다.
    ///
    /// 2층 집(2026-12-16): 벽·바닥 조각처럼 자기 크기가 집 넓이와 다른 부분은 useArea로 집 안 넓이를 따로 준다.
    /// 2층 바닥은 onlyWhenBelow를 켠다 — 영웅이 그 아래(1층)에 있을 때만 숨기고, 2층에 올라서면 다시 보인다.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class RoofCutaway : MonoBehaviour
    {
        [SerializeField, Tooltip("건물 바닥 넓이(X·Z)에서 안쪽으로 줄이는 여유(m)")]
        float inset = 0.3f;

        [SerializeField, Tooltip("건물 뒤(북쪽)도 볼지. 켜면 높이에 맞춰 가려지는 깊이를 계산한다")]
        bool hideWhenBehind = true;

        [SerializeField, Tooltip("카메라 내려다보는 각도(도). 가려지는 깊이 계산용")]
        float cameraPitch = 50f;

        [SerializeField, Tooltip("건물 옆으로 더 보는 여유(m)")]
        float sideMargin = 2f;

        [SerializeField, Tooltip("검사 간격(초)")]
        float interval = 0.15f;

        [SerializeField, Tooltip("켜면 '안에 있다'를 이 오브젝트 크기 대신 아래 넓이로 본다 (집 한 채의 안쪽)")]
        bool useArea;

        [SerializeField, Tooltip("집 안 넓이 (x, z 최소값과 너비·깊이, m)")]
        Rect area;

        [SerializeField, Tooltip("켜면 영웅이 이 부분보다 아래(바닥 높이 아래)에 있을 때만 숨긴다 — 2층 바닥용")]
        bool onlyWhenBelow;

        Renderer rend;
        Rect footprint;
        Rect behind;
        float bottomY;
        float timer;
        bool hidden;

        void Awake()
        {
            rend = GetComponent<Renderer>();
            var b = rend.bounds;
            footprint = useArea
                ? area
                : Rect.MinMaxRect(b.min.x + inset, b.min.z + inset, b.max.x - inset, b.max.z - inset);
            bottomY = b.min.y;
            // 높이 h인 건물은 북쪽으로 h / tan(각도) 만큼 땅을 가린다 (+ 사람 키 여유)
            float depth = (b.max.y + 1.7f) / Mathf.Tan(cameraPitch * Mathf.Deg2Rad) + 1f;
            behind = Rect.MinMaxRect(b.min.x - sideMargin, b.max.z - 0.5f, b.max.x + sideMargin, b.max.z + depth);
        }

        void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f)
                return;
            timer = interval;

            bool hide = false;
            foreach (var unit in Unit.All)
            {
                if (unit == null || unit.GetComponent<Hero>() == null)
                    continue;
                var p = unit.transform.position;
                var xz = new Vector2(p.x, p.z);
                bool inside = footprint.Contains(xz) && (!onlyWhenBelow || p.y < bottomY);
                if (inside || (hideWhenBehind && behind.Contains(xz)))
                {
                    hide = true;
                    break;
                }
            }

            if (hide == hidden)
                return;
            hidden = hide;
            rend.shadowCastingMode = hidden ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }

        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying)
                return;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.6f);
            Gizmos.DrawWireCube(new Vector3(behind.center.x, 0.1f, behind.center.y), new Vector3(behind.width, 0.2f, behind.height));
        }
    }
}
