using HistoryGame.Enemies;
using UnityEngine;
using UnityEngine.Audio;

namespace HistoryGame.Missions
{
    /// <summary>
    /// 미션 배경음과 경보 음악 (④, 연결 규칙 2절 "경보 단계가 바뀌면 ②가 신호를 내고 ④가 음악을 바꾼다").
    /// ②의 EnemyController.AlertChanged에서 경보 중인 적이 하나라도 있으면(AlarmCount > 0) 경보 음악으로,
    /// 모두 풀리면 평소 음악으로 서서히 넘어간다.
    /// 소리 파일은 아직 없다 — 곡이 생기면 calm·alarm 칸에 넣는다(Audio/Music/). 비어 있으면 아무 소리도 안 낸다.
    /// 출력 그룹: ⑤가 오디오 믹서를 만들면 음악 그룹을 output에 넣는다(지금은 비워 둠 — ⑤ 12-18 안내).
    /// 맵 빌더가 미션 씬에 하나 만든다. 관리자가 아니라 맵 물건이다.
    /// </summary>
    public class MissionMusic : MonoBehaviour
    {
        [SerializeField, Tooltip("평소 배경음 (반복)")] AudioClip calm;
        [SerializeField, Tooltip("경보 음악 (반복)")] AudioClip alarm;
        [SerializeField, Tooltip("⑤의 오디오 믹서 음악 그룹 (없으면 비움)")] AudioMixerGroup output;
        [SerializeField, Range(0f, 1f)] float volume = 0.6f;
        [SerializeField, Tooltip("바뀌는 데 걸리는 시간 (초)")] float fadeSeconds = 1.5f;

        AudioSource calmSource, alarmSource;
        float alarmWeight;     // 0 = 평소, 1 = 경보
        bool alarmWanted;

        void Awake()
        {
            calmSource = MakeSource(calm);
            alarmSource = MakeSource(alarm);
        }

        AudioSource MakeSource(AudioClip clip)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = output;
            src.volume = 0f;
            if (clip != null)
                src.Play();
            return src;
        }

        void OnEnable() => EnemyController.AlertChanged += OnAlertChanged;
        void OnDisable() => EnemyController.AlertChanged -= OnAlertChanged;

        void OnAlertChanged(AlertChange change)
        {
            if (change.AlarmStarted || change.AlarmEnded)
                alarmWanted = EnemyController.AlarmCount > 0;
        }

        void Update()
        {
            float target = alarmWanted ? 1f : 0f;
            float step = fadeSeconds > 0f ? Time.unscaledDeltaTime / fadeSeconds : 1f;
            alarmWeight = Mathf.MoveTowards(alarmWeight, target, step);
            calmSource.volume = volume * (1f - alarmWeight);
            alarmSource.volume = volume * alarmWeight;
        }
    }
}
