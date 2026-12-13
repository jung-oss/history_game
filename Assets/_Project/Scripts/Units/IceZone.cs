using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 얼어붙은 강. 미끄러워서 걷는 속도가 느려진다.
    /// 뱃사공(IceGuide)이 가까이 있으면 얼음 길을 알려 주어 보통 속도로 건넌다.
    /// 흰 판으로 표시된다. (오브젝트 위치 = 구역 바닥 가운데)
    /// </summary>
    public class IceZone : MonoBehaviour
    {
        static readonly List<IceZone> all = new();

        [SerializeField, Tooltip("구역 크기 (가로 X, 높이 Y, 세로 Z)")]
        Vector3 size = new(10f, 3f, 20f);

        [SerializeField, Tooltip("안내 없이 얼음 위를 걸을 때 속도 배율")]
        float slowMultiplier = 0.45f;

        [SerializeField] Color color = new(0.85f, 0.92f, 1f, 0.55f);

        /// <summary>이 위치에서의 이동 속도 배율 (얼음 밖이거나 안내가 있으면 1)</summary>
        public static float SpeedMultiplierAt(Vector3 worldPoint)
        {
            foreach (var zone in all)
            {
                if (!zone.ContainsPoint(worldPoint))
                    continue;
                return IceGuide.IsGuided(worldPoint) ? 1f : zone.slowMultiplier;
            }
            return 1f;
        }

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
            quad.name = "IceVisual";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(transform, false);
            quad.transform.localPosition = new Vector3(0f, 0.04f, 0f);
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
            Gizmos.color = new Color(0.7f, 0.9f, 1f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
