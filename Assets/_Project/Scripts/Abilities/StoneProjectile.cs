using System;
using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 날아가는 돌. 포물선으로 날아가 땅에 떨어지면 소리를 내고(적이 HearNoise), 소리 고리(NoiseRing)를 띄운다.
    /// 충돌체가 없어 길찾기·클릭·시야에 영향이 없다.
    /// </summary>
    public class StoneProjectile : MonoBehaviour
    {
        /// <summary>돌을 던졌을 때 (던진 곳, 떨어질 곳, 날아가는 시간 초)</summary>
        public static event Action<Vector3, Vector3, float> Thrown;

        /// <summary>돌이 떨어져 소리가 났을 때 (떨어진 곳, 소리가 들리는 반지름 m). 소리 고리 크기 = 판정</summary>
        public static event Action<Vector3, float> Landed;

        Vector3 from;
        Vector3 to;
        float flight;
        float radius;
        float age;
        bool landed;

        public static void Launch(Vector3 from, Vector3 groundPoint, float flightSeconds, float noiseRadius)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Stone";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.25f;

            var stone = go.AddComponent<StoneProjectile>();
            stone.from = from;
            stone.to = groundPoint + Vector3.up * 0.12f;
            stone.flight = Mathf.Max(0.1f, flightSeconds);
            stone.radius = noiseRadius;
            Thrown?.Invoke(from, stone.to, stone.flight);
        }

        void Update()
        {
            age += Time.deltaTime;

            if (!landed)
            {
                float t = Mathf.Clamp01(age / flight);
                Vector3 p = Vector3.Lerp(from, to, t);
                float arc = Mathf.Max(1.5f, Vector3.Distance(from, to) * 0.25f);
                p.y += Mathf.Sin(t * Mathf.PI) * arc;
                transform.position = p;

                if (t >= 1f)
                    Land();
                return;
            }

            if (age > flight + 3f)
                Destroy(gameObject);
        }

        void Land()
        {
            landed = true;
            transform.position = to;
            Landed?.Invoke(to, radius);

            foreach (var enemy in EnemyController.All)
            {
                Vector3 d = enemy.transform.position - to;
                d.y = 0f;
                if (d.magnitude <= radius)
                    enemy.HearNoise(to);
            }

            // 소리 판정 표시 (흰 고리, 다 퍼진 크기 = 소리 반지름)
            NoiseRing.Spawn(to - Vector3.up * 0.12f, radius);
        }
    }
}
