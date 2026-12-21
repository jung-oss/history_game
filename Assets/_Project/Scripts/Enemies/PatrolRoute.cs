using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 순찰 경로. 이 오브젝트의 자식 오브젝트들이 순서대로 순찰 지점이 된다.
    /// </summary>
    public class PatrolRoute : MonoBehaviour
    {
        [SerializeField, Tooltip("각 지점에서 멈춰 서 있는 시간(초)")]
        float waitSeconds = 1.5f;

        [SerializeField, Tooltip("켜면 끝에서 처음으로 돌아가고, 끄면 왔던 길로 되돌아간다")]
        bool loop = true;

        public float WaitSeconds => waitSeconds;
        public bool Loop => loop;
        public int Count => transform.childCount;

        public Vector3 GetPoint(int index) => transform.GetChild(index).position;

        /// <summary>다음 지점 번호. direction은 왕복 순찰에서 진행 방향(+1/-1).</summary>
        public int Next(int current, ref int direction)
        {
            if (Count <= 1)
                return 0;

            if (loop)
                return (current + 1) % Count;

            int next = current + direction;
            if (next < 0 || next >= Count)
            {
                direction = -direction;
                next = current + direction;
            }
            return next;
        }

        void OnDrawGizmos()
        {
            if (Count == 0)
                return;

            Gizmos.color = new Color(1f, 0.8f, 0.2f);
            for (int i = 0; i < Count; i++)
            {
                Vector3 p = GetPoint(i);
                Gizmos.DrawWireSphere(p, 0.3f);
                if (i + 1 < Count)
                    Gizmos.DrawLine(p, GetPoint(i + 1));
                else if (loop && Count > 2)
                    Gizmos.DrawLine(p, GetPoint(0));
            }
        }
    }
}
