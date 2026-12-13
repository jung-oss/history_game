using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Missions;
using HistoryGame.Units;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 5단계: MVP 미션 맵 "남은 문서를 옮겨라 (1920년 1월)" 회색 상자 자동 생성.
    ///
    /// 남쪽(아래) → 북쪽(위)으로 진행한다. (실제 지도 방향과는 다르게, 카메라 앞쪽으로 나아가도록 배치)
    /// 구간 1  z -60 ~ -12 : 안동 — 이륭양행 건물(안전 구역), 거리의 순사·밀정
    /// 구간 2  z -10 ~  10 : 압록강 — 서쪽 철교(검문소·헌병) / 동쪽 언 강(뱃사공과 함께)
    /// 구간 3  z  12 ~  60 : 신의주 — 집들, 화물 열차, 연락원, 밀정·헌병
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string MissionFolder = "Assets/_Project/Scenes/Missions";

        // 강과 건널 길 (x 범위)
        const float RiverZMin = -10f, RiverZMax = 10f;
        // 철교: 1911년 재래교처럼 가운데 단선 철길, 양쪽에 걸어 다니는 인도 (한국민족문화대백과사전 「압록강철교」)
        const float BridgeXMin = -13f, BridgeXMax = -7f;
        const float TrackXMin = -11.2f, TrackXMax = -8.8f;
        const float IceXMin = 6f, IceXMax = 16f;

        [MenuItem("HistoryGame/5단계 - 미션 맵 만들기 (안동 1920)")]
        public static void BuildMissionAndong1920()
        {
            BuildScene("Mission_Andong1920", BuildMissionObstacles, BuildMissionActors,
                finish: ctx =>
                {
                    AddCoopSession(ctx);
                    var director = new GameObject("MissionDirector").AddComponent<MissionDirector>();
                    var note = LoadAndong1920Note();
                    Edit(director, so => so.FindProperty("historyNote").objectReferenceValue = note);
                    SetNightLighting();
                },
                folder: MissionFolder,
                groundScale: new Vector3(10f, 1f, 12f)); // 100m × 120m
        }

        // ───────── NavMesh 굽기 전: 벽·건물·강 ─────────

        static void BuildMissionObstacles(Transform o)
        {
            // ── 구간 1: 이륭양행 (북쪽 벽 가운데가 출입구) ──
            Block(o, "Iryung_South", 0f, -52f, 16f, 0.5f, 3f);
            Block(o, "Iryung_West", -8f, -46f, 0.5f, 12f, 3f);
            Block(o, "Iryung_East", 8f, -46f, 0.5f, 12f, 3f);
            Block(o, "Iryung_North_L", -4.5f, -40f, 7f, 0.5f, 3f);
            Block(o, "Iryung_North_R", 4.5f, -40f, 7f, 0.5f, 3f);
            Block(o, "Iryung_Office_Wall", 2.5f, -46f, 0.5f, 6f, 3f);   // 사무실 칸막이
            Block(o, "Iryung_Desk", -4f, -49f, 2f, 1f, 0.8f);

            // 안동 거리의 상자·담
            Block(o, "Andong_Crate_1", -6f, -30f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_2", 7f, -27f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_3", -17f, -17f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_4", 19f, -23f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Wall_W", -28f, -30f, 1f, 14f, 2.5f);
            Block(o, "Andong_Wall_E", 28f, -32f, 1f, 12f, 2.5f);

            // ── 구간 2: 압록강 ──
            // 걸을 수 없는 강물 (철교와 언 강만 남긴다)
            NotWalkable(o, "River_West", -50f, BridgeXMin);
            NotWalkable(o, "River_Middle", BridgeXMax, IceXMin);
            NotWalkable(o, "River_East", IceXMax, 50f);

            // 철교 난간
            Block(o, "Bridge_Rail_W", BridgeXMin - 0.15f, 0f, 0.3f, RiverZMax - RiverZMin, 1f);
            Block(o, "Bridge_Rail_E", BridgeXMax + 0.15f, 0f, 0.3f, RiverZMax - RiverZMin, 1f);

            // 검문소 초소 (Checkpoint는 굽기 뒤에 붙인다)
            Block(o, "Checkpoint_Booth", -14.5f, -12.5f, 2f, 2f, 2.2f);

            // ── 구간 3: 신의주 ──
            Block(o, "Sinuiju_House_1", -24f, 22f, 8f, 6f, 3f);
            Block(o, "Sinuiju_House_2", -1f, 24f, 6f, 6f, 3f);
            Block(o, "Sinuiju_House_3", 21f, 22f, 8f, 6f, 3f);
            Block(o, "Sinuiju_House_4", -14f, 36f, 6f, 8f, 3f);
            Block(o, "Sinuiju_House_5", 12f, 36f, 8f, 6f, 3f);
            Block(o, "Freight_Car_1", -20f, 53f, 12f, 3f, 3f);
            Block(o, "Freight_Car_2", -5f, 53f, 12f, 3f, 3f);
            Block(o, "Freight_Car_3", 10f, 53f, 12f, 3f, 3f);
            Block(o, "Station_Crate", 4f, 44f, 1.5f, 1.5f, 1.5f);
        }

        // ───────── NavMesh 굽기 뒤: 영웅·적·구역·표시 ─────────

        static void BuildMissionActors(Ctx ctx)
        {
            var k = LoadKit();
            var zones = new GameObject("Zones").transform;
            var labels = new GameObject("Labels").transform;

            // ── 영웅 (변장 요원 = 1P, 침투 요원 = 2P), 뱃사공 (2P 협력자) ──
            var units = new GameObject("Units").transform;
            CreateHeroes(ctx, k, units, 0, new Vector3(-3f, 1f, -47f), 1, new Vector3(0.5f, 1f, -47f), true);

            var boatman = CreateUnit("Ally_Boatman", "뱃사공", 1, new Vector3(13f, 1f, -16f), ctx.UnitLayer, units);
            boatman.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            boatman.AddComponent<IceGuide>();

            // ── 구역 ──
            Zone<SafeZone>(zones, "SafeZone_Iryung", new Vector3(0f, 0f, -46f), new Vector3(15f, 3f, 11.5f));
            Zone<IceZone>(zones, "IceZone_Yalu", new Vector3((IceXMin + IceXMax) * 0.5f, 0f, 0f),
                new Vector3(IceXMax - IceXMin, 3f, RiverZMax - RiverZMin));
            CreateShadow("Shadow_Andong_E", new Vector3(13f, 0f, -30f), new Vector3(6f, 3f, 5f));
            CreateShadow("Shadow_Andong_N", new Vector3(-8f, 0f, -16f), new Vector3(6f, 3f, 4f));
            CreateShadow("Shadow_RiverBank", new Vector3(11f, 0f, -13f), new Vector3(8f, 3f, 3f));
            CreateShadow("Shadow_Sinuiju_W", new Vector3(-6f, 0f, 32f), new Vector3(5f, 3f, 5f));
            CreateShadow("Shadow_Station", new Vector3(20f, 0f, 46f), new Vector3(6f, 3f, 4f));

            // ── 강물·다리 바닥 표시 (충돌체 없음) ──
            Decal(zones, "Water_W", (-50f + BridgeXMin) * 0.5f, BridgeXMin + 50f, new Color(0.1f, 0.2f, 0.35f, 0.9f));
            Decal(zones, "Water_M", (BridgeXMax + IceXMin) * 0.5f, IceXMin - BridgeXMax, new Color(0.1f, 0.2f, 0.35f, 0.9f));
            Decal(zones, "Water_E", (IceXMax + 50f) * 0.5f, 50f - IceXMax, new Color(0.1f, 0.2f, 0.35f, 0.9f));
            Decal(zones, "Bridge_Deck", (BridgeXMin + BridgeXMax) * 0.5f, BridgeXMax - BridgeXMin, new Color(0.35f, 0.25f, 0.18f, 0.95f));
            // 가운데 철길 (침목 색) 과 레일 두 줄. 양쪽 밝은 판은 인도
            Decal(zones, "Bridge_Track", (TrackXMin + TrackXMax) * 0.5f, TrackXMax - TrackXMin, new Color(0.2f, 0.15f, 0.12f, 0.95f), 0.03f);
            Decal(zones, "Bridge_Rail_L", TrackXMin + 0.6f, 0.12f, new Color(0.6f, 0.6f, 0.62f, 1f), 0.04f);
            Decal(zones, "Bridge_Rail_R", TrackXMax - 0.6f, 0.12f, new Color(0.6f, 0.6f, 0.62f, 1f), 0.04f);

            // ── 기밀문서와 연락원 ──
            var docs = GameObject.CreatePrimitive(PrimitiveType.Cube);
            docs.name = "Documents";
            Object.DestroyImmediate(docs.GetComponent<Collider>());
            docs.transform.position = new Vector3(5f, 0.6f, -49f);
            docs.transform.localScale = new Vector3(0.6f, 0.2f, 0.45f);
            docs.AddComponent<DocumentsPickup>();
            Label(docs.transform, "기밀문서", 1.2f, new Color(1f, 0.95f, 0.5f));

            var contact = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            contact.name = "Contact";
            Object.DestroyImmediate(contact.GetComponent<Collider>());
            contact.transform.position = new Vector3(0f, 1f, 47f);
            contact.AddComponent<Contact>();
            Label(contact.transform, "연락원", 1.6f, new Color(0.6f, 1f, 0.6f));

            // ── 적 ──
            var enemies = new GameObject("Enemies").transform;

            // 구간 1: 거리를 도는 순사, 길목을 지켜보는 밀정
            var routeStreet = CreateRoute("Route_AndongStreet", enemies,
                new Vector3(-22f, 0f, -34f), new Vector3(22f, 0f, -34f),
                new Vector3(22f, 0f, -20f), new Vector3(-22f, 0f, -20f));
            CreateEnemy("Constable_Andong", new Vector3(-22f, 1f, -34f), 90f, k.Constable, routeStreet, ctx, enemies);
            CreateEnemy("Spy_Andong", new Vector3(-16f, 1f, -28f), 90f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);

            // 구간 2: 철교 검문소 헌병 둘, 강 건너 둑을 도는 순사
            var mpGate = CreateEnemy("MP_CheckpointGate", new Vector3(-12.5f, 1f, -15f), 180f, k.MilitaryPolice, null, ctx, enemies);
            var mpBridge = CreateEnemy("MP_OnBridge", new Vector3(-10f, 1f, -7f), 180f, k.MilitaryPolice, null, ctx, enemies);
            var routeBank = CreateRoute("Route_SinuijuBank", enemies, new Vector3(3f, 0f, 14f), new Vector3(22f, 0f, 14f));
            CreateEnemy("Constable_Bank", new Vector3(3f, 1f, 14f), 90f, k.Constable, routeBank, ctx, enemies);

            var booth = GameObject.Find("Checkpoint_Booth");
            var checkpoint = booth.AddComponent<Checkpoint>();
            Edit(checkpoint, so =>
            {
                so.FindProperty("displayName").stringValue = "압록강 철교 검문소";
                // 검문 구역 = 철교 입구부터 다리 위 5m. 초소 앞(통행증 보여 주는 곳)은 구역 밖이다
                so.FindProperty("zoneCenter").vector3Value = new Vector3((BridgeXMin + BridgeXMax) * 0.5f, 0f, -7.5f);
                so.FindProperty("zoneSize").vector3Value = new Vector3(BridgeXMax - BridgeXMin + 0.5f, 3f, 6f);
                var guards = so.FindProperty("guards");
                guards.arraySize = 2;
                guards.GetArrayElementAtIndex(0).objectReferenceValue = mpGate.GetComponent<EnemyController>();
                guards.GetArrayElementAtIndex(1).objectReferenceValue = mpBridge.GetComponent<EnemyController>();
            });

            // 구간 3: 거리 순사, 연락원 근처 밀정, 역 헌병
            var routeSinuiju = CreateRoute("Route_SinuijuStreet", enemies, new Vector3(-26f, 0f, 30f), new Vector3(26f, 0f, 30f));
            CreateEnemy("Constable_Sinuiju", new Vector3(-26f, 1f, 30f), 90f, k.Constable, routeSinuiju, ctx, enemies);
            CreateEnemy("Spy_Station", new Vector3(8f, 1f, 45f), 270f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);
            CreateEnemy("MP_Station", new Vector3(-22f, 1f, 45f), 90f, k.MilitaryPolice, null, ctx, enemies);

            // ── 장소 이름표 ──
            PlaceLabel(labels, "이륭양행 (안전 구역)", new Vector3(0f, 0f, -38.5f), 3.5f);
            PlaceLabel(labels, "안동 거리", new Vector3(0f, 0f, -26f), 0.5f);
            PlaceLabel(labels, "압록강 철교 · 검문소", new Vector3(-10f, 0f, -15.5f), 3f);
            PlaceLabel(labels, "인도 · 철길 · 인도", new Vector3(-10f, 0f, 3f), 0.5f);
            PlaceLabel(labels, "언 강 (뱃사공과 함께 건너기)", new Vector3(11f, 0f, -11f), 1f);
            PlaceLabel(labels, "압록강", new Vector3(-30f, 0f, 0f), 0.5f);
            PlaceLabel(labels, "신의주", new Vector3(0f, 0f, 16f), 0.5f);
            PlaceLabel(labels, "화물 열차", new Vector3(-5f, 0f, 53f), 3.5f);

            // 한 화면 방식에서는 철교와 언 강으로 갈라져도 닿도록 35m
            SetupCamera(ctx, new Vector3(0f, 22f, -72f), new Vector2(-48f, -80f), new Vector2(48f, 45f), 35f);
        }

        // ───────── 도우미 ─────────

        static void Block(Transform parent, string name, float x, float z, float sizeX, float sizeZ, float height)
        {
            CreateBlock(name, new Vector3(x, height * 0.5f, z), new Vector3(sizeX, height, sizeZ), parent);
        }

        /// <summary>강물 구간: x 범위 전체를 걸을 수 없게 만든다 (NavMesh 굽기 전에 놓아야 함)</summary>
        static void NotWalkable(Transform parent, string name, float xMin, float xMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var volume = go.AddComponent<NavMeshModifierVolume>();
            volume.center = new Vector3((xMin + xMax) * 0.5f, 0f, (RiverZMin + RiverZMax) * 0.5f);
            volume.size = new Vector3(xMax - xMin, 6f, RiverZMax - RiverZMin);
            volume.area = 1; // Not Walkable
        }

        static void Zone<T>(Transform parent, string name, Vector3 position, Vector3 size) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var zone = go.AddComponent<T>();
            Edit(zone, so => so.FindProperty("size").vector3Value = size);
        }

        static void Decal(Transform parent, string name, float centerX, float width, Color color, float lift = 0.02f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(centerX, 0f, (RiverZMin + RiverZMax) * 0.5f);
            var decal = go.AddComponent<GroundDecal>();
            Edit(decal, so =>
            {
                so.FindProperty("size").vector2Value = new Vector2(width, RiverZMax - RiverZMin);
                so.FindProperty("color").colorValue = color;
                so.FindProperty("lift").floatValue = lift;
            });
        }

        static void Label(Transform parent, string text, float height, Color color)
        {
            var label = parent.gameObject.AddComponent<WorldLabel>();
            Edit(label, so =>
            {
                so.FindProperty("text").stringValue = text;
                so.FindProperty("height").floatValue = height;
                so.FindProperty("color").colorValue = color;
            });
        }

        static void PlaceLabel(Transform parent, string text, Vector3 position, float height)
        {
            var go = new GameObject($"Label_{text}");
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            Label(go.transform, text, height, new Color(1f, 1f, 1f, 0.8f));
        }

        /// <summary>한겨울 밤 분위기: 푸르고 어두운 빛 (회색 상자도 알아볼 수 있을 만큼만)</summary>
        static void SetNightLighting()
        {
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(0.65f, 0.75f, 1f);
                sun.intensity = 0.6f;
                sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.32f, 0.36f, 0.48f);
        }
    }
}
