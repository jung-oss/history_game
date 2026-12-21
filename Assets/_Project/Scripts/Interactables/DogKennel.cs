using System;
using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Interactables
{
    /// <summary>
    /// 개집·헛간 (적 유닛 문서 3-2 경비견 "제압 불가 — 대신 가두기"). 개를 해치지 않고 막는 방법.
    /// 개가 개집 안(zoneCenter·zoneSize)에서 먹이를 먹는 동안, 영웅이 문 앞(이 오브젝트 위치)에 멈춰 서면
    /// 문을 닫기 시작하고(시전 막대, 움직이면 취소), 다 닫으면 개가 갇힌다(AlertState.Confined, 끝까지 그대로).
    /// ④가 맵 빌더에서 개집(예: IryungYard_Kennel)의 문 자리에 붙이고 안쪽 구역을 정한다. 수치는 StealthRules.
    /// </summary>
    public class DogKennel : MonoBehaviour
    {
        /// <summary>개를 가뒀을 때 (영웅, 개)</summary>
        public static event Action<Hero, EnemyController> DogConfined;

        [SerializeField] string displayName = "개집";

        [SerializeField, Tooltip("개집 안쪽 구역 가운데 (월드 좌표, 바닥 높이)")]
        Vector3 zoneCenter;

        [SerializeField, Tooltip("개집 안쪽 구역 크기 (X, 높이, Z)")]
        Vector3 zoneSize = new(2.5f, 2f, 2.5f);

        public bool Closed { get; private set; }

        void Update()
        {
            if (Closed)
                return;

            var dog = EatingDogInside();
            if (dog == null)
                return;

            var rules = StealthRules.Current;
            foreach (var unit in Unit.All)
            {
                if (unit.IsCaptured || unit.IsMoving)
                    continue;
                var hero = unit.GetComponent<Hero>();
                if (hero == null || hero.IsChanneling)
                    continue;
                Vector3 d = unit.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude > rules.kennelDoorRadius)
                    continue;

                hero.BeginWork($"{displayName} 문 닫기", rules.kennelCloseSeconds, () => Close(hero), ChannelAnim.Lockpick);
                return;
            }
        }

        EnemyController EatingDogInside()
        {
            foreach (var e in EnemyController.All)
            {
                if (e != null && e.IsEating && InZone(e.transform.position))
                    return e;
            }
            return null;
        }

        void Close(Hero hero)
        {
            if (Closed)
                return;
            var dog = EatingDogInside();
            if (dog == null)
            {
                Hero.Announce(hero.Unit, $"{displayName}: 개가 이미 나갔다");
                return;
            }
            Closed = true;
            dog.Confine();
            Hero.Announce(hero.Unit, $"{displayName}: 문을 닫아 개를 가뒀다");
            DogConfined?.Invoke(hero, dog);
        }

        public bool InZone(Vector3 worldPoint)
        {
            Vector3 p = worldPoint - zoneCenter;
            return Mathf.Abs(p.x) <= zoneSize.x * 0.5f
                && Mathf.Abs(p.z) <= zoneSize.z * 0.5f
                && p.y >= -1f && p.y <= zoneSize.y + 1f;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.55f, 0.4f, 0.28f, 0.9f);
            Gizmos.DrawWireCube(zoneCenter + Vector3.up * zoneSize.y * 0.5f, zoneSize);
            Gizmos.DrawWireSphere(transform.position, 1.8f); // 문 앞 (실제 반지름은 StealthRules.kennelDoorRadius)
        }
    }
}
