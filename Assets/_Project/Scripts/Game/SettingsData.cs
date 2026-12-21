using System;
using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 설정 값 묶음 (⑤). 이 컴퓨터의 settings.json 한 파일에 저장된다.
    /// 다른 갈래는 GameSettings.Current로 읽고, GameSettings.Changed 신호로 바뀐 것을 안다. 직접 고치지 않는다.
    /// 새 칸을 더해도 옛 파일은 그대로 읽힌다(없는 칸은 아래 처음 값).
    /// 협동 화면 방식은 여기 없다 — 지금은 ②의 CoopScreen이 저장한다(GameSettings.CoopScreenMode로 읽고 쓴다).
    /// </summary>
    [Serializable]
    public class SettingsData
    {
        // 파일 형식 번호. 칸의 뜻이 바뀔 때만 올린다
        public int version = 1;
        [Range(0f, 1f)] public float masterVolume = 1f;
        // 음악 — ④ (미션 배경음, 경보 음악)
        [Range(0f, 1f)] public float musicVolume = 0.8f;
        // 환경 소리 — ④ (바람·강·거리, 문·물체)
        [Range(0f, 1f)] public float ambienceVolume = 1f;
        // 유닛 소리 — ③ (발소리, 능력, 호루라기·짖기)
        [Range(0f, 1f)] public float unitVolume = 1f;
        // 화면 UI 소리 — ⑤ (버튼, 알림, 경보 사이렌 연출음)
        [Range(0f, 1f)] public float uiVolume = 1f;
        // 색약 모드 — 인물 테두리 색·굵기·깜빡임이 바뀐다 (④ OutlineColors)
        public bool colorblindMode;
        public EffectQuality effectQuality = EffectQuality.Normal;
        // 화면 흔들림. 끄면 카메라를 흔드는 효과를 모두 건너뛴다
        public bool screenShake = true;
        // 경보 때 화면 가장자리 붉은 불빛 세기 (0 = 끔)
        [Range(0f, 1f)] public float alarmEdgeIntensity = 1f;
        // 암호 퍼즐 늘 건너뛰기 — 동료가 대신 푸는 장면으로 바로 넘어간다
        public bool alwaysSkipCipherPuzzle;

        public SettingsData Clone() => (SettingsData)MemberwiseClone();

        // 범위를 벗어난 값을 고친다 (손으로 고친 파일 대비)
        public void Clamp()
        {
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            ambienceVolume = Mathf.Clamp01(ambienceVolume);
            unitVolume = Mathf.Clamp01(unitVolume);
            uiVolume = Mathf.Clamp01(uiVolume);
            alarmEdgeIntensity = Mathf.Clamp01(alarmEdgeIntensity);
            if (!Enum.IsDefined(typeof(EffectQuality), effectQuality))
                effectQuality = EffectQuality.Normal;
        }
    }
}
