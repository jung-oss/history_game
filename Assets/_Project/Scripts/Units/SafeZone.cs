using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 안전 구역. 일본 경찰권이 미치지 않는 곳 (예: 이륭양행 건물 안).
    /// 이 안의 유닛은 적에게 발견되지 않는다. (오브젝트 위치 = 구역 바닥 가운데)
    /// </summary>
    public class SafeZone : MonoBehaviour
    {
        static readonly List<SafeZone> all = new();

        [SerializeField, Tooltip("구역 크기 (가로 X, 높이 Y, 세로 Z)")]
        Vector3 size = new(10f, 3f, 10f);

        public static bool Contains(Vector3 worldPoint)
        {
            foreach (var zone in all)
                if (zone.ContainsPoint(worldPoint))
                    return true;
            return false;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        bool ContainsPoint(Vector3 worldPoint)
        {
            Vector3 p = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(p.x) <= size.x * 0.5f
                && Mathf.Abs(p.z) <= size.z * 0.5f
                && p.y >= -1f && p.y <= size.y;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
