using System.Collections.Generic;
using System.IO;
using HistoryGame.Game;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// ⑤ 게임 데이터 메뉴.
    /// - "MVP 캠페인 데이터 만들기": 게임 설정·캠페인·미션 에셋의 처음 파일을 만든다. 이미 있는 파일은 덮어쓰지 않는다.
    /// - "빌드 씬 목록 맞추기": 메인 메뉴 씬과 캠페인 미션 씬을 캠페인 순서대로 빌드 목록 맨 앞에 놓는다.
    ///   목록에 원래 있던 다른 씬(샌드박스 등)은 뒤에 그대로 둔다.
    /// 새 미션을 더할 때: 미션 에셋을 만들어(Create > HistoryGame > 게임 > 미션) 캠페인 목록에 넣고 → 빌드 씬 목록 맞추기.
    /// </summary>
    public static class BuildGameData
    {
        const string ConfigFolder = "Assets/_Project/Resources/Game";
        const string CampaignFolder = "Assets/_Project/Data/Campaigns";
        const string MissionFolder = "Assets/_Project/Data/Missions";

        [MenuItem("HistoryGame/게임 데이터/MVP 캠페인 데이터 만들기")]
        static void CreateMvpData()
        {
            var andong = LoadOrCreate<MissionData>(MissionFolder, "Mission_Andong1920", m =>
            {
                m.missionId = "andong1920";
                m.title = "남은 문서를 옮겨라";
                m.subtitle = "1920년 1월 · 안동 이륭양행 → 압록강 → 신의주";
                m.sceneName = "Mission_Andong1920";
                m.briefing = "안동 교통사무국장 홍성익이 밀정의 밀고로 붙잡혔다. 남은 사람은 연락원 윤서진과 그의 동료 강태오. " +
                             "일본 경찰의 수색이 이륭양행까지 닿기 전에, 남은 기밀문서와 연락망 명단을 압록강 건너 신의주의 연락원에게 넘겨야 한다.";
                m.requiredMissions = new MissionData[0];
            });

            // 캠페인 이름·구성은 ①이 정하면 고친다. 지금은 MVP 미션 하나짜리
            var mvp = LoadOrCreate<CampaignData>(CampaignFolder, "Campaign_MVP", c =>
            {
                c.campaignId = "mvp";
                c.title = "MVP";
                c.subtitle = "1920 · 윤서진과 강태오";
                c.missions = new List<MissionData> { andong };
            });

            var config = LoadOrCreate<GameConfig>(ConfigFolder, "GameConfig", g =>
            {
                g.campaigns = new List<CampaignData> { mvp };
                g.mainMenuScene = "";
            });

            AssetDatabase.SaveAssets();
            Selection.activeObject = config;
            Debug.Log($"[게임 데이터] 준비됨: {AssetDatabase.GetAssetPath(config)} · {AssetDatabase.GetAssetPath(mvp)} · {AssetDatabase.GetAssetPath(andong)}");
        }

        [MenuItem("HistoryGame/게임 데이터/빌드 씬 목록 맞추기")]
        static void SyncBuildScenes()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>($"{ConfigFolder}/GameConfig.asset");
            if (config == null)
            {
                Debug.LogError("[게임 데이터] GameConfig가 없습니다. 먼저 \"MVP 캠페인 데이터 만들기\"를 실행하세요.");
                return;
            }

            var wanted = new List<string>();
            var missing = new List<string>();

            void Add(string sceneName, string what)
            {
                if (string.IsNullOrWhiteSpace(sceneName))
                    return;
                string path = FindScenePath(sceneName);
                if (path == null)
                    missing.Add($"{what} '{sceneName}'");
                else if (!wanted.Contains(path))
                    wanted.Add(path);
            }

            Add(config.mainMenuScene, "메인 메뉴");
            foreach (var m in config.AllMissions())
                Add(m.sceneName, $"미션 {m.missionId}");

            var result = new List<EditorBuildSettingsScene>();
            foreach (string path in wanted)
                result.Add(new EditorBuildSettingsScene(path, true));
            foreach (var old in EditorBuildSettings.scenes)
            {
                if (!wanted.Contains(old.path))
                    result.Add(old);
            }
            EditorBuildSettings.scenes = result.ToArray();

            var lines = new List<string>();
            for (int i = 0; i < result.Count; i++)
                lines.Add($"{i}: {result[i].path}{(result[i].enabled ? "" : " (꺼짐)")}");
            Debug.Log("[게임 데이터] 빌드 씬 목록:\n" + string.Join("\n", lines));
            if (missing.Count > 0)
                Debug.LogWarning("[게임 데이터] 씬 파일을 찾지 못함: " + string.Join(", ", missing));
        }

        [MenuItem("HistoryGame/게임 데이터/MVP 캠페인 데이터 만들기", true)]
        [MenuItem("HistoryGame/게임 데이터/빌드 씬 목록 맞추기", true)]
        static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

        static string FindScenePath(string sceneName)
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:Scene {sceneName}", new[] { "Assets/_Project" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == sceneName)
                    return path;
            }
            return null;
        }

        static T LoadOrCreate<T>(string folder, string fileName, System.Action<T> fill) where T : ScriptableObject
        {
            string path = $"{folder}/{fileName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing;

            EnsureFolder(folder);
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
