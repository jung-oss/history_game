using System.Collections.Generic;
using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 검문소 (압록강 철교 입구 등). 이 오브젝트는 초소 건물이고, 검문 구역은 zoneCenter·zoneSize로 정한다.
    ///
    /// 검문 구역에 들어간 유닛은 차례로 이렇게 판단한다 (특수기술·아이템 문서 5-2):
    ///  1. 통과 허가가 남아 있으면 지나간다 (위조 통행증이 통했거나, 진짜 통행증을 이미 냈음)
    ///  2. 이 관할의 진짜 통행증이 있으면 저절로 내고 지나간다 (확률 없음, 쓰면 사라짐)
    ///  3. 아무것도 없으면 헌병이 모두 경보를 울린다 (변장·웅크림과 상관없음)
    /// 위조 통행증은 변장 요원이 초소에 "보여 주는" 능력이라, 확률로 들킬 수 있다 (ForgedPassAbility).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Checkpoint : MonoBehaviour
    {
        static readonly List<Checkpoint> all = new();

        /// <summary>현재 씬의 모든 검문소</summary>
        public static IReadOnlyList<Checkpoint> All => all;

        [SerializeField] string displayName = "검문소";

        [SerializeField, Tooltip("이 검문소의 관할. 같은 관할의 통행증만 통한다")]
        Jurisdiction jurisdiction = Jurisdiction.JapanesePolice;

        [SerializeField, Tooltip("검문 구역 가운데 (월드 좌표, 바닥 높이)")]
        Vector3 zoneCenter;

        [SerializeField, Tooltip("검문 구역 크기 (X, 높이, Z)")]
        Vector3 zoneSize = new(4f, 3f, 3f);

        [SerializeField, Tooltip("검문하는 헌병들. 깨어 있는 헌병이 하나도 없으면 검문하지 않는다")]
        EnemyController[] guards;

        [SerializeField, Tooltip("진짜 통행증을 내면 이 시간(초) 동안 구역을 지나갈 수 있다")]
        float realPassClearSeconds = 20f;

        [SerializeField, Tooltip("깨어 있는 밀정이 이 거리(m) 안에 있으면 '밀정이 보는 검문'이 된다")]
        float spyWatchRadius = 12f;

        readonly HashSet<Unit> alarmed = new();
        System.Random rng;

        public string DisplayName => displayName;
        public Jurisdiction Jurisdiction => jurisdiction;
        public Vector3 ZoneCenter => zoneCenter;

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

        void Awake()
        {
            // 판정 값은 미션을 시작할 때 정해진다. 같은 미션·같은 검문소면 다시 해도 같은 순서로 나온다
            // (다시 불러오기로 결과를 바꿀 수 없게. 조건을 바꾸면 결과가 달라질 수 있다)
            rng = new System.Random(StableHash(SceneManager.GetActiveScene().name + "/" + displayName));
        }

        void Start()
        {
            // 검문 구역을 관할 색 판으로 표시 (일본 경찰 = 붉음, 중국 관헌 = 노랑, 러시아 철도 = 푸름)
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CheckpointZone";
            Destroy(quad.GetComponent<Collider>());
            quad.transform.position = zoneCenter + Vector3.up * 0.05f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            quad.transform.localScale = new Vector3(zoneSize.x, zoneSize.z, 1f);
            quad.transform.SetParent(transform, true);

            var color = JurisdictionInfo.Color(jurisdiction);
            color.a = 0.25f;
            var shader = Shader.Find("Sprites/Default");
            var renderer = quad.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (shader != null)
                renderer.material = new Material(shader) { color = color };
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

                // 진짜 통행증은 저절로 낸다
                if (unit.TryUsePass(jurisdiction))
                {
                    unit.GrantPass(realPassClearSeconds);
                    Hero.Announce(unit, $"{displayName}: 진짜 통행증({JurisdictionInfo.Name(jurisdiction)}용)을 내고 통과");
                    RequestFrisk(unit);
                    continue;
                }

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

        // ───────── 위조 서류 판정 ─────────

        /// <summary>깨어 있는 밀정이 이 검문을 보고 있는가</summary>
        public bool SpyWatching
        {
            get
            {
                foreach (var e in EnemyController.All)
                {
                    if (e == null || !e.IsConscious || e.Data == null || !e.Data.seesThroughDisguise)
                        continue;
                    Vector3 d = e.transform.position - zoneCenter;
                    d.y = 0f;
                    if (d.magnitude <= spyWatchRadius)
                        return true;
                }
                return false;
            }
        }

        /// <summary>헌병 중 하나라도 '의심' 단계 이상인가</summary>
        public bool GuardsSuspicious
        {
            get
            {
                if (guards == null)
                    return false;
                foreach (var g in guards)
                    if (g != null && g.IsConscious &&
                        (g.State == AlertState.Suspicious || g.State == AlertState.Search || g.State == AlertState.Alarm))
                        return true;
                return false;
            }
        }

        /// <summary>근처(25m)에 경보 중인 적이 있는가</summary>
        public bool AreaAlarmed
        {
            get
            {
                foreach (var e in EnemyController.All)
                {
                    if (e == null || e.State != AlertState.Alarm)
                        continue;
                    Vector3 d = e.transform.position - zoneCenter;
                    d.y = 0f;
                    if (d.magnitude <= 25f)
                        return true;
                }
                return false;
            }
        }

        /// <summary>다음 판정 값 (0~100). 시도할 때마다 정해진 순서로 하나씩 나온다</summary>
        public float NextRoll() => (float)(rng.NextDouble() * 100.0);

        /// <summary>
        /// 통행증을 낸 사람을 몸수색한다 (결정 기록 12-18 — 검문소를 지날 때도). 가장 가까운 깨어 있는 검문 경비가 한다.
        /// 검사 중에 달아나면 경보. SpycraftRules.friskAtCheckpoint를 끄면 하지 않는다.
        /// </summary>
        public void RequestFrisk(Unit unit)
        {
            if (unit == null || guards == null || !SpycraftRules.Current.friskAtCheckpoint)
                return;
            EnemyController best = null;
            float bestDist = float.MaxValue;
            foreach (var g in guards)
            {
                if (g == null || !g.CanFrisk(unit, true))
                    continue;
                float d = (g.transform.position - unit.transform.position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = g;
                }
            }
            if (best != null)
                best.BeginFrisk(unit, true);
        }

        /// <summary>위조가 들켰다: 헌병들이 그 사람을 의심해 수색 단계로 쫓는다 (바로 붙잡지는 않음)</summary>
        public void ReportForgery(Unit unit)
        {
            if (guards == null)
                return;
            foreach (var g in guards)
                if (g != null)
                    g.SuspectUnit(unit);
        }

        static int StableHash(string s)
        {
            unchecked
            {
                int h = (int)2166136261;
                foreach (char c in s)
                    h = (h ^ c) * 16777619;
                return h;
            }
        }

        void OnDrawGizmos()
        {
            var c = JurisdictionInfo.Color(jurisdiction);
            Gizmos.color = new Color(c.r, c.g, c.b, 0.9f);
            Gizmos.DrawWireCube(zoneCenter + Vector3.up * zoneSize.y * 0.5f, zoneSize);
        }
    }
}
