using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Presentation
{
    /// <summary>
    /// 철교 등불 보초가 왼손에 든 손등불 (③, 보이기만 — 시야 판정은 ②, 빛줄기 효과는 ④).
    /// 손 뼈를 따라가되 등불은 늘 똑바로 매달린다. 3D 모델이 없으면 캡슐 왼쪽 앞에 띄운다.
    /// 보초가 쓰러지면 등불은 몸 옆 바닥에 놓인다. UnitFxDirector가 붙인다.
    /// </summary>
    public class HandLanternFx : MonoBehaviour
    {
        EnemyController owner;
        Transform hand;
        UnitFxData data;
        Light glow;
        Vector3 dropPosition;
        bool dropped;

        public static HandLanternFx Attach(EnemyController enemy, UnitFxData data)
        {
            var go = Instantiate(data.lanternPrefab);
            go.name = "Prop_HandLantern";
            var fx = go.AddComponent<HandLanternFx>();
            fx.Init(enemy, data);
            return fx;
        }

        void Init(EnemyController enemy, UnitFxData d)
        {
            owner = enemy;
            data = d;
            var animator = enemy.GetComponentInChildren<Animator>();
            if (animator != null && animator.isHuman)
                hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            if (d.lanternLight)
            {
                glow = new GameObject("Glow").AddComponent<Light>();
                glow.transform.SetParent(transform, false);
                glow.transform.localPosition = Vector3.down * 0.17f;
                glow.type = LightType.Point;
                glow.color = d.lanternLightColor;
                glow.intensity = d.lanternLightIntensity;
                glow.range = d.lanternLightRange;
                glow.shadows = LightShadows.None;
            }
            foreach (var c in GetComponentsInChildren<Collider>())
                Destroy(c);
        }

        void LateUpdate()
        {
            if (owner == null || !owner.gameObject.activeInHierarchy)
            {
                Destroy(gameObject);
                return;
            }
            var body = owner.transform;
            if (owner.IsDown)
            {
                if (!dropped)
                {
                    dropped = true;
                    // 쓰러진 몸 옆 바닥 (적 오브젝트 기준점 = 발밑으로 본다)
                    dropPosition = body.position - body.right * 0.45f + Vector3.up * 0.26f;
                    dropPosition.y = Mathf.Max(dropPosition.y, body.position.y + 0.26f);
                }
                transform.SetPositionAndRotation(dropPosition, Quaternion.Euler(0f, body.eulerAngles.y, 0f));
                return;
            }
            dropped = false;
            Vector3 top = hand != null
                ? hand.position + Vector3.down * data.lanternHandDrop
                : body.TransformPoint(data.lanternCapsuleOffset);
            // 몸이 보는 쪽으로만 돌고, 늘 똑바로 매달린다
            transform.SetPositionAndRotation(top, Quaternion.Euler(0f, body.eulerAngles.y, 0f));
        }
    }
}
