using System;
using HistoryGame.Units;
using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 던진 개 먹이 (적 유닛 문서 3-2·4절). 땅에 떨어지면 끄는 반지름 안의 개 한 마리가 와서 먹는다.
    /// 개는 먹는 동안 보지도 듣지도 못한다. 개집 안에 던져 먹이면 문을 닫아 가둘 수 있다(DogKennel).
    /// 아무 개도 오지 않으면 잠시 뒤 사라진다. 수치는 StealthRules (baitLureRadius, baitEatSeconds …).
    /// 충돌체가 없어 길찾기·클릭·시야에 영향이 없다.
    /// </summary>
    public class DogFoodBait : MonoBehaviour
    {
        /// <summary>먹이가 땅에 떨어졌을 때 (먹이, 끄는 반지름 m)</summary>
        public static event Action<DogFoodBait, float> Landed;

        /// <summary>개가 먹기 시작했을 때 (먹이, 개, 먹는 시간 초) → ③ 먹는 동작</summary>
        public static event Action<DogFoodBait, EnemyController, float> EatingStarted;

        /// <summary>먹이가 없어졌을 때 (다 먹음·시간 지남·개가 갇힘)</summary>
        public static event Action<DogFoodBait> Finished;

        Vector3 from;
        Vector3 to;
        float flight;
        float age;
        bool landed;
        float lifeLeft;

        /// <summary>끌려오고 있거나 먹고 있는 개 (없으면 null)</summary>
        public EnemyController Dog { get; private set; }

        /// <summary>개가 먹고 있는가</summary>
        public bool BeingEaten { get; private set; }

        public static DogFoodBait Launch(Vector3 from, Vector3 groundPoint)
        {
            var rules = StealthRules.Current;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "DogFoodBait";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = new Vector3(0.3f, 0.15f, 0.3f);
            var r = go.GetComponent<Renderer>();
            r.material.color = new Color(0.55f, 0.4f, 0.28f); // 흙색 (색 예약표: 정보 색은 쓰지 않음)

            var bait = go.AddComponent<DogFoodBait>();
            bait.from = from;
            bait.to = groundPoint + Vector3.up * 0.08f;
            bait.flight = Mathf.Max(0.1f, rules.baitFlightSeconds);
            bait.lifeLeft = rules.baitLifetimeSeconds;
            return bait;
        }

        void Update()
        {
            age += Time.deltaTime;

            if (!landed)
            {
                float t = Mathf.Clamp01(age / flight);
                Vector3 p = Vector3.Lerp(from, to, t);
                p.y += Mathf.Sin(t * Mathf.PI) * Mathf.Max(1.2f, Vector3.Distance(from, to) * 0.2f);
                transform.position = p;
                if (t >= 1f)
                    Land();
                return;
            }

            if (Dog == null)
            {
                lifeLeft -= Time.deltaTime;
                if (lifeLeft <= 0f)
                {
                    Finish();
                    return;
                }
                TryLure();
            }
        }

        void Land()
        {
            landed = true;
            transform.position = to;
            float radius = StealthRules.Current.baitLureRadius;
            Landed?.Invoke(this, radius);
            NoiseRing.Spawn(to - Vector3.up * 0.08f, radius); // 끄는 범위 = 판정 (흰 고리 한 번)
            TryLure();
        }

        /// <summary>끄는 반지름 안에서 가장 가까운, 먹이를 따라올 수 있는 개를 부른다</summary>
        void TryLure()
        {
            float radius = StealthRules.Current.baitLureRadius;
            EnemyController best = null;
            float bestDist = float.MaxValue;
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.IsAnimal || !e.IsConscious || e.Bait != null)
                    continue;
                Vector3 d = e.transform.position - transform.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist <= radius && dist < bestDist)
                {
                    bestDist = dist;
                    best = e;
                }
            }
            if (best != null && best.LureTo(this))
                Dog = best;
        }

        /// <summary>개가 먹이를 두고 떠났다 (요원을 봤음 등). 다른 개가 올 수 있다</summary>
        public void Release(EnemyController dog)
        {
            if (Dog != dog)
                return;
            Dog = null;
            BeingEaten = false;
        }

        /// <summary>개가 먹기 시작한다 (EnemyController가 부른다)</summary>
        public void StartEating(EnemyController dog)
        {
            Dog = dog;
            BeingEaten = true;
            EatingStarted?.Invoke(this, dog, StealthRules.Current.baitEatSeconds);
        }

        /// <summary>먹이가 없어진다</summary>
        public void Finish()
        {
            if (this == null)
                return;
            Finished?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
