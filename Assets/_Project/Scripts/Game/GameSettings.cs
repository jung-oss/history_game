using System;
using System.IO;
using HistoryGame.CameraRig;
using UnityEngine;

namespace HistoryGame.Game
{
    /// <summary>
    /// 설정 저장·신호 (⑤). 관리자가 시작할 때 읽고, 값이 바뀌면 곧바로 파일에 쓰고 Changed를 보낸다.
    /// - 읽기: GameSettings.Current.xxx (고치지 말 것 — 바꿀 때는 Edit)
    /// - 바꾸기: GameSettings.Edit(s => s.musicVolume = 0.5f)
    /// - 신호: Changed(새 값) — 무엇이 바뀌었는지는 받는 쪽이 자기 칸만 보면 된다
    /// 파일: Application.persistentDataPath/settings.json
    /// </summary>
    public static class GameSettings
    {
        const string FileName = "settings.json";

        static SettingsData current;

        /// <summary>설정이 바뀜 (읽은 직후에도 한 번)</summary>
        public static event Action<SettingsData> Changed;

        /// <summary>지금 설정. 관리자가 시작되기 전에 읽어도 파일에서 읽어 온다</summary>
        public static SettingsData Current
        {
            get
            {
                if (current == null)
                    Load();
                return current;
            }
        }

        /// <summary>효과 품질이 낮음인가 (효과 쪽 편의 값)</summary>
        public static bool LowEffects => Current.effectQuality == EffectQuality.Low;

        /// <summary>
        /// 협동 화면 방식. 지금은 ②의 CoopScreen이 저장하는 값을 그대로 쓴다 — F2로 바꿔도 같은 값.
        /// ② 저장 부분을 넘겨받으면 settings.json으로 옮긴다.
        /// </summary>
        public static CoopScreenMode CoopScreenMode
        {
            get => CoopScreen.Mode;
            set
            {
                if (CoopScreen.Mode == value)
                    return;
                CoopScreen.Mode = value;
                Changed?.Invoke(Current);
            }
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            current = null;
            Changed = null;
        }

        /// <summary>파일에서 읽는다. 없거나 깨졌으면 처음 값</summary>
        public static void Load()
        {
            var loaded = new SettingsData();
            string path = FilePath;
            try
            {
                if (File.Exists(path))
                {
                    JsonUtility.FromJsonOverwrite(File.ReadAllText(path), loaded);
                    Debug.Log($"[GameSettings] 읽음: {path}");
                }
                else
                {
                    Debug.Log($"[GameSettings] 설정 파일이 없어 처음 값으로 시작합니다: {path}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSettings] 설정 파일을 읽지 못해 처음 값으로 시작합니다: {e.Message}");
                loaded = new SettingsData();
            }

            loaded.Clamp();
            current = loaded;
            SettingsApplier.Apply(current);
            Changed?.Invoke(current);
        }

        /// <summary>값을 바꾸고 → 적용 → 저장 → Changed</summary>
        public static void Edit(Action<SettingsData> change)
        {
            if (change == null)
                return;
            change(Current);
            current.Clamp();
            SettingsApplier.Apply(current);
            Save();
            Changed?.Invoke(current);
        }

        /// <summary>모두 처음 값으로</summary>
        public static void ResetToDefaults()
        {
            current = new SettingsData();
            SettingsApplier.Apply(current);
            Save();
            Changed?.Invoke(current);
        }

        static void Save()
        {
            try
            {
                string path = FilePath;
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(current, true));
                // 쓰다가 꺼져도 옛 파일이 남게 임시 파일로 쓴 뒤 바꿔 끼운다
                if (File.Exists(path))
                    File.Delete(path);
                File.Move(tmp, path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GameSettings] 설정을 저장하지 못했습니다: {e.Message}");
            }
        }
    }
}
