using HistoryGame.CameraRig;
using HistoryGame.UI;
using UnityEngine;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 땅 위에 떠 있는 이름표 (회색 상자 단계에서 장소 이름을 보여 주기 위해).
    /// 예: "이륭양행 (안전)", "압록강 철교", "신의주"
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        [SerializeField] string text = "장소";
        [SerializeField] Color color = new(1f, 1f, 1f, 0.85f);
        [SerializeField] int fontSize = 16;
        [SerializeField] float height = 2.5f;

        GUIStyle style;

        void OnGUI()
        {
            GameFont.Apply();
            if (!SplitScreen.WorldToScreen(transform.position + Vector3.up * height, out var sp))
                return;

            style ??= GameFont.Fix(new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = fontSize
            });

            var old = GUI.color;
            GUI.color = color;
            GUI.Label(new Rect(sp.x - 150f, Screen.height - sp.y - 12f, 300f, 24f), text, style);
            GUI.color = old;
        }
    }
}
