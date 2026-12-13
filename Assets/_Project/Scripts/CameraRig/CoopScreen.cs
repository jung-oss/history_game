using UnityEngine;

namespace HistoryGame.CameraRig
{
    /// <summary>협동 화면 방식</summary>
    public enum CoopScreenMode
    {
        /// <summary>한 화면 고정. 두 사람은 일정 거리 이상 떨어질 수 없다</summary>
        SharedScreen,

        /// <summary>동적 화면 분할. 거리 제한 없이, 멀어지면 화면이 나뉜다</summary>
        DynamicSplit
    }

    /// <summary>
    /// 협동 화면 방식 선택. 고른 방식은 이 컴퓨터에 저장되어 다음 실행 때도 유지된다.
    /// - 브리핑 화면의 버튼, 또는 언제든 F2 / 참여한 게임패드의 Select(View) 버튼으로 바꾼다.
    /// - 한 화면 방식의 최대 거리는 카메라(TopDownCameraRig)의 Shared Max Distance 값이다.
    /// </summary>
    public static class CoopScreen
    {
        const string PrefKey = "HistoryGame.CoopScreenMode";

        static bool loaded;
        static CoopScreenMode mode = CoopScreenMode.DynamicSplit;

        /// <summary>한 화면 방식에서 두 플레이어 대표 유닛 사이의 최대 거리(m). 카메라가 정한다</summary>
        public static float MaxPartnerDistance { get; internal set; } = 22f;

        public static CoopScreenMode Mode
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    int saved = PlayerPrefs.GetInt(PrefKey, (int)CoopScreenMode.DynamicSplit);
                    mode = saved == (int)CoopScreenMode.SharedScreen ? CoopScreenMode.SharedScreen : CoopScreenMode.DynamicSplit;
                }
                return mode;
            }
            set
            {
                loaded = true;
                mode = value;
                PlayerPrefs.SetInt(PrefKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>지금 거리 제한이 적용되는가</summary>
        public static bool LeashActive => Mode == CoopScreenMode.SharedScreen && MaxPartnerDistance > 0f;

        public static CoopScreenMode Toggle()
        {
            Mode = Mode == CoopScreenMode.SharedScreen ? CoopScreenMode.DynamicSplit : CoopScreenMode.SharedScreen;
            return Mode;
        }

        public static string ModeName(CoopScreenMode m) => m == CoopScreenMode.SharedScreen
            ? $"한 화면 (최대 {MaxPartnerDistance:0}m)"
            : "화면 분할 (거리 제한 없음)";

        public static string CurrentName => ModeName(Mode);
    }
}
