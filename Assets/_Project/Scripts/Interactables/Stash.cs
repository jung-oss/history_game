using System.Collections.Generic;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 은닉처. 전달물(기밀문서)을 내려 두면, 다른 요원이 와서 집어 갈 수 있다.
    /// 검문 직전에 문서를 숨겨 두고 몸을 가볍게 하는 식으로 쓴다.
    /// 영웅이 가까이 서서 "전달물" 버튼(키보드 G / 게임패드 ←)을 누르면 넣고 뺀다.
    /// </summary>
    public class Stash : MonoBehaviour
    {
        static readonly List<Stash> all = new();
        public static IReadOnlyList<Stash> All => all;

        [SerializeField] string displayName = "은닉처";

        [SerializeField, Tooltip("이 거리(m) 안에서 넣고 뺄 수 있다")]
        float useRadius = 2f;

        public string DisplayName => displayName;
        public bool HoldsDocuments { get; private set; }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public bool InReach(Vector3 position)
        {
            Vector3 d = position - transform.position;
            d.y = 0f;
            return d.magnitude <= useRadius;
        }

        public void Put() => HoldsDocuments = true;
        public void Take() => HoldsDocuments = false;

        /// <summary>position에서 손이 닿는 은닉처 (없으면 null)</summary>
        public static Stash NearestInReach(Vector3 position)
        {
            Stash best = null;
            float bestDist = float.MaxValue;
            foreach (var s in all)
            {
                if (!s.InReach(position))
                    continue;
                float d = (s.transform.position - position).sqrMagnitude;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = s;
                }
            }
            return best;
        }
    }
}
