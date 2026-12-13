using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 땅 위에 색 판을 깐다 (회색 상자 단계에서 강물·다리 바닥 등을 구분하기 위해).
    /// 충돌체가 없어서 길찾기·클릭·시야에 영향을 주지 않는다. (오브젝트 위치 = 판 가운데)
    /// </summary>
    public class GroundDecal : MonoBehaviour
    {
        [SerializeField, Tooltip("판 크기 (X, Z)")]
        Vector2 size = new(10f, 10f);

        [SerializeField] Color color = new(0.1f, 0.2f, 0.35f, 0.9f);

        [SerializeField, Tooltip("땅에서 띄우는 높이(m). 다른 판과 겹치면 조금씩 다르게")]
        float lift = 0.02f;

        void Start()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "DecalVisual";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, lift, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);

            var shader = Shader.Find("Sprites/Default");
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (shader != null)
                renderer.material = new Material(shader) { color = color };
        }

        void OnDrawGizmos()
        {
            Gizmos.color = color;
            Gizmos.DrawWireCube(transform.position, new Vector3(size.x, 0.05f, size.y));
        }
    }
}
