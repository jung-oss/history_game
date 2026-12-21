using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 맵에 놓인 주울 물건 (개 먹이, 진짜 통행증, 격자판). 영웅이 가까이 가면 저절로 줍는다.
    /// ④가 맵 빌더에서 물건 자리(예: Item_DogFood_HouseA, Item_RealPass_HouseB)에 붙이고 종류를 고른다.
    ///  - 개 먹이: Unit.DogFood += count (던지기·개가 먹기는 ②의 다음 작업)
    ///  - 진짜 통행증: Unit.Passes에 jurisdiction 관할 한 장. 적에게서 빼앗은 것이 아니라 주인이 없어 무효가 되지 않는다
    ///  - 격자판: Unit.HasCipherGrid (한 사람이 하나만)
    /// 주우면 이 오브젝트는 꺼진다.
    /// </summary>
    public class ItemPickup : MonoBehaviour
    {
        /// <summary>누군가 물건을 주웠을 때 (유닛, 종류)</summary>
        public static event Action<Unit, ItemKind> PickedUp;

        [SerializeField] ItemKind kind = ItemKind.DogFood;

        [SerializeField, Tooltip("진짜 통행증일 때: 관할")]
        Jurisdiction jurisdiction = Jurisdiction.JapanesePolice;

        [SerializeField, Tooltip("개 먹이일 때: 개수")]
        int count = 1;

        [SerializeField, Tooltip("이 거리(m) 안에 들어오면 줍는다")]
        float pickupRadius = 1.6f;

        public ItemKind Kind => kind;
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

                if (!Give(unit))
                    continue; // 이 사람은 더 들 수 없다 (격자판은 하나만)

                Taken = true;
                gameObject.SetActive(false);
                PickedUp?.Invoke(unit, kind);
                return;
            }
        }

        bool Give(Unit unit)
        {
            switch (kind)
            {
                case ItemKind.DogFood:
                    unit.DogFood += Mathf.Max(1, count);
                    Hero.Announce(unit, $"개 먹이를 주웠다 ({unit.DogFood}개)");
                    return true;

                case ItemKind.RealPass:
                    unit.AddPass(jurisdiction, null);
                    Hero.Announce(unit, $"진짜 통행증({JurisdictionInfo.Name(jurisdiction)}용)을 찾았다");
                    return true;

                case ItemKind.CipherGrid:
                    if (unit.HasCipherGrid)
                        return false;
                    unit.HasCipherGrid = true;
                    Hero.Announce(unit, "격자판을 찾았다 — 암호문 위에 겹치면 글자가 보인다. 문서와 따로 들자");
                    return true;
            }
            return false;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = kind switch
            {
                ItemKind.RealPass => JurisdictionInfo.Color(jurisdiction),
                ItemKind.CipherGrid => new Color(0.8f, 0.8f, 0.8f),
                _ => new Color(0.6f, 0.45f, 0.3f),
            };
            Gizmos.DrawWireSphere(transform.position, pickupRadius);
        }
    }
}
