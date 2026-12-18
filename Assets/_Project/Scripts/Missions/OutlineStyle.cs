using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 인물 테두리 하나의 모양: 색, 안쪽 채움, 굵기, 깜빡임.
    /// 값은 OutlineColors 데이터에 있다. 셰이더 HistoryGame/UnitSilhouette가 쓴다.
    /// </summary>
    [System.Serializable]
    public struct OutlineStyle
    {
        [Tooltip("색. 알파 0이면 그리지 않는다")]
        public Color color;

        [Range(0f, 1f), Tooltip("안쪽 채움 불투명도 (0 = 테두리만)")]
        public float fill;

        [Range(0.5f, 8f), Tooltip("테두리 굵기 — 작을수록 굵다")]
        public float rim;

        [Range(0f, 3f), Tooltip("깜빡임 (초당 횟수, 0 = 안 깜빡임). 규칙상 초당 3번 이하")]
        public float blinkHz;

        public OutlineStyle(Color color, float fill, float rim, float blinkHz = 0f)
        {
            this.color = color;
            this.fill = fill;
            this.rim = rim;
            this.blinkHz = blinkHz;
        }
    }
}
