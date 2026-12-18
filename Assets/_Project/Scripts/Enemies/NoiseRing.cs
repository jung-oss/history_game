using UnityEngine;

namespace HistoryGame.Enemies
{
    /// <summary>
    /// 소리 판정 표시: 소리가 난 곳에서 퍼지는 고리. 고리가 다 퍼진 크기 = 소리가 들리는 반지름(판정과 같음).
    /// 색은 연결 규칙 3-1 색 예약표에 따라 흰색(노랑·주황·빨강은 적 경계 단계 색이라 쓰지 않는다).
    /// 충돌체가 없어 길찾기·클릭·시야에 영향이 없다. 돌 떨어짐·개 짖음이 쓴다.
    /// </summary>
    public class NoiseRing : MonoBehaviour
    {
        static readonly Color RingColor = new(0.95f, 0.95f, 0.95f, 0.5f);

        float radius;
        float seconds;
        float age;
        Material material;

        /// <summary>groundPoint에서 radius까지 seconds 동안 퍼지는 고리를 띄운다</summary>
        public static NoiseRing Spawn(Vector3 groundPoint, float radius, float seconds = 0.8f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "NoiseRing";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = groundPoint + Vector3.up * 0.04f;
            go.transform.localScale = Vector3.zero;

            var renderer = go.GetComponent<Renderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var ring = go.AddComponent<NoiseRing>();
            ring.radius = radius;
            ring.seconds = Mathf.Max(0.05f, seconds);

            var shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                ring.material = new Material(shader) { color = RingColor };
                renderer.material = ring.material;
            }
            return ring;
        }

        void Update()
        {
            age += Time.deltaTime;
            float k = Mathf.Clamp01(age / seconds);
            transform.localScale = new Vector3(radius * 2f * k, 0.01f, radius * 2f * k);
            if (material != null)
            {
                var c = RingColor;
                c.a *= 1f - k;
                material.color = c;
            }
            if (k >= 1f)
                Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
