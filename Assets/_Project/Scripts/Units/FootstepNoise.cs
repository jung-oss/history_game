using System;
using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 발소리 판정. 영웅이 일정 거리(한 걸음)를 움직일 때마다 발소리를 내고, 반경 안의 적이 듣는다.
    /// Hero가 스스로 붙이므로 씬에 손으로 붙이지 않는다. 수치는 StealthRules·HeroData·EnemyData.
    ///  - 반경 = (걷기 6m / 포복 1.5m) × 인물 발소리 값 × (업고 있으면 1.3) × (얼음이면 1.5)
    ///  - 적은 반경 × 그 적의 청각 배율 안이면 듣는다. 벽은 소리를 막지 않는다. 다른 층(높이 차 2.5m 넘음)은 못 듣는다
    ///  - 들은 적은 소리 난 쪽을 돌아본다(의심). 소리만으로는 경보가 되지 않는다
    ///  - 안전 구역 안, 붙잡힘, 변장 중(밀정·개가 아니면 지나가는 사람 발소리로 여김)은 판정에서 빠진다
    /// 발소리 "소리"(귀에 들리는 것)는 ③이 애니메이션 이벤트 OnFootstep로 낸다. 이것은 판정만.
    /// </summary>
    [RequireComponent(typeof(Unit))]
    public class FootstepNoise : MonoBehaviour
    {
        /// <summary>판정이 있는 발소리가 났을 때 (유닛, 발밑 위치, 반경 m)</summary>
        public static event Action<Unit, Vector3, float> Stepped;

        Unit unit;
        Hero hero;
        Vector3 lastPosition;
        float travelled;
        float ringTimer;

        void Awake()
        {
            unit = GetComponent<Unit>();
            hero = GetComponent<Hero>();
        }

        void OnEnable()
        {
            lastPosition = transform.position;
            travelled = 0f;
        }

        void Update()
        {
            ringTimer -= Time.deltaTime;

            Vector3 now = transform.position;
            Vector3 delta = now - lastPosition;
            lastPosition = now;
            delta.y = 0f;

            if (unit.IsCaptured)
            {
                travelled = 0f;
                return;
            }

            travelled += delta.magnitude;
            var rules = StealthRules.Current;
            float stride = unit.IsCrouched ? rules.crouchStride : rules.walkStride;
            if (travelled < Mathf.Max(0.1f, stride))
                return;
            travelled = 0f;

            if (unit.InSafeZone)
                return;

            float radius = CurrentRadius(rules);
            if (radius <= 0f)
                return;

            Vector3 foot = unit.FootPosition;
            Stepped?.Invoke(unit, foot, radius);
            Alert(foot, radius, rules);

            if (rules.showRings && ringTimer <= 0f)
            {
                ringTimer = rules.ringIntervalSeconds;
                NoiseRing.Spawn(foot, radius, 0.6f);
            }
        }

        /// <summary>지금 한 걸음의 발소리 반경(m)</summary>
        public float CurrentRadius(StealthRules rules)
        {
            float r = unit.IsCrouched ? rules.crouchRadius : rules.walkRadius;
            if (hero != null && hero.Data != null)
                r *= hero.Data.footstepLoudness;
            if (unit.IsCarrying)
                r *= rules.carryingMultiplier;
            if (IceZone.Contains(transform.position))
                r *= rules.iceMultiplier;
            return r;
        }

        void Alert(Vector3 foot, float radius, StealthRules rules)
        {
            foreach (var e in EnemyController.All)
            {
                if (e == null || !e.IsConscious || e.Data == null)
                    continue;
                float enemyFootY = e.EyePosition.y - e.Data.eyeHeight;
                if (Mathf.Abs(enemyFootY - foot.y) > rules.maxHeightDifference)
                    continue; // 다른 층
                float heard = radius * Mathf.Max(0f, e.Data.hearingMultiplier);
                Vector3 d = e.transform.position - foot;
                d.y = 0f;
                if (d.magnitude <= heard)
                    e.HearFootstep(unit, foot, rules.awarenessPerStep, rules.awarenessCap);
            }
        }
    }
}
