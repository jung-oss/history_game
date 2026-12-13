using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 날아가는 돌. 포물선으로 날아가 땅에 떨어지면 소리를 내고(적이 HearNoise), 퍼지는 원을 보여 준다.
    /// 충돌체가 없어 길찾기·클릭·시야에 영향이 없다.
    /// </summary>
    public class StoneProjectile : MonoBehaviour
    {
        Vector3 from;
        Vector3 to;
        float flight;
        float radius;
        float age;
        bool landed;
        Transform ring;
        Material ringMaterial;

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

            // 소리가 퍼지는 원 (0.8초)
            float k = Mathf.Clamp01((age - flight) / 0.8f);
            if (ring != null)
            {
                ring.localScale = new Vector3(radius * 2f * k, 0.01f, radius * 2f * k);
                if (ringMaterial != null)
                    ringMaterial.color = new Color(1f, 0.95f, 0.6f, 0.5f * (1f - k));
            }

            if (age > flight + 3f)
                Destroy(gameObject);
        }

        void Land()
        {
            landed = true;
            transform.position = to;

            foreach (var enemy in EnemyController.All)
            {
                Vector3 d = enemy.transform.position - to;
                d.y = 0f;
                if (d.magnitude <= radius)
                    enemy.HearNoise(to);
            }

            var ringGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ringGo.name = "NoiseRing";
            Destroy(ringGo.GetComponent<Collider>());
            ring = ringGo.transform;
            ring.position = new Vector3(to.x, to.y - 0.08f, to.z);
            ring.localScale = Vector3.zero;

            var shader = Shader.Find("Sprites/Default");
            var renderer = ringGo.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (shader != null)
            {
                ringMaterial = new Material(shader);
                renderer.material = ringMaterial;
            }
        }

        void OnDestroy()
        {
            if (ring != null)
                Destroy(ring.gameObject);
            if (ringMaterial != null)
                Destroy(ringMaterial);
        }
    }
}
