using System.IO;
using System.Linq;
using HistoryGame.Presentation;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 유닛 효과 데이터(Resources/Presentation/UnitFxData) 만들기·갱신 (③).
    /// 소리 파일은 Assets/_Project/Audio/SFX/ 아래에서 이름 앞부분으로 찾아 채운다:
    ///   SFX_Enemy_Whistle_* → 호루라기 / SFX_Animal_Bark_* → 개 짖기 / SFX_Stone_Land_* → 돌 떨어짐
    /// 이미 있는 데이터의 다른 값(색·크기 등)은 건드리지 않고 소리 목록만 다시 채운다.
    /// CharacterAnimationSetup.ApplyToOpenScene()도 이것을 부르므로, 맵 빌더가 씬을 만들 때 자동으로 생긴다.
    /// </summary>
    public static class UnitFxSetup
    {
        const string MenuPath = "HistoryGame/효과/유닛 효과 데이터 만들기·갱신";
        const string ResourcesRoot = "Assets/_Project/Resources";
        const string SfxFolder = "Assets/_Project/Audio/SFX";
        const string PropFolder = "Assets/_Project/Art/Props";

        [MenuItem(MenuPath)]
        static void Menu()
        {
            var data = EnsureData();
            Selection.activeObject = data;
            EditorGUIUtility.PingObject(data);
        }

        /// <summary>데이터가 없으면 만들고, 소리 목록을 다시 채운다. 창을 띄우지 않는다.</summary>
        public static UnitFxData EnsureData()
        {
            string assetPath = $"{ResourcesRoot}/{UnitFxData.ResourcePath}.asset";
            var data = AssetDatabase.LoadAssetAtPath<UnitFxData>(assetPath);
            if (data == null)
            {
                string folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
                EnsureFolder(folder);
                data = ScriptableObject.CreateInstance<UnitFxData>();
                AssetDatabase.CreateAsset(data, assetPath);
            }

            data.whistleClips = FindClips("SFX_Enemy_Whistle_");
            data.barkClips = FindClips("SFX_Animal_Bark_");
            data.stoneClips = FindClips("SFX_Stone_Land_");
            // 손 소품: 비어 있을 때만 채운다 (사람이 바꾼 것은 그대로 둔다)
            if (data.cipherGridPrefab == null)
                data.cipherGridPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "/Prop_CipherGrid.fbx");
            if (data.cipherLetterPrefab == null)
                data.cipherLetterPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "/Prop_CipherLetter.fbx");
            if (data.lanternPrefab == null)
                data.lanternPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PropFolder + "/Prop_HandLantern.fbx");
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UnitFxSetup] {assetPath} — 호루라기 {data.whistleClips.Length} · 짖기 {data.barkClips.Length} · 돌 {data.stoneClips.Length} · 격자판 {(data.cipherGridPrefab != null ? "있음" : "없음")} · 편지 {(data.cipherLetterPrefab != null ? "있음" : "없음")}");
            return data;
        }

        static AudioClip[] FindClips(string prefix)
        {
            if (!AssetDatabase.IsValidFolder(SfxFolder))
                return new AudioClip[0];
            return AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => Path.GetFileNameWithoutExtension(p).StartsWith(prefix))
                .OrderBy(p => p)
                .Select(AssetDatabase.LoadAssetAtPath<AudioClip>)
                .Where(c => c != null)
                .ToArray();
        }

        static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
