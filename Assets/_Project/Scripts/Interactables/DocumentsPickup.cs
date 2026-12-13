using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 기밀문서. 영웅이 가까이 가면 저절로 챙긴다. 챙긴 영웅 머리 위에 "문서"가 표시된다.
    /// </summary>
    public class DocumentsPickup : MonoBehaviour
    {
        /// <summary>누군가 문서를 챙겼을 때</summary>
        public static event Action<Unit> PickedUp;

        [SerializeField, Tooltip("이 거리(m) 안에 들어오면 챙긴다")]
        float pickupRadius = 1.6f;

        public bool Taken { get; private set; }

        void Update()
        {
            if (Taken)
                return;

            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured || unit.GetComponent<Hero>() == null)
                    continue;

                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > pickupRadius)
                    continue;

                Taken = true;
                unit.CarriesDocuments = true;
                gameObject.SetActive(false);
                PickedUp?.Invoke(unit);
                return;
            }
        }
    }
}
