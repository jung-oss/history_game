using HistoryGame.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HistoryGame.Game
{
    /// <summary>
    /// 확인용 설정 단축키 (⑤, 에디터·개발 빌드에서만). 설정 화면이 생기기 전까지 쓴다.
    ///  · F7 = 효과 품질 높음 → 보통 → 낮음 → 높음 … 돌아가며
    ///  · F8 = 색약 모드 켬 ↔ 끔
    /// 누를 때마다 화면 위쪽에 지금 값을 2초 띄운다. 바꾼 값은 실제 설정 파일에 저장된다.
    /// </summary>
    public sealed class DebugSettingKeys : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        const float ShowSeconds = 2f;

        string message;
        float hideAt;
        GUIStyle style;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return;

            if (kb.f7Key.wasPressedThisFrame)
            {
                GameSettings.Edit(s => s.effectQuality = NextQuality(s.effectQuality));
                Show($"효과 품질: {QualityName(GameSettings.Current.effectQuality)}");
            }

            if (kb.f8Key.wasPressedThisFrame)
            {
                GameSettings.Edit(s => s.colorblindMode = !s.colorblindMode);
                Show($"색약 모드: {(GameSettings.Current.colorblindMode ? "켬" : "끔")}");
            }
        }

        // 높음 → 보통 → 낮음 → 높음
        static EffectQuality NextQuality(EffectQuality q) => q switch
        {
            EffectQuality.High => EffectQuality.Normal,
            EffectQuality.Normal => EffectQuality.Low,
            _ => EffectQuality.High
        };

        static string QualityName(EffectQuality q) => q switch
        {
            EffectQuality.High => "높음",
            EffectQuality.Normal => "보통",
            _ => "낮음"
        };

        void Show(string text)
        {
            message = text;
            hideAt = Time.unscaledTime + ShowSeconds;
            Debug.Log($"[GameSettings] {text}");
        }

        void OnGUI()
        {
            if (message == null || Time.unscaledTime > hideAt)
                return;

            GameFont.Apply();
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 22,
                    fontStyle = FontStyle.Bold
                };
                GameFont.Fix(style);
            }

            GUI.depth = -900;
            var box = new Rect((Screen.width - 360f) * 0.5f, 70f, 360f, 44f);
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(box, message, style);
            GUI.color = old;
        }
#endif
    }
}
