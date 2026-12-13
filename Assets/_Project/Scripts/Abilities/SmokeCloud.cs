using UnityEngine;

namespace HistoryGame.Abilities
{
    /// <summary>
    /// 연막 구름. "VisionBlocker" 레이어의 구 모양 충돌체로 적의 시야를 막는다.
    /// (적의 시야 가림 레이어에 VisionBlocker가 들어 있어야 한다)
    /// </summary>
    public class SmokeCloud : MonoBehaviour
    {
        float lifeTime;
        float age;
        float radius;
        Material material;
        Color baseColor = new(0.85f, 0.85f, 0.85f, 0.6f);

        public static SmokeCloud Spawn(Vector3 groundPoint, float radius, float seconds)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SmokeCloud";

            int layer = LayerMask.NameToLayer("VisionBlocker");
            go.layer = layer >= 0 ? layer : 0;

            go.transform.position = groundPoint + Vector3.up * (radius * 0.5f);
            go.transform.localScale = Vector3.one * (radius * 2f);

            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var cloud = go.AddComponent<SmokeCloud>();
            cloud.lifeTime = seconds;
            cloud.radius = radius;

            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                cloud.material = new Material(shader) { color = cloud.baseColor };
                renderer.material = cloud.material;
            }
            return cloud;
        }

        void Update()
        {
            age += Time.deltaTime;

            // 마지막 1초 동안 옅어지며 줄어든다
            float fade = Mathf.Clamp01(lifeTime - age);
            if (material != null)
            {
                var c = baseColor;
                c.a *= fade;
                material.color = c;
            }
            if (fade < 1f)
                transform.localScale = Vector3.one * (radius * 2f * Mathf.Lerp(0.6f, 1f, fade));

            if (age >= lifeTime)
                Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
