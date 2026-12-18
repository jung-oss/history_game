using HistoryGame.Enemies;
using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 한 곳(예: 집 한 채)의 경비 수를 판마다 바꾼다.
    /// - 늘 있는 적은 이 목록에 넣지 않는다.
    /// - "있을 수도 있는 자리"의 적(optional)은 Play를 시작할 때 자리마다 확률(RandomGuardData)로 남기거나 끈다.
    ///   예: 집 A = 1층 순사(늘) + 2층 순사(50%) → 판마다 1명 또는 2명.
    /// 꺼진 적은 GameObject가 꺼져 EnemyController 목록에서도 빠진다. 씬 파일은 바뀌지 않는다.
    /// 맵 빌더가 씬을 만들 때 붙인다.
    /// </summary>
    [DefaultExecutionOrder(-200)]   // 적들의 Start보다 먼저
    public class RandomGuardSet : MonoBehaviour
    {
        [SerializeField] RandomGuardData data;
        [SerializeField, Tooltip("있을 수도 있는 자리의 적")] EnemyController[] optional;

        void Awake()
        {
            float chance = data != null ? data.optionalChance : 0.5f;
            int kept = 0;
            foreach (var enemy in optional)
            {
                if (enemy == null)
                    continue;
                bool keep = Random.value < chance;
                enemy.gameObject.SetActive(keep);
                if (keep) kept++;
            }
            Debug.Log($"[RandomGuardSet] {name}: 있을 수도 있는 자리 {optional.Length}곳 중 {kept}곳에 적이 나옴");
        }
    }
}
