using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 연락원 (신의주에서 문서를 받아 국내 조직으로 넘기는 사람). 실존 인물이 아닌 가상 인물.
    /// 문서를 가진 영웅이 가까이 오면 저절로 넘겨받는다.
    /// </summary>
    public class Contact : MonoBehaviour
    {
        /// <summary>문서를 넘겨받았을 때</summary>
        public static event Action<Unit> DocumentsDelivered;

        [SerializeField, Tooltip("이 거리(m) 안에서 문서를 넘긴다")]
        float handoverRadius = 2f;

        public bool Received { get; private set; }

        void Update()
        {
            if (Received)
                return;

            foreach (var unit in Unit.All)
            {
                if (!unit.CarriesDocuments || unit.IsCaptured)
                    continue;

                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > handoverRadius)
                    continue;

                Received = true;
                unit.CarriesDocuments = false;
                DocumentsDelivered?.Invoke(unit);
                return;
            }
        }
    }
}
