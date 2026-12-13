using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 뱃사공(협력자)의 능력: 언 압록강의 안전한 얼음 길을 안다.
    /// 뱃사공 가까이(radius)에 있는 유닛은 얼음 위에서도 보통 속도로 걷는다.
    /// 뱃사공 유닛 오브젝트에 붙인다.
    ///
    /// 따라가기: 아무도 뱃사공을 고르고 있지 않을 때, 얼음 위에 올라선 영웅이 가까이(followRadius) 있으면
    /// 그 영웅을 따라간다. 그래서 2P가 침투 요원만 조작해도 뱃사공이 함께 건넌다.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class IceGuide : MonoBehaviour
    {
        static readonly List<IceGuide> all = new();

        [SerializeField, Tooltip("안내가 닿는 거리(m)")]
        float radius = 4f;

        [SerializeField, Tooltip("얼음 위 영웅이 이 거리(m) 안에 있으면 따라간다. 0이면 따라가지 않음")]
        float followRadius = 9f;

        [SerializeField, Tooltip("따라갈 때 영웅과 유지하는 거리(m)")]
        float followGap = 1.8f;

        Unit unit;
        float repathTimer;

        void Awake() => unit = GetComponent<Unit>();

        void Update()
        {
            if (followRadius <= 0f || unit.IsCaptured || unit.IsSelected)
                return;

            repathTimer -= Time.deltaTime;
            if (repathTimer > 0f)
                return;
            repathTimer = 0.3f;

            Unit leader = null;
            float best = followRadius;
            foreach (var u in Unit.All)
            {
                if (u == unit || u.IsCaptured || u.GetComponent<Hero>() == null)
                    continue;
                if (!IceZone.Contains(u.transform.position))
                    continue;
                float d = FlatDistance(u.transform.position, transform.position);
                if (d <= best)
                {
                    best = d;
                    leader = u;
                }
            }

            if (leader == null)
                return;

            if (best > followGap)
            {
                Vector3 toMe = transform.position - leader.transform.position;
                toMe.y = 0f;
                Vector3 spot = leader.transform.position + toMe.normalized * followGap;
                unit.MoveTo(spot);
            }
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>이 위치가 붙잡히지 않은 뱃사공의 안내 거리 안인가</summary>
        public static bool IsGuided(Vector3 worldPoint)
        {
            foreach (var guide in all)
            {
                if (guide.unit != null && guide.unit.IsCaptured)
                    continue;
                Vector3 d = guide.transform.position - worldPoint;
                d.y = 0f;
                if (d.magnitude <= guide.radius)
                    return true;
            }
            return false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.7f, 0.9f, 1f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
