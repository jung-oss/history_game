using System.Collections.Generic;
using System.IO;
using HistoryGame.Missions;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 5단계b: 안동 1920 미션 씬에 Blender 아트(Andong1920_Env.fbx)를 입힌다.
    ///
    /// - 회색 상자는 지우지 않고 보이지만 않게 한다 (충돌·길찾기·시야 가림은 그대로)
    /// - Blender 이름 규칙 (art_source/blender/kit.py):
    ///     Solid_*   : 상자 충돌체를 붙이고 NavMesh를 다시 굽는다
    ///     Cutaway_* : 영웅이 들어가면 숨긴다 (RoofCutaway)
    ///     Occluder_*: 영웅이 건물 북쪽 뒤에 있어 카메라에서 가려지면 숨긴다 (RoofCutaway, 높은 건물 위층)
    ///     Floor2_*  : 2층 바닥·2층 가구. 영웅이 그 아래(1층)에 있을 때만 숨긴다 (RoofCutaway onlyWhenBelow, 2026-12-16)
    ///     Lamp_*    : 등불 점광원
    ///     Axis_*    : 축 맞춤 표지 (숨김). FBX 축 설정과 상관없이 Blender (x, y, z) = Unity (x, z, y)로 맞춘다
    /// - 재질은 Blender 재질 이름과 같은 URP 재질을 만들어 바꿔 끼운다 (Art/Environment/Materials)
    /// </summary>
    public static partial class SandboxBuilder
    {
        // 맵별 아트 FBX와 씬에 얹을 루트 이름
        const string AndongArtFbxPath = "Assets/_Project/Art/Environment/Andong1920/Andong1920_Env.fbx";
        const string AndongArtRootName = "Art_Andong1920";
        const string HarbinArtFbxPath = "Assets/_Project/Art/Environment/Harbin1909/Harbin1909_Station_Env.fbx";
        const string HarbinArtRootName = "Art_Harbin1909_Station";
        const string ArtMaterialFolder = "Assets/_Project/Art/Environment/Materials";

        // Blender kit.py PALETTE와 같은 값 (Blender 값은 선형 색 → .gamma로 바꿔 넣는다)
        static readonly Dictionary<string, Color> ArtPalette = new()
        {
            { "M_Snow", new Color(0.86f, 0.89f, 0.93f) },
            { "M_SnowDirty", new Color(0.62f, 0.63f, 0.66f) },
            { "M_GreyBrick", new Color(0.36f, 0.36f, 0.38f) },
            { "M_GreyBrickDark", new Color(0.25f, 0.25f, 0.27f) },
            { "M_RoofTile", new Color(0.11f, 0.11f, 0.13f) },
            { "M_RedBrick", new Color(0.42f, 0.18f, 0.13f) },
            { "M_Stone", new Color(0.46f, 0.45f, 0.42f) },
            { "M_StoneDark", new Color(0.30f, 0.29f, 0.28f) },
            { "M_Plaster", new Color(0.74f, 0.71f, 0.64f) },
            { "M_Wood", new Color(0.34f, 0.23f, 0.15f) },
            { "M_WoodDark", new Color(0.19f, 0.12f, 0.08f) },
            { "M_WoodPlank", new Color(0.43f, 0.33f, 0.23f) },
            { "M_Iron", new Color(0.14f, 0.15f, 0.17f) },
            { "M_Rail", new Color(0.50f, 0.50f, 0.52f) },
            { "M_Ice", new Color(0.66f, 0.75f, 0.82f) },
            { "M_IceThin", new Color(0.30f, 0.40f, 0.48f) },
            { "M_WaterDark", new Color(0.03f, 0.06f, 0.09f) },
            { "M_Dirt", new Color(0.33f, 0.28f, 0.23f) },
            { "M_GroundSnow", new Color(0.70f, 0.72f, 0.75f) },
            { "M_Earth", new Color(0.30f, 0.26f, 0.21f) },
            { "M_Window_Lit", new Color(1.00f, 0.70f, 0.36f) },
            { "M_Window_Dark", new Color(0.07f, 0.09f, 0.13f) },
            { "M_Cloth_Red", new Color(0.55f, 0.12f, 0.10f) },
            { "M_Cloth_Yellow", new Color(0.76f, 0.60f, 0.16f) },
            { "M_Cloth_Navy", new Color(0.12f, 0.16f, 0.30f) },
            { "M_Log", new Color(0.45f, 0.33f, 0.22f) },
            { "M_LogEnd", new Color(0.66f, 0.53f, 0.36f) },
            { "M_Sack", new Color(0.56f, 0.49f, 0.37f) },
            { "M_Lantern", new Color(1.00f, 0.72f, 0.38f) },
            { "M_Pine", new Color(0.10f, 0.18f, 0.14f) },
            { "M_Reed", new Color(0.55f, 0.47f, 0.32f) },
            { "M_Marker", new Color(1.00f, 0.00f, 1.00f) },
            { "M_PlasterOchre", new Color(0.60f, 0.48f, 0.30f) },
            { "M_PlasterCream", new Color(0.78f, 0.72f, 0.58f) },
            { "M_RoofGreen", new Color(0.10f, 0.22f, 0.18f) },
            { "M_Cobble", new Color(0.34f, 0.33f, 0.31f) },
            { "M_PlatformStone", new Color(0.46f, 0.44f, 0.41f) },
            { "M_Ballast", new Color(0.28f, 0.26f, 0.24f) },
            { "M_TrainGreen", new Color(0.07f, 0.17f, 0.13f) },
            { "M_TrainBlue", new Color(0.07f, 0.10f, 0.22f) },
            { "M_Brass", new Color(0.55f, 0.42f, 0.15f) },
            { "M_Cloth_Blue", new Color(0.14f, 0.28f, 0.58f) },
            { "M_LeafYellow", new Color(0.62f, 0.45f, 0.10f) },
            { "M_BirchBark", new Color(0.80f, 0.78f, 0.72f) },
            { "M_Horse", new Color(0.25f, 0.16f, 0.10f) },
            { "M_GrassDry", new Color(0.42f, 0.38f, 0.22f) },
            // 실내 (2026-12-16, 안동 2층 집)
            { "M_Paper", new Color(0.80f, 0.74f, 0.58f) },
            { "M_Tatami", new Color(0.52f, 0.49f, 0.30f) },
            { "M_Felt", new Color(0.36f, 0.28f, 0.20f) },
            { "M_Porcelain", new Color(0.80f, 0.80f, 0.76f) },
            { "M_Pottery", new Color(0.28f, 0.18f, 0.11f) },
            { "M_Glass", new Color(0.50f, 0.58f, 0.62f) },
            { "M_Straw", new Color(0.62f, 0.54f, 0.34f) },
            { "M_Lacquer", new Color(0.20f, 0.08f, 0.06f) },
        };

        static readonly Dictionary<string, float> ArtEmission = new()
        {
            { "M_Window_Lit", 1.6f },
            { "M_Lantern", 3.0f },
        };

        [MenuItem("HistoryGame/5단계b - 안동 1920 아트 입히기")]
        public static void DressMissionAndong1920() =>
            DressMission($"{MissionFolder}/Mission_Andong1920.unity", AndongArtFbxPath, AndongArtRootName,
                "5단계 - 미션 맵 만들기 (안동 1920)", SetDressedNightLighting, BuildAndongEnvironmentFx);

        [MenuItem("HistoryGame/6단계b - 하얼빈역 아트 입히기")]
        public static void DressHarbinStation1909() =>
            DressMission($"{MissionFolder}/{HarbinSceneName}.unity",
                HarbinArtFbxPath, HarbinArtRootName,
                "6단계 - 하얼빈역 회색 상자 (1909)", SetDressedMorningLighting);

        /// <summary>맵 공용: 씬을 열고 FBX를 얹고 회색 상자를 숨기고 NavMesh를 다시 굽는다</summary>
        static void DressMission(string scenePath, string fbxPath, string rootName, string buildMenuName,
            System.Action lighting, System.Action extras = null)
        {
            if (!CanBuild())
            {
                EditorUtility.DisplayDialog("Play 모드 중", "Play를 끈 뒤 다시 실행하세요.", "확인");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != scenePath)
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
                {
                    EditorUtility.DisplayDialog("씬 없음", $"먼저 \"{buildMenuName}\" 메뉴를 실행하세요.", "확인");
                    return;
                }
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            var model = PrepareArtModel(fbxPath);
            if (model == null)
            {
                EditorUtility.DisplayDialog("FBX 없음", $"{fbxPath} 파일이 없습니다.", "확인");
                return;
            }

            // 이전에 입힌 아트 지우기
            ClearEnvFx();   // 환경 효과도 새로 (SandboxBuilder.EnvironmentFx.cs)
            var old = GameObject.Find(rootName);
            if (old != null)
                Object.DestroyImmediate(old);

            var art = (GameObject)PrefabUtility.InstantiatePrefab(model);
            art.name = rootName;
            if (!AlignArtAxes(art.transform, out string axisReport))
            {
                Object.DestroyImmediate(art);
                EditorUtility.DisplayDialog("축 맞춤 실패", axisReport, "확인");
                return;
            }

            int solids = 0, cutaways = 0, lamps = 0, smokes = 0;
            foreach (var r in art.GetComponentsInChildren<MeshRenderer>(true))
            {
                var go = r.gameObject;
                string n = go.name;
                if (n.StartsWith("VFX_"))
                {
                    // Blender 효과 자리 표지 (작은 상자): 숨기고 그 자리에 효과를 놓는다
                    r.enabled = false;
                    if (n.StartsWith("VFX_Chimney_Smoke"))
                    {
                        AddChimneySmoke(n, r.bounds.center);
                        smokes++;
                    }
                    continue;
                }
                if (n.StartsWith("Axis_"))
                {
                    go.SetActive(false);
                    continue;
                }
                if (n.StartsWith("Solid_"))
                {
                    go.AddComponent<BoxCollider>();   // 메시 크기에 맞춰진다
                    go.isStatic = true;
                    solids++;
                }
                else if (n.StartsWith("Cutaway_") || n.StartsWith("Occluder_"))
                {
                    go.AddComponent<RoofCutaway>();
                    cutaways++;
                }
                else if (n.StartsWith("Floor2_"))
                {
                    var cut = go.AddComponent<RoofCutaway>();
                    Edit(cut, so => so.FindProperty("onlyWhenBelow").boolValue = true);
                    cutaways++;
                }
                else
                {
                    go.isStatic = true;
                }
                if (n.StartsWith("Lamp_"))
                {
                    AddLampLight(go.transform, r.bounds.center);
                    AddLampGlow(go.transform, r.bounds.center);
                    lamps++;
                }
            }

            HideGrayBox();
            RebakeMissionNavMesh(scenePath);
            lighting?.Invoke();
            extras?.Invoke();
            // ③ 요청(12-16): 영웅·적 캡슐에 3D 모델·동작 붙이기
            HistoryGame.EditorTools.CharacterAnimationSetup.ApplyToOpenScene();
            AttachOutlinesToOpenScene();   // 건물 가림 처리 1단계 B

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[아트 입히기] {axisReport} / 충돌 {solids}, 잘라 보기 {cutaways}, 등불 {lamps}");
            EditorUtility.DisplayDialog("완료",
                $"아트를 입혔습니다.\n충돌 건물·더미 {solids}개, 잘라 보기 {cutaways}개, 등불 {lamps}개, 굴뚝 연기 {smokes}개.\n\n" +
                "Play ▶ 로 그 맵 가이드의 체크리스트를 다시 확인하세요.\n" +
                $"맵을 \"{buildMenuName}\"로 다시 만들면 아트가 빠지므로 이 메뉴를 한 번 더 실행합니다.", "확인");
        }

        /// <summary>FBX 가져오기 설정과 재질 바꿔 끼우기</summary>
        static GameObject PrepareArtModel(string fbxPath)
        {
            var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null)
                return null;

            EnsureFolder(ArtMaterialFolder);
            bool changed = false;
            if (importer.importCameras || importer.importLights || importer.importAnimation ||
                importer.animationType != ModelImporterAnimationType.None ||
                importer.materialImportMode != ModelImporterMaterialImportMode.ImportViaMaterialDescription)
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                changed = true;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var pair in ArtPalette)
            {
                string path = $"{ArtMaterialFolder}/{pair.Key}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }
                m.shader = shader;
                var c = pair.Value.gamma;
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", pair.Key.StartsWith("M_Ice") ? 0.55f : 0.1f);
                if (ArtEmission.TryGetValue(pair.Key, out float e))
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                    m.SetColor("_EmissionColor", c * e);
                }
                EditorUtility.SetDirty(m);

                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                var map = importer.GetExternalObjectMap();
                if (!map.TryGetValue(id, out var current) || current != m)
                {
                    importer.AddRemap(id, m);
                    changed = true;
                }
            }
            AssetDatabase.SaveAssets();
            if (changed)
                importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
        }

        /// <summary>Axis_* 표지 4개로 FBX가 어떤 축으로 들어왔든 Blender (x, y, z) = Unity (x, z, y)에 맞춘다</summary>
        static bool AlignArtAxes(Transform root, out string report)
        {
            root.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            root.localScale = Vector3.one;

            bool Find(string name, out Vector3 p)
            {
                p = Vector3.zero;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.gameObject.name == name)
                    {
                        p = r.bounds.center;
                        return true;
                    }
                return false;
            }

            if (!Find("Axis_Origin", out var o) || !Find("Axis_East", out var e) ||
                !Find("Axis_North", out var n) || !Find("Axis_Up", out var u))
            {
                report = "FBX에 Axis_Origin / Axis_East / Axis_North / Axis_Up 표지가 없습니다. Blender 스크립트로 다시 내보내세요.";
                return false;
            }

            var a = Matrix4x4.identity;
            a.SetColumn(0, e - o);
            a.SetColumn(1, u - o);
            a.SetColumn(2, n - o);
            var m = Matrix4x4.Scale(Vector3.one * 50f) * a.inverse;   // 표지 사이 거리는 50m
            float det = m.determinant;
            var s = Matrix4x4.Scale(new Vector3(det < 0f ? -1f : 1f, 1f, 1f));
            var rot = m * s;
            float k = ((Vector3)rot.GetColumn(0)).magnitude;
            var q = Quaternion.LookRotation(rot.GetColumn(2), rot.GetColumn(1));

            root.rotation = q;
            root.localScale = new Vector3(det < 0f ? -k : k, k, k);
            root.position = -(q * Vector3.Scale(root.localScale, o));

            Find("Axis_North", out var n2);
            Find("Axis_East", out var e2);
            float err = (n2 - new Vector3(0f, 0f, 50f)).magnitude + (e2 - new Vector3(50f, 0f, 0f)).magnitude;
            report = $"축 맞춤: 회전 {q.eulerAngles}, 크기 {root.localScale}, 오차 {err:0.000}m";
            return err < 0.5f;
        }

        static void AddLampLight(Transform lamp, Vector3 center)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(lamp, true);
            go.transform.position = center;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 9f;
            light.intensity = 2.2f;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.shadows = LightShadows.None;
        }

        /// <summary>회색 상자·바닥·강 색 판을 보이지 않게 한다 (충돌체는 남긴다)</summary>
        /// <summary>아직 Blender 아트가 없어 아트를 입힌 뒤에도 보이게 남기는 회색 상자 (이름 앞부분). 아트가 생기면 지운다</summary>
        static readonly string[] GrayBoxStillVisible = { };   // 2026-12-16: 2층 집·뒷마당 아트를 넣어 비움

        static void HideGrayBox()
        {
            var obstacles = GameObject.Find("Obstacles");
            if (obstacles != null)
                foreach (var r in obstacles.GetComponentsInChildren<MeshRenderer>(true))
                {
                    bool keep = false;
                    foreach (var prefix in GrayBoxStillVisible)
                        keep |= r.gameObject.name.StartsWith(prefix);
                    if (!keep)
                        r.enabled = false;
                }
            var ground = GameObject.Find("Ground");
            if (ground != null && ground.TryGetComponent<MeshRenderer>(out var gr))
                gr.enabled = false;
            foreach (var d in Object.FindObjectsByType<GroundDecal>(FindObjectsInactive.Include))
                d.enabled = false;   // Start가 돌지 않아 색 판을 만들지 않는다
        }

        /// <summary>아트의 Solid_ 충돌체까지 넣어 NavMesh를 다시 굽는다 (보이는 메시는 무시하고 충돌체만 본다)</summary>
        static void RebakeMissionNavMesh(string scenePath)
        {
            var surface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (surface == null)
                return;
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            string navPath = Path.ChangeExtension(scenePath, null) + "_NavMesh.asset";
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);
            EditorUtility.SetDirty(surface);
        }

        /// <summary>하얼빈역 10월 아침: 회색 상자 조명 + 옅은 아침 안개</summary>
        static void SetDressedMorningLighting()
        {
            SetMorningLighting();
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.74f, 0.78f);
            RenderSettings.fogDensity = 0.005f;
        }

        /// <summary>아트가 들어간 뒤의 밤: 회색 상자 때보다 조금 더 어둡게, 강 안개</summary>
        static void SetDressedNightLighting()
        {
            // 등불(점광원)을 잘못 집지 않도록 방향광만 찾는다
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type != LightType.Directional)
                    continue;
                l.color = new Color(0.65f, 0.75f, 1f);
                l.intensity = 0.5f;
                l.shadows = LightShadows.Soft;
                l.transform.rotation = Quaternion.Euler(55f, -30f, 0f);   // 남쪽 하늘의 달 → 그림자는 북쪽
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.24f, 0.27f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.10f, 0.12f, 0.18f);
            RenderSettings.fogDensity = 0.007f;
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.04f, 0.05f, 0.09f);
            }
        }
    }
}
