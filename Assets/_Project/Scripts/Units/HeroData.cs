using UnityEngine;

namespace HistoryGame.Units
{
    /// <summary>
    /// 영웅 한 명의 정보와 수치.
    /// 만들기: Project 창 오른쪽 클릭 → Create → HistoryGame → Hero Data
    /// </summary>
    [CreateAssetMenu(menuName = "HistoryGame/Hero Data", fileName = "Hero_")]
    public class HeroData : ScriptableObject
    {
        public string displayName = "요원";

        [Tooltip("역할 (예: 변장 요원)")]
        public string role = "요원";

        [TextArea(3, 6), Tooltip("가상 인물의 사연. 브리핑·역사 노트에 쓴다")]
        public string background;

        [Header("기력")]
        public float maxEnergy = 100f;

        [Tooltip("1초마다 차는 기력")]
        public float energyRegenPerSecond = 4f;

        [Header("이동")]
        public float moveSpeed = 3.5f;

        [Tooltip("포복 이동 속도(m/s). 포복 동작(HG@Crouch_Walk)이 약 0.6m/s에 맞춰져 있어 이보다 빠르면 미끄러져 보인다")]
        public float crouchSpeed = 0.6f;
    }
}
