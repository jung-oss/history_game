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
    /// 실제 지리대로 북쪽(+Z, 화면 위) 안동 → 남쪽(−Z, 화면 아래) 신의주로 진행한다. (2026-12-15 A안)
    /// 구간 1  z  12 ~  60 : 안동 구시가 — 이륭양행(안전 구역), 거리의 순사·밀정, 서쪽 일본 신시가 제방, 동쪽 해관 창고
    /// 구간 2  z -10 ~  10 : 압록강 — 서쪽 철교(검문소·헌병) / 동쪽 언 강(뱃사공 썰매와 함께)
    /// 구간 3  z -60 ~ -12 : 신의주 — 집들, 화물 열차, 신의주역, 연락원, 밀정·헌병
    ///
    /// 아트(Blender)는 "5단계b - 안동 1920 아트 입히기" 메뉴가 이 회색 상자 위에 얹는다.
    /// 회색 상자 이름을 바꾸면 SandboxBuilder.MissionArt.cs의 이름 목록도 같이 바꾼다.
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
                    Edit(director, so =>
                    {
                        so.FindProperty("historyNote").objectReferenceValue = note;
                        // 안동(북) → 신의주(남): 강 남쪽 둑을 넘으면 건넌 것
                        so.FindProperty("riverCrossedZ").floatValue = -12f;
                        so.FindProperty("crossTowardSouth").boolValue = true;
                    });
                    SetNightLighting();
                    // ③ 요청(12-16): 영웅·적 캡슐에 3D 모델·동작 붙이기
                    HistoryGame.EditorTools.CharacterAnimationSetup.ApplyToOpenScene();
                    // 건물 가림 처리 1단계 B: 인물 테두리 색 (모델이 붙은 뒤에)
                    AttachOutlinesToOpenScene();
                },
                folder: MissionFolder,
                groundScale: new Vector3(10f, 1f, 12f)); // 100m × 120m
        }

        // ───────── NavMesh 굽기 전: 벽·건물·강 ─────────

        static void BuildMissionObstacles(Transform o)
        {
            // ── 구간 1: 이륭양행 (남쪽 벽 가운데가 출입구, 강 쪽을 본다) ──
            // 북쪽 벽 가운데 뒷문(폭 1.6m) → 뒷마당 (2026-12-16)
            Block(o, "Iryung_North_L", -4.4f, 52f, 7.2f, 0.5f, 3f);
            Block(o, "Iryung_North_R", 4.4f, 52f, 7.2f, 0.5f, 3f);
            Block(o, "Iryung_West", -8f, 46f, 0.5f, 12f, 3f);
            Block(o, "Iryung_East", 8f, 46f, 0.5f, 12f, 3f);
            Block(o, "Iryung_South_L", -4.5f, 40f, 7f, 0.5f, 3f);
            Block(o, "Iryung_South_R", 4.5f, 40f, 7f, 0.5f, 3f);
            Block(o, "Iryung_Office_Wall", 2.5f, 46f, 0.5f, 6f, 3f);   // 사무실 칸막이
            Block(o, "Iryung_Desk", -4f, 49f, 2f, 1f, 0.8f);
            // 뒷마당(경비견)과 좌우의 들어가는 2층 집 2채 — SandboxBuilder.AndongHouses.cs
            BuildIryungYard(o);
            BuildAndongHouses(o);

            // 안동 거리의 짐 (아트: 원목 묶음·포대·궤짝)
            Block(o, "Andong_Crate_1", -6f, 30f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_2", 7f, 27f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_3", -17f, 17f, 1.5f, 1.5f, 1.5f);
            Block(o, "Andong_Crate_4", 19f, 23f, 1.5f, 1.5f, 1.5f);
            // 서쪽: 일본 신시가를 둘러싼 제방 (구시가와의 경계, 搜狐 안동 지도 자료). 오를 수 없는 높이로 시야를 막는다
            Block(o, "Andong_Embankment", -32f, 39f, 8f, 38f, 2.5f);
            // 동쪽: 해관 검화방(화물 검사소) 창고 (1914년 안동 해관 지도)
            Block(o, "Andong_Customs_Shed", 31f, 32f, 6f, 12f, 3.5f);

            // ── 구간 2: 압록강 ──
            // 걸을 수 없는 물길·얇은 얼음 (철교와 단단히 언 곳만 남긴다)
            NotWalkable(o, "River_West", -50f, BridgeXMin);
            NotWalkable(o, "River_Middle", BridgeXMax, IceXMin);
            NotWalkable(o, "River_East", IceXMax, 50f);

            // 철교 난간
            Block(o, "Bridge_Rail_W", BridgeXMin - 0.15f, 0f, 0.3f, RiverZMax - RiverZMin, 1f);
            Block(o, "Bridge_Rail_E", BridgeXMax + 0.15f, 0f, 0.3f, RiverZMax - RiverZMin, 1f);

            // 검문소 초소 (Checkpoint는 굽기 뒤에 붙인다). 안동 쪽 다리 머리
            Block(o, "Checkpoint_Booth", -14.5f, 12.5f, 2f, 2f, 2.2f);

            // ── 구간 3: 신의주 ──
            Block(o, "Sinuiju_House_1", -24f, -22f, 8f, 6f, 3f);
            Block(o, "Sinuiju_House_2", -1f, -24f, 6f, 6f, 3f);
            Block(o, "Sinuiju_House_3", 21f, -22f, 8f, 6f, 3f);
            Block(o, "Sinuiju_House_4", -14f, -36f, 6f, 8f, 3f);
            Block(o, "Sinuiju_House_5", 12f, -36f, 8f, 6f, 3f);
            Block(o, "Freight_Car_1", -20f, -53f, 12f, 3f, 3f);
            Block(o, "Freight_Car_2", -5f, -53f, 12f, 3f, 3f);
            Block(o, "Freight_Car_3", 10f, -53f, 12f, 3f, 3f);
            Block(o, "Station_Crate", 4f, -44f, 1.5f, 1.5f, 1.5f);
            // 맵 남쪽 끝: 신의주역 (1911년 3층 유럽식 역사, 위층 철도호텔). 아트는 이 뒤로 크게 선다
            Block(o, "Sinuiju_Station", -5f, -58.5f, 34f, 3f, 4f);
        }

        // ───────── NavMesh 굽기 뒤: 영웅·적·구역·표시 ─────────

        static void BuildMissionActors(Ctx ctx)
        {
            var k = LoadKit();
            var zones = new GameObject("Zones").transform;
            var labels = new GameObject("Labels").transform;

            // ── 영웅 (변장 요원 = 1P, 침투 요원 = 2P), 뱃사공 (2P 협력자, 겨울이라 썰매꾼) ──
            var units = new GameObject("Units").transform;
            CreateHeroes(ctx, k, units, 0, new Vector3(-3f, 1f, 47f), 1, new Vector3(0.5f, 1f, 47f), true);

            var boatman = CreateUnit("Ally_Boatman", "뱃사공", 1, new Vector3(13f, 1f, 16f), ctx.UnitLayer, units);
            boatman.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            boatman.AddComponent<IceGuide>();

            // ── 구역 ──
            Zone<SafeZone>(zones, "SafeZone_Iryung", new Vector3(0f, 0f, 46f), new Vector3(15f, 3f, 11.5f));
            Zone<IceZone>(zones, "IceZone_Yalu", new Vector3((IceXMin + IceXMax) * 0.5f, 0f, 0f),
                new Vector3(IceXMax - IceXMin, 3f, RiverZMax - RiverZMin));
            // 그림자 구역: 아트에서는 원목 더미·제방·창고 그늘이 그 자리를 덮는다
            CreateShadow("Shadow_Andong_E", new Vector3(13f, 0f, 30f), new Vector3(6f, 3f, 5f));
            CreateShadow("Shadow_Andong_N", new Vector3(-8f, 0f, 16f), new Vector3(6f, 3f, 4f));
            CreateShadow("Shadow_RiverBank", new Vector3(11f, 0f, 13f), new Vector3(8f, 3f, 3f));
            CreateShadow("Shadow_Sinuiju_W", new Vector3(-6f, 0f, -32f), new Vector3(5f, 3f, 5f));
            CreateShadow("Shadow_Station", new Vector3(20f, 0f, -46f), new Vector3(6f, 3f, 4f));

            // ── 강물·다리 바닥 표시 (충돌체 없음. 아트를 입히면 꺼진다) ──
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
            docs.transform.position = new Vector3(5f, 0.6f, 49f);
            docs.transform.localScale = new Vector3(0.6f, 0.2f, 0.45f);
            docs.AddComponent<DocumentsPickup>();
            Label(docs.transform, "기밀문서", 1.2f, new Color(1f, 0.95f, 0.5f));

            // 역사 장치 자리 (결정 기록 12-18) — SandboxBuilder.Spycraft.cs
            //   이륭양행 사무실 책상의 격자판, 신의주 접선(후보 둘·다시 나타날 자리), 암구호 엿듣기 단서.
            //   옛 Contact(가까이 오면 저절로 받음)는 두지 않는다 — 남기면 암구호 없이도 성공한다(② 12-18)
            BuildAndongSpycraft(labels);

            // 조지 L. 쇼 (이륭양행 주인, NPC 자리 표지 — ③의 모델 붙이기가 이름으로 찾음, 12-18).
            //   사무실 책상 뒤에 선다 [창작 배치]. 충돌 없음, 규칙 없음
            NpcMarker(labels, "NPC_Shaw", new Vector3(-4f, 1f, 50.4f), 180f, "조지 L. 쇼 (이륭양행)");

            // 배경음·경보 음악 (④, 곡 파일은 아직 없음 — MissionMusic의 calm·alarm 칸에 넣는다)
            new GameObject("MissionMusic").AddComponent<HistoryGame.Missions.MissionMusic>();

            // ── 맵 물체: 은닉처, 돌무더기 (특수기술·아이템 문서 5-4) ──
            var props = new GameObject("Props").transform;
            // 은닉처: 철교 검문 직전, 문서를 숨겨 몸을 가볍게 하거나 동료에게 넘길 자리
            CreateProp<Stash>(props, "Stash_Andong", new Vector3(-20f, 0.3f, 14f), new Vector3(1.2f, 0.6f, 0.8f),
                new Color(0.45f, 0.32f, 0.2f), PrimitiveType.Cube);
            // 돌무더기: 돌멩이를 다시 채운다
            CreateProp<RockPile>(props, "RockPile_Andong", new Vector3(2f, 0.2f, 24f), new Vector3(1.4f, 0.4f, 1.4f),
                new Color(0.5f, 0.5f, 0.52f), PrimitiveType.Sphere);
            CreateProp<RockPile>(props, "RockPile_Sinuiju", new Vector3(8f, 0.2f, -17f), new Vector3(1.4f, 0.4f, 1.4f),
                new Color(0.5f, 0.5f, 0.52f), PrimitiveType.Sphere);

            // ── 적 ──
            var enemies = new GameObject("Enemies").transform;

            // 구간 1: 거리를 도는 순사, 길목을 지켜보는 밀정
            var routeStreet = CreateRoute("Route_AndongStreet", enemies,
                new Vector3(-22f, 0f, 34f), new Vector3(22f, 0f, 34f),
                new Vector3(22f, 0f, 20f), new Vector3(-22f, 0f, 20f));
            CreateEnemy("Constable_Andong", new Vector3(-22f, 1f, 34f), 90f, k.Constable, routeStreet, ctx, enemies);
            CreateEnemy("Spy_Andong", new Vector3(-16f, 1f, 28f), 90f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);

            // 구간 2: 철교 검문소 헌병 둘(안동 쪽을 본다), 강 건너 둑을 도는 순사
            var mpGate = CreateEnemy("MP_CheckpointGate", new Vector3(-12.5f, 1f, 15f), 0f, k.MilitaryPolice, null, ctx, enemies);
            var mpBridge = CreateEnemy("MP_OnBridge", new Vector3(-10f, 1f, 7f), 0f, k.MilitaryPolice, null, ctx, enemies);
            var routeBank = CreateRoute("Route_SinuijuBank", enemies, new Vector3(3f, 0f, -14f), new Vector3(22f, 0f, -14f));
            CreateEnemy("Constable_Bank", new Vector3(3f, 1f, -14f), 90f, k.Constable, routeBank, ctx, enemies);

            var booth = GameObject.Find("Checkpoint_Booth");
            var checkpoint = booth.AddComponent<Checkpoint>();
            Edit(checkpoint, so =>
            {
                so.FindProperty("displayName").stringValue = "압록강 철교 검문소";
                // 검문 구역 = 철교 입구부터 다리 위 5m. 초소 앞(통행증 보여 주는 곳)은 구역 밖이다
                so.FindProperty("zoneCenter").vector3Value = new Vector3((BridgeXMin + BridgeXMax) * 0.5f, 0f, 7.5f);
                so.FindProperty("zoneSize").vector3Value = new Vector3(BridgeXMax - BridgeXMin + 0.5f, 3f, 6f);
                var guards = so.FindProperty("guards");
                guards.arraySize = 2;
                guards.GetArrayElementAtIndex(0).objectReferenceValue = mpGate.GetComponent<EnemyController>();
                guards.GetArrayElementAtIndex(1).objectReferenceValue = mpBridge.GetComponent<EnemyController>();
            });

            // 구간 3: 거리 순사, 연락원 근처 밀정, 역 헌병
            var routeSinuiju = CreateRoute("Route_SinuijuStreet", enemies, new Vector3(-26f, 0f, -30f), new Vector3(26f, 0f, -30f));
            CreateEnemy("Constable_Sinuiju", new Vector3(-26f, 1f, -30f), 90f, k.Constable, routeSinuiju, ctx, enemies);
            CreateEnemy("Spy_Station", new Vector3(8f, 1f, -45f), 270f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);
            CreateEnemy("MP_Station", new Vector3(-22f, 1f, -45f), 90f, k.MilitaryPolice, null, ctx, enemies);

            // 2층 집 순사(1~2명씩, 무작위)·뒷마당 경비견·아이템 자리
            BuildAndongHouseActors(ctx, k, enemies, props, labels);

            // ── 장소 이름표 ──
            PlaceLabel(labels, "이륭양행 (안전 구역)", new Vector3(0f, 0f, 53.5f), 3.5f);
            PlaceLabel(labels, "안동 구시가", new Vector3(0f, 0f, 26f), 0.5f);
            PlaceLabel(labels, "일본 신시가 제방", new Vector3(-32f, 0f, 19f), 3f);
            PlaceLabel(labels, "해관 창고", new Vector3(31f, 0f, 25.5f), 3.5f);
            PlaceLabel(labels, "압록강 철교 · 검문소", new Vector3(-10f, 0f, 15.5f), 3f);
            PlaceLabel(labels, "인도 · 철길 · 인도", new Vector3(-10f, 0f, -3f), 0.5f);
            PlaceLabel(labels, "언 강 (뱃사공 썰매와 함께 건너기)", new Vector3(11f, 0f, 11f), 1f);
            PlaceLabel(labels, "압록강", new Vector3(-30f, 0f, 0f), 0.5f);
            PlaceLabel(labels, "신의주", new Vector3(0f, 0f, -16f), 0.5f);
            PlaceLabel(labels, "화물 열차 · 신의주역", new Vector3(-5f, 0f, -50f), 3.5f);

            // 카메라는 남→북을 본다. 시작은 북쪽 안동(이륭양행 앞). 한 화면 방식 거리 35m
            // 위쪽 한계는 뒷마당(z 58)까지 보이게 52
            SetupCamera(ctx, new Vector3(0f, 22f, 26f), new Vector2(-48f, -80f), new Vector2(48f, 52f), 35f);
        }

        // ───────── 도우미 ─────────

        static GameObject Block(Transform parent, string name, float x, float z, float sizeX, float sizeZ, float height)
        {
            return CreateBlock(name, new Vector3(x, height * 0.5f, z), new Vector3(sizeX, height, sizeZ), parent);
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

        /// <summary>바닥에 놓인 작은 맵 물체 (충돌체 없음, 굽기 뒤에 놓는다)</summary>
        static T CreateProp<T>(Transform parent, string name, Vector3 position, Vector3 scale, Color color, PrimitiveType shape)
            where T : Component
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
                renderer.sharedMaterial = new Material(shader) { color = color };
            if (typeof(T) == typeof(RockPile))
                Label(go.transform, "돌무더기", 0.8f, new Color(0.8f, 0.8f, 0.8f));
            return go.AddComponent<T>();
        }

        /// <summary>NPC 자리 표지: 충돌 없는 캡슐 + 이름표. ③의 ApplyToOpenScene이 이름으로 모델을 붙인다</summary>
        static GameObject NpcMarker(Transform parent, string name, Vector3 position, float yaw, string label)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Label(go.transform, label, 1.6f, new Color(0.85f, 0.85f, 0.85f));
            return go;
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

        /// <summary>한겨울 밤 분위기: 푸르고 어두운 빛. 달빛은 남쪽 하늘에서 비춰 그림자가 북쪽으로 진다(맵 공통 규칙 1-1)</summary>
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
