using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 무작위 경비 수치 (맵 공용). "있을 수도 있는 자리"의 적이 이번 판에 나올 확률.
    /// 에셋: Assets/_Project/Data/Map/RandomGuard_Default.asset (안동 맵 빌더가 처음 한 번 만든다)
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Random Guard Data", fileName = "RandomGuard_Default")]
    public class RandomGuardData : ScriptableObject
    {
        [Range(0f, 1f), Tooltip("있을 수도 있는 자리마다 이번 판에 적이 나올 확률")]
        public float optionalChance = 0.5f;
    }
}
