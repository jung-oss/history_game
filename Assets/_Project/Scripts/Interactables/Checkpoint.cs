using System.Collections.Generic;
using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 검문소 (압록강 철교 입구 등). 이 오브젝트는 초소 건물이고, 검문 구역은 zoneCenter·zoneSize로 정한다.
    /// 통행증 없이 검문 구역에 들어간 유닛은 변장·웅크림과 상관없이 바로 경보가 울린다.
    /// 변장 요원의 "위조 통행증"을 보여 주면 일정 시간 지나갈 수 있다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        static readonly List<Checkpoint> all = new();

        /// <summary>현재 씬의 모든 검문소</summary>
        public static IReadOnlyList<Checkpoint> All => all;

        [SerializeField] string displayName = "검문소";

        [SerializeField, Tooltip("검문 구역 가운데 (월드 좌표, 바닥 높이)")]
        Vector3 zoneCenter;

        [SerializeField, Tooltip("검문 구역 크기 (X, 높이, Z)")]
        Vector3 zoneSize = new(4f, 3f, 3f);

        [SerializeField, Tooltip("검문하는 헌병들. 깨어 있는 헌병이 하나도 없으면 검문하지 않는다")]
        EnemyController[] guards;

        [SerializeField] Color zoneColor = new(1f, 0.3f, 0.2f, 0.25f);

        readonly HashSet<Unit> alarmed = new();

        public string DisplayName => displayName;

        /// <summary>깨어 있는 헌병이 하나라도 있는가</summary>
        public bool IsManned
        {
            get
            {
                if (guards == null)
                    return false;
                foreach (var g in guards)
                    if (g != null && g.IsConscious)
                        return true;
                return false;
            }
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        void Start()
        {
            // 검문 구역을 붉은 판으로 표시
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CheckpointZone";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.position = zoneCenter + Vector3.up * 0.05f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(zoneSize.x, zoneSize.z, 1f);
            quad.transform.SetParent(transform, true);

            var shader = Shader.Find("Sprites/Default");
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (shader != null)
                renderer.material = new Material(shader) { color = zoneColor };
        }

        void Update()
        {
            if (!IsManned)
                return;

            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured || !InZone(unit.transform.position))
                {
                    alarmed.Remove(unit);
                    continue;
                }
                if (unit.HasPass || alarmed.Contains(unit))
                    continue;

                // 통행증 없이 들어왔다 → 헌병 모두 경보
                alarmed.Add(unit);
                foreach (var g in guards)
                    if (g != null)
                        g.RaiseAlarm(unit);
            }
        }

        public bool InZone(Vector3 worldPoint)
        {
            Vector3 p = worldPoint - zoneCenter;
            return Mathf.Abs(p.x) <= zoneSize.x * 0.5f
                && Mathf.Abs(p.z) <= zoneSize.z * 0.5f
                && p.y >= -1f && p.y <= zoneSize.y;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(zoneCenter + Vector3.up * zoneSize.y * 0.5f, zoneSize);
        }
    }
}
