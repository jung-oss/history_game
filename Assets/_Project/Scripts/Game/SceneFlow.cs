using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HistoryGame.Game
{
    /// <summary>
    /// 씬 넘기기 (⑤). 관리자(GameManager)와 같은 물체에 붙어 늘 살아 있다.
    /// 순서: 화면 어둡게 → 씬 읽기(비동기) → 새 씬 한 프레임 돌림 → 화면 밝게.
    /// - 넘기는 동안 IsLoading이 true. 다른 갈래는 이 값을 보고 입력을 무시할 수 있다.
    /// - 신호: LoadStarted(씬 이름) — 어두워지기 시작할 때, LoadFinished(씬 이름) — 새 씬이 열리고 밝아지기 직전.
    /// - 에디터에서는 빌드 씬 목록에 없는 씬도 경로를 찾아 연다(경고를 남김). 빌드에서는 목록에 있어야 한다.
    /// </summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        /// <summary>지금 씬을 넘기는 중인가 (어두워지기 시작 ~ 다 밝아질 때까지)</summary>
        public static bool IsLoading { get; private set; }

        /// <summary>씬 넘기기 시작 (넘어갈 씬 이름)</summary>
        public static event Action<string> LoadStarted;

        /// <summary>새 씬이 열림 — 밝아지기 직전 (열린 씬 이름)</summary>
        public static event Action<string> LoadFinished;

        // 화면 전환 시간(초). 시간 정지(timeScale 0) 중에도 흐르게 실제 시간으로 잰다.
        // 값은 관리자가 게임 설정 데이터(GameConfig)에서 넣는다. 아래는 데이터가 없을 때의 기본값.
        public float fadeOutSeconds = 0.35f;
        public float fadeInSeconds = 0.45f;

        float fade; // 0 = 다 보임, 1 = 까맣게

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            IsLoading = false;
            LoadStarted = null;
            LoadFinished = null;
        }

        /// <summary>씬을 이름으로 연다. 이미 넘기는 중이면 무시하고 false</summary>
        public bool Load(string sceneName)
        {
            if (IsLoading)
            {
                Debug.LogWarning($"[SceneFlow] 이미 씬을 넘기는 중이라 '{sceneName}' 요청을 무시합니다.");
                return false;
            }
            if (string.IsNullOrEmpty(sceneName))
            {
                Debug.LogError("[SceneFlow] 씬 이름이 비어 있습니다.");
                return false;
            }
            StartCoroutine(LoadRoutine(sceneName));
            return true;
        }

        /// <summary>지금 씬을 처음부터 다시 연다</summary>
        public bool ReloadCurrent() => Load(SceneManager.GetActiveScene().name);

        IEnumerator LoadRoutine(string sceneName)
        {
            IsLoading = true;
            LoadStarted?.Invoke(sceneName);

            yield return FadeTo(1f, fadeOutSeconds);

            var op = BeginLoad(sceneName);
            if (op == null)
            {
                Debug.LogError($"[SceneFlow] 씬 '{sceneName}'을(를) 찾지 못했습니다. 이름과 빌드 씬 목록을 확인하세요.");
                yield return FadeTo(0f, fadeInSeconds);
                IsLoading = false;
                yield break;
            }

            while (!op.isDone)
                yield return null;

            // 새 씬의 Awake·Start가 돈 뒤에 알린다
            yield return null;
            LoadFinished?.Invoke(SceneManager.GetActiveScene().name);

            yield return FadeTo(0f, fadeInSeconds);
            IsLoading = false;
        }

        IEnumerator FadeTo(float target, float seconds)
        {
            float start = fade;
            if (seconds <= 0f)
            {
                fade = target;
                yield break;
            }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                fade = Mathf.Lerp(start, target, Mathf.Clamp01(t / seconds));
                yield return null;
            }
            fade = target;
        }

        static AsyncOperation BeginLoad(string sceneName)
        {
            if (Application.CanStreamedLevelBeLoaded(sceneName))
                return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

#if UNITY_EDITOR
            string path = FindScenePathInEditor(sceneName);
            if (path != null)
            {
                Debug.LogWarning($"[SceneFlow] '{sceneName}'이(가) 빌드 씬 목록에 없어 에디터에서만 경로로 엽니다: {path}");
                return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    path, new LoadSceneParameters(LoadSceneMode.Single));
            }
#endif
            return null;
        }

#if UNITY_EDITOR
        static string FindScenePathInEditor(string sceneName)
        {
            foreach (string guid in UnityEditor.AssetDatabase.FindAssets($"t:Scene {sceneName}"))
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == sceneName)
                    return path;
            }
            return null;
        }
#endif

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // 확인용: F9 = 지금 씬 다시 열기 (에디터·개발 빌드에서만)
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
                ReloadCurrent();
        }
#endif

        void OnGUI()
        {
            if (fade <= 0f)
                return;
            GUI.depth = -1000; // 다른 화면(HUD·브리핑)보다 위에
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, fade);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
