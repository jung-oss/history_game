using UnityEngine;
using UnityEngine.SceneManagement;

namespace HistoryGame.Game
{
    /// <summary>
    /// 늘 살아 있는 게임 관리자 (⑤ 게임 관리·UI·통합).
    /// - 씬에 놓지 않는다. 게임이 시작되면 코드로 하나 만들어지고, 씬이 바뀌어도 남는다(DontDestroyOnLoad).
    /// - 메뉴 씬이든 맵 씬이든 어느 씬에서 바로 Play해도 자동으로 생긴다.
    /// - 게임 설정 데이터(GameConfig)를 읽고, 씬이 열리면 그 씬이 어느 미션인지 알아 둔다.
    /// - 시작할 때 설정(GameSettings)을 읽어 적용한다. 앞으로 세이브가 이 관리자 아래에 붙는다.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        const string ObjectName = "[GameManager]";

        /// <summary>지금 살아 있는 관리자. 게임이 시작된 뒤에는 늘 있다</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>지금 미션이 바뀜 (미션이 아닌 씬이면 null)</summary>
        public static event System.Action<MissionData> CurrentMissionChanged;

        /// <summary>씬 넘기기 — 다른 씬으로 갈 때는 이것만 쓴다</summary>
        public SceneFlow Scenes { get; private set; }

        /// <summary>게임 설정 데이터 (캠페인 목록 등). 파일이 없으면 빈 데이터</summary>
        public GameConfig Config { get; private set; }

        /// <summary>지금 씬의 미션. 미션 씬이 아니면(메뉴·샌드박스) null</summary>
        public MissionData CurrentMission { get; private set; }

        /// <summary>지금 열린 씬 이름</summary>
        public string CurrentSceneName => SceneManager.GetActiveScene().name;

        // 도메인 다시 읽기를 끈 Play 설정(Enter Play Mode Options)에서도 지난 Play의 값이 남지 않게 비운다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            CurrentMissionChanged = null;
        }

        // 첫 씬을 읽기 전에 관리자를 만든다 — 어느 씬에서 Play해도 같은 길로 시작
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null)
                return;
            var go = new GameObject(ObjectName);
            go.AddComponent<GameManager>();
        }

        void Awake()
        {
            // 혹시 씬에 하나 더 놓여 있으면 그쪽을 지운다 — 관리자는 하나뿐
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[GameManager] 관리자가 이미 있어서 '{gameObject.name}'의 것을 지웁니다. 씬에는 관리자를 넣지 마세요.");
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            Config = LoadConfig();
            _ = GameSettings.Current; // 설정 파일 읽기 → 다른 갈래 자리에 적용
            gameObject.AddComponent<DebugSettingKeys>();
            Scenes = gameObject.AddComponent<SceneFlow>();
            Scenes.fadeOutSeconds = Config.fadeOutSeconds;
            Scenes.fadeInSeconds = Config.fadeInSeconds;

            SceneManager.sceneLoaded += OnSceneLoaded;
            Debug.Log($"[GameManager] 관리자 시작 — 캠페인 {Config.campaigns.Count}개");
        }

        void OnDestroy()
        {
            if (Instance != this)
                return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }

        static GameConfig LoadConfig()
        {
            var config = Resources.Load<GameConfig>(GameConfig.ResourcePath);
            if (config != null)
                return config;
            Debug.LogWarning($"[GameManager] 게임 설정 데이터가 없습니다 (Resources/{GameConfig.ResourcePath}.asset). " +
                             "메뉴 \"HistoryGame/게임 데이터/MVP 캠페인 데이터 만들기\"로 만드세요. 지금은 빈 데이터로 돕니다.");
            return ScriptableObject.CreateInstance<GameConfig>();
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single)
                return;

            var mission = Config.FindMissionByScene(scene.name);
            Debug.Log(mission != null
                ? $"[GameManager] 씬 열림: {scene.name} — 미션 '{mission.title}' ({mission.missionId})"
                : $"[GameManager] 씬 열림: {scene.name} — 미션 아님");

            CurrentMission = mission;
            CurrentMissionChanged?.Invoke(mission);
        }
    }
}
