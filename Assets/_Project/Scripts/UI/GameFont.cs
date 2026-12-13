using UnityEngine;

namespace HistoryGame.UI
{
    /// <summary>
    /// 게임 전체의 한글 글꼴 (나눔고딕, SIL Open Font License 1.1).
    /// 글꼴 파일: Assets/_Project/Resources/Fonts/ (라이선스: NanumGothic_OFL.txt)
    ///
    /// 회색 상자 단계의 IMGUI 화면은 OnGUI 첫 줄에서 Apply()를 불러 기본 글꼴을 나눔고딕으로 바꾼다.
    /// 나중에 uGUI로 바꿀 때도 Regular / Bold를 여기서 가져다 쓴다.
    /// </summary>
    public static class GameFont
    {
        const string RegularPath = "Fonts/NanumGothic-Regular";
        const string BoldPath = "Fonts/NanumGothic-Bold";
        const string ExtraBoldPath = "Fonts/NanumGothic-ExtraBold";

        static Font regular, bold, extraBold;
        static bool loaded;

        public static Font Regular { get { Load(); return regular; } }
        public static Font Bold { get { Load(); return bold != null ? bold : regular; } }
        public static Font ExtraBold { get { Load(); return extraBold != null ? extraBold : Bold; } }

        static void Load()
        {
            if (loaded)
                return;
            loaded = true;
            regular = Resources.Load<Font>(RegularPath);
            bold = Resources.Load<Font>(BoldPath);
            extraBold = Resources.Load<Font>(ExtraBoldPath);
            if (regular == null)
                Debug.LogWarning($"한글 글꼴을 찾지 못했습니다: Resources/{RegularPath}.ttf");
        }

        /// <summary>IMGUI 기본 글꼴을 나눔고딕으로. 각 OnGUI의 맨 처음(스타일을 만들기 전)에 부른다</summary>
        public static void Apply()
        {
            var f = Regular;
            if (f != null && GUI.skin.font != f)
                GUI.skin.font = f;
        }

        /// <summary>굵은 글씨 스타일이면 굵은 글꼴 파일을 쓰게 바꾼다 (가짜 굵게 대신)</summary>
        public static GUIStyle Fix(GUIStyle style)
        {
            if (style == null)
                return null;
            if (style.fontStyle == FontStyle.Bold && Bold != null)
            {
                style.font = Bold;
                style.fontStyle = FontStyle.Normal;
            }
            return style;
        }
    }
}
