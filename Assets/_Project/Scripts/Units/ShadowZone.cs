using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 그림자 구역. 이 안에서 웅크린 유닛은 적에게 보이지 않는다.
    /// 땅 위에 어두운 판으로 표시된다. (오브젝트 위치 = 구역 바닥 가운데)
    /// </summary>
    public class ShadowZone : MonoBehaviour
    {
        static readonly List<ShadowZone> all = new();

        [SerializeField, Tooltip("구역 크기 (가로 X, 높이 Y, 세로 Z)")]
        Vector3 size = new(4f, 3f, 4f);

        [SerializeField] Color color = new(0f, 0f, 0.05f, 0.45f);

        /// <summary>이 위치가 어느 그림자 구역 안에 있는가</summary>
        public static bool Contains(Vector3 worldPoint)
        {
            foreach (var zone in all)
                if (zone.ContainsPoint(worldPoint))
                    return true;
            return false;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "ShadowVisual";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(size.x, size.z, 1f);

            var shader = Shader.Find("Sprites/Default");
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (shader != null)
                renderer.material = new Material(shader) { color = color };
        }

        bool ContainsPoint(Vector3 worldPoint)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(p.x) <= size.x * 0.5f
                && Mathf.Abs(p.z) <= size.z * 0.5f
                && p.y >= -1f && p.y <= size.y;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.2f, 0.6f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
