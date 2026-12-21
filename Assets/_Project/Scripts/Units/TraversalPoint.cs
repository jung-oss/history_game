using System;
using System.Collections.Generic;
using HistoryGame.Enemies;
using Unity.AI.Navigation;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 이동 지점: 담·창문·사다리 등. ④가 맵 빌더에서 NavMeshLink와 **같은 오브젝트**에 붙인다.
    /// - 종류 번호(TraversalKind)를 담는다. ③은 같은 번호로 동작을 고른다.
    /// - 시작할 때 NavMeshLink의 영역(area)을 종류에 맞게 바꾼다 (TraversalRules.firstNavMeshArea부터) —
    ///   그래서 그 종류를 못 쓰는 인물·적은 길찾기에서 이 지점을 빼고 돌아간다. 영역은 손으로 정하지 않아도 된다.
    /// - 6 밧줄은 밧줄을 건 뒤에만 지날 수 있다(HangRope). 처음부터 걸려 있게 하려면 ropeHung을 켠다.
    /// 실제로 몸을 옮기는 일은 영웅의 TraversalMover가 한다.
    /// </summary>
    public class TraversalPoint : MonoBehaviour
    {
        static readonly List<TraversalPoint> all = new();

        /// <summary>현재 씬에서 켜진 모든 이동 지점</summary>
        public static IReadOnlyList<TraversalPoint> All => all;

        /// <summary>밧줄이 걸리거나 끊겼다 (지점, 걸렸는가)</summary>
        public static event Action<TraversalPoint, bool> RopeChanged;

        [SerializeField, Tooltip("이동 지점 종류 (연결 규칙 2절 번호표)")]
        TraversalKind kind = TraversalKind.LowWall;

        [SerializeField, Tooltip("6 밧줄만: 처음부터 밧줄이 걸려 있는가. 꺼 두면 밧줄 걸기 전에는 아무도 못 지난다")]
        bool ropeHung;

        NavMeshLink link;

        public TraversalKind Kind => kind;

        /// <summary>같은 오브젝트의 NavMeshLink (없으면 null — 표지만)</summary>
        public NavMeshLink Link => link;

        /// <summary>지금 지날 수 있는가 (밧줄 자리는 밧줄이 걸렸을 때만)</summary>
        public bool Open => kind != TraversalKind.Rope || ropeHung;

        public bool Bidirectional => link == null || link.bidirectional;

        void Awake()
        {
            link = GetComponent<NavMeshLink>();
            ApplyLink();
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>걸어 둔 밧줄 끝이 적(사람)의 눈에 띄면 끊긴다 (능력·이동 설계 6절)</summary>
        void Update()
        {
            if (kind != TraversalKind.Rope || !ropeHung || !TryGetEnds(out var a, out var b))
                return;
            float reach = TraversalRules.Current.ropeNoticeDistance;
            foreach (var enemy in EnemyController.All)
            {
                if (enemy.IsDown || enemy.Data.isAnimal || enemy.State == AlertState.Confined)
                    continue;
                if (Sees(enemy, a, reach) || Sees(enemy, b, reach))
                {
                    CutRope();
                    return;
                }
            }
        }

        static bool Sees(EnemyController enemy, Vector3 point, float reach)
        {
            Vector3 d = point - enemy.transform.position;
            d.y = 0f;
            float dist = d.magnitude;
            if (dist > reach)
                return false;
            if (dist < 0.5f || enemy.Data.viewAngle >= 359f)
                return true;
            return Vector3.Angle(enemy.transform.forward, d) <= enemy.Data.viewAngle * 0.5f;
        }

        /// <summary>링크의 영역·켜짐을 규칙에 맞춘다</summary>
        void ApplyLink()
        {
            if (link == null)
                return;
            int area = TraversalRules.Current.AreaFor(kind);
            if (area >= 0 && link.area != area)
            {
                // 껐다 켜서 바뀐 영역으로 다시 등록한다
                link.enabled = false;
                link.area = area;
            }
            link.enabled = Open;
        }

        /// <summary>밧줄을 건다 (밧줄 걸기 능력이 부른다). 그 뒤로 누구나 지난다</summary>
        public void HangRope()
        {
            if (kind != TraversalKind.Rope || ropeHung)
                return;
            ropeHung = true;
            ApplyLink();
            RopeChanged?.Invoke(this, true);
        }

        /// <summary>밧줄이 끊긴다 (적이 발견했을 때 등). 다시 걸어야 한다</summary>
        public void CutRope()
        {
            if (kind != TraversalKind.Rope || !ropeHung)
                return;
            ropeHung = false;
            ApplyLink();
            RopeChanged?.Invoke(this, false);
        }

        /// <summary>링크 두 끝의 월드 위치 (NavMeshLink가 없으면 false)</summary>
        public bool TryGetEnds(out Vector3 start, out Vector3 end)
        {
            start = end = transform.position;
            if (link == null)
                return false;
            start = link.startTransform != null ? link.startTransform.position : transform.TransformPoint(link.startPoint);
            end = link.endTransform != null ? link.endTransform.position : transform.TransformPoint(link.endPoint);
            return true;
        }

        [ContextMenu("시험: 밧줄 걸기")]
        void TestHang() => HangRope();

        [ContextMenu("시험: 밧줄 끊기")]
        void TestCut() => CutRope();

        void OnDrawGizmos()
        {
            Gizmos.color = Open ? new Color(0.6f, 0.8f, 1f, 0.9f) : new Color(0.6f, 0.6f, 0.6f, 0.9f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.6f));
            var l = GetComponent<NavMeshLink>();
            if (l != null)
            {
                Vector3 a = l.startTransform != null ? l.startTransform.position : transform.TransformPoint(l.startPoint);
                Vector3 b = l.endTransform != null ? l.endTransform.position : transform.TransformPoint(l.endPoint);
                Gizmos.DrawLine(a, b);
            }
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 1.2f, $"{(int)kind} {kind}{(Open ? "" : " (밧줄 없음)")}");
#endif
        }
    }
}
