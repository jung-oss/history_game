using HistoryGame.Abilities;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 돌무더기 (맵 물체). 돌 던지기를 가진 영웅이 가까이 오면 돌멩이를 다시 채운다.
    /// </summary>
    public class RockPile : MonoBehaviour
    {
        [SerializeField, Tooltip("이 거리(m) 안에 들어오면 채운다")]
        float radius = 1.8f;

        void Update()
        {
            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured)
                    continue;
                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > radius)
                    continue;

                foreach (var stone in unit.GetComponents<StoneAbility>())
                {
                    if (stone.HasCharges && stone.Charges < stone.MaxCharges)
                    {
                        stone.Refill();
                        Hero.Announce(unit, $"돌멩이를 주웠다 ({stone.Charges}개)");
                    }
                }
            }
        }
    }
}
