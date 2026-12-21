using HistoryGame.Enemies;
using HistoryGame.Missions;
using HistoryGame.Units;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 건물 가림 처리 1단계 B — 인물 실루엣·테두리 (기획: docs/기획/건물_투명화_기획.md 7절 1단계, 가이드 10).
    /// - 재질 2개와 색 데이터를 만든다 (이미 있으면 그대로 둔다)
    /// - 열린 씬의 영웅·아군·적에 UnitOutline을 붙인다 (여러 번 불러도 같은 결과)
    /// URP 렌더러에 "Render Objects" 기능을 더하는 일은 사람이 가이드대로 한다.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string OutlineMaterialFolder = "Assets/_Project/Art/Materials/Outline";
        const string VisualDataFolder = "Assets/_Project/Data/Visual";
        const string OutlineShaderName = "HistoryGame/UnitSilhouette";

        [MenuItem("HistoryGame/건물 투명화/1단계 - 실루엣 재질·색 데이터 만들기")]
        public static void CreateOutlineAssetsMenu()
        {
            if (EnsureOutlineAssets() == null)
                return;
            EditorUtility.DisplayDialog("완료",
                $"만들었습니다 (있던 것은 그대로).\n\n{OutlineMaterialFolder}/M_HeroSilhouette.mat\n{OutlineMaterialFolder}/M_EnemyRim.mat\n{VisualDataFolder}/OutlineColors.asset\n\n" +
                "다음: 가이드 10의 \"렌더러 기능 더하기\".", "확인");
        }

        [MenuItem("HistoryGame/건물 투명화/1단계 - 열린 씬 인물에 테두리 붙이기")]
        public static void AttachOutlinesMenu()
        {
            if (!CanBuild())
            {
                EditorUtility.DisplayDialog("Play 모드 중", "Play를 끈 뒤 다시 실행하세요.", "확인");
                return;
            }
            int n = AttachOutlinesToOpenScene();
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorUtility.DisplayDialog("완료", $"인물 {n}명에 테두리(UnitOutline)를 붙이고 씬을 저장했습니다.", "확인");
        }

        [MenuItem("HistoryGame/건물 투명화/1단계 - 색 데이터를 코드 기본값으로 (색약 값·갇힘 칸 반영)")]
        public static void ResetOutlineColorsMenu()
        {
            var colors = AssetDatabase.LoadAssetAtPath<OutlineColors>($"{VisualDataFolder}/OutlineColors.asset");
            if (colors == null)
            {
                EditorUtility.DisplayDialog("에셋 없음", "먼저 \"1단계 - 실루엣 재질·색 데이터 만들기\"를 실행하세요.", "확인");
                return;
            }
            if (!EditorUtility.DisplayDialog("색 데이터 되돌리기",
                    "OutlineColors.asset의 모든 색·굵기 값을 코드 기본값으로 바꿉니다.\n(색약 모드 굵기 고침, 9번째 칸 '갇힘' 추가 — 12-18)\n손으로 조정한 값은 사라집니다.", "바꾸기", "취소"))
                return;
            Undo.RecordObject(colors, "색 데이터 되돌리기");
            colors.ResetToCodeDefaults();
            EditorUtility.SetDirty(colors);
            AssetDatabase.SaveAssets();
            Debug.Log("[건물 투명화 1단계] OutlineColors.asset을 코드 기본값으로 바꿨습니다 (적 9칸).");
        }

        /// <summary>재질 2개와 색 데이터. 셰이더가 없으면 null</summary>
        static OutlineColors EnsureOutlineAssets()
        {
            var shader = Shader.Find(OutlineShaderName);
            if (shader == null)
            {
                EditorUtility.DisplayDialog("셰이더 없음",
                    $"{OutlineShaderName} 셰이더를 찾지 못했습니다. Assets/_Project/Shaders/UnitSilhouette.shader가 컴파일되었는지 Console을 보세요.", "확인");
                return null;
            }

            EnsureFolder(OutlineMaterialFolder);
            // 가려진 부분만 (깊이 Greater) / 보이는 몸 가장자리 (깊이 LessEqual)
            EnsureOutlineMaterial("M_HeroSilhouette", shader, UnityEngine.Rendering.CompareFunction.Greater, 0.35f);
            EnsureOutlineMaterial("M_EnemyRim", shader, UnityEngine.Rendering.CompareFunction.LessEqual, 0f);

            var colors = LoadOrCreate<OutlineColors>(VisualDataFolder, "OutlineColors", _ => { });
            AssetDatabase.SaveAssets();
            return colors;
        }

        static void EnsureOutlineMaterial(string name, Shader shader, UnityEngine.Rendering.CompareFunction zTest, float fill)
        {
            string path = $"{OutlineMaterialFolder}/{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                return; // 사람이 조정한 값은 덮어쓰지 않는다
            var mat = new Material(shader) { name = name };
            mat.SetFloat("_ZTest", (float)zTest);
            mat.SetFloat("_OutlineFill", fill);
            AssetDatabase.CreateAsset(mat, path);
        }

        /// <summary>열린 씬의 영웅·아군(Unit)과 적(EnemyController)에 UnitOutline을 붙인다. 붙인 수</summary>
        static int AttachOutlinesToOpenScene()
        {
            var colors = EnsureOutlineAssets();
            if (colors == null)
                return 0;

            int n = 0;
            foreach (var u in Object.FindObjectsByType<Unit>(FindObjectsInactive.Include))
                if (AttachOutline(u.gameObject, colors)) n++;
            foreach (var e in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include))
                if (AttachOutline(e.gameObject, colors)) n++;
            Debug.Log($"[건물 투명화 1단계] 테두리 {n}명");
            return n;
        }

        static bool AttachOutline(GameObject go, OutlineColors colors)
        {
            var outline = go.GetComponent<UnitOutline>();
            if (outline == null)
                outline = go.AddComponent<UnitOutline>();
            Edit(outline, so => so.FindProperty("colors").objectReferenceValue = colors);
            return true;
        }
    }
}
