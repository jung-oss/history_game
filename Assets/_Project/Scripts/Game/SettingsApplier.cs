using HistoryGame.Missions;
using HistoryGame.Presentation;
using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 설정 값을 다른 갈래가 열어 둔 자리에 넣는 곳 (⑤). 다른 갈래 코드를 부르는 일은 이 파일 한 곳에만 둔다.
    /// 각 갈래가 GameSettings.Changed를 직접 받는 쪽으로 바꾸면 여기서 그 줄을 지운다.
    ///  · 전체 소리 크기 → AudioListener.volume (갈래별 크기는 오디오 믹서를 만든 뒤 연결)
    ///  · 색약 모드 → ④ OutlineColors.SetColorblindMode
    ///  · 효과 품질 → ③ UnitFxDirector.LowQuality
    /// </summary>
    public static class SettingsApplier
    {
        public static void Apply(SettingsData s)
        {
            if (s == null)
                return;

            AudioListener.volume = s.masterVolume;
            OutlineColors.SetColorblindMode(s.colorblindMode);
            UnitFxDirector.LowQuality = s.effectQuality == EffectQuality.Low;
        }
    }
}
