using HistoryGame.Missions;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 건물 가림 처리 2단계 A — 시험용 메뉴 (기획 7절 2단계, 가이드 11).
    /// 이 단계에서는 셰이더를 고른 오브젝트에만 입혀 본다. 맵 건물 전체에 입히는 일은 3단계(아트 입히기 + 팔레트 "비침 가능" 칸).
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string OcclusionShaderName = "HistoryGame/EnvironmentLit";
        const string OcclusionResourceFolder = "Assets/_Project/Resources/Map";
        const string OcclusionMaterialFolder = "Assets/_Project/Art/Materials/Occlusion";

        [MenuItem("HistoryGame/건물 투명화/2단계 - 설정 데이터·시험 재질 만들기")]
        public static void CreateOcclusionAssetsMenu()
        {
            if (EnsureOcclusionTestMaterial() == null)
                return;
            EditorUtility.DisplayDialog("완료",
                $"만들었습니다 (있던 것은 그대로).\n\n{OcclusionResourceFolder}/OcclusionSettings.asset\n{OcclusionMaterialFolder}/M_OcclusionTest.mat\n\n" +
                "다음: 시험할 건물(회색 상자나 아트)을 Hierarchy에서 고른 뒤\n\"2단계 - 시험: 고른 오브젝트에 비침 재질 입히기\".", "확인");
        }

        [MenuItem("HistoryGame/건물 투명화/2단계 - 시험: 고른 오브젝트에 비침 재질 입히기")]
        public static void ApplyOcclusionTestMenu()
        {
            var mat = EnsureOcclusionTestMaterial();
            if (mat == null)
                return;
            int n = 0;
            foreach (var go in Selection.gameObjects)
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Undo.RecordObject(r, "비침 재질 시험");
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                        mats[i] = mat;
                    r.sharedMaterials = mats;
                    if (!r.enabled)
                        r.enabled = true;   // 아트를 입혀 꺼진 회색 상자도 시험할 수 있게 켠다
                    n++;
                }
            Debug.Log($"[건물 투명화 2단계] 시험 재질을 {n}개 렌더러에 입혔습니다. 되돌리기: Ctrl+Z, 또는 씬을 저장하지 말고 다시 열기");
        }

        [MenuItem("HistoryGame/건물 투명화/2단계 - 시험: 고른 오브젝트에 비침 재질 입히기", true)]
        static bool ApplyOcclusionTestValidate() => Selection.gameObjects.Length > 0 && !EditorApplication.isPlaying;

        static Material EnsureOcclusionTestMaterial()
        {
            var shader = Shader.Find(OcclusionShaderName);
            if (shader == null)
            {
                EditorUtility.DisplayDialog("셰이더 없음",
                    $"{OcclusionShaderName}을 찾지 못했습니다. Assets/_Project/Shaders/EnvironmentLit.shader를 골라 Inspector에 오류가 있는지 보세요.", "확인");
                return null;
            }
            LoadOrCreate<OcclusionSettings>(OcclusionResourceFolder, "OcclusionSettings", _ => { });

            EnsureFolder(OcclusionMaterialFolder);
            string path = $"{OcclusionMaterialFolder}/M_OcclusionTest.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader) { name = "M_OcclusionTest" };
                mat.SetColor("_BaseColor", new Color(0.62f, 0.6f, 0.56f));
                AssetDatabase.CreateAsset(mat, path);
            }
            AssetDatabase.SaveAssets();
            return mat;
        }
    }
}
