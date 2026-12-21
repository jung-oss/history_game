using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Missions;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 하얼빈 미션 구간 3 "1909년 10월 26일 07:00~09:30, 하얼빈역" 회색 상자 (배치 시험용).
    /// 기준: 하얼빈 미션 설계 초안 5절 구간 3, 맵 디자인 기획서 2-3, 맵_제작_워크플로우_검증자료 2-3.
    ///
    /// 남(아래) → 북(위):
    ///   z -50 ~ -30  역 앞 광장 (시작, 마차)
    ///   z -30 ~ -18  역사 (서쪽 역 찻집 / 가운데 홀 = 러시아 철도 검문 / 동쪽 귀빈 대합실). 정면은 남쪽 광장을 본다
    ///   z -18 ~  -4  1번 플랫폼: 서쪽 일본인 환영객 구역(붉음) → 동쪽 의장대 줄 → 이토 특별열차
    ///   z  -4 ~   2  1번 선로 (특별열차)
    ///   z   2 ~  20  2번 선로 화물 열차, 화물 창고, 북쪽 탈출로
    ///
    /// 아직 없는 장치(안중근 호위 경로·시계·가와카미 지휘)는 표지와 이름표로만 둔다. 영웅은 윤서진·강태오가 소월·윤기상 대역.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string HarbinSceneName = "Mission_Harbin1909_Station";

        [MenuItem("HistoryGame/6단계 - 하얼빈역 회색 상자 (1909)")]
        public static void BuildHarbinStation1909()
        {
            BuildScene(HarbinSceneName, BuildHarbinObstacles, BuildHarbinActors,
                finish: ctx =>
                {
                    AddCoopSession(ctx);
                    SetMorningLighting();
                    // ③ 요청(12-16): 영웅·적 캡슐에 3D 모델·동작 붙이기
                    HistoryGame.EditorTools.CharacterAnimationSetup.ApplyToOpenScene();
                    // 건물 가림 처리 1단계 B: 인물 테두리 색 (모델이 붙은 뒤에)
                    AttachOutlinesToOpenScene();
                },
                folder: MissionFolder,
                groundScale: new Vector3(11f, 1f, 10f)); // 110m × 100m
        }

        // ───────── NavMesh 굽기 전 ─────────

        static void BuildHarbinObstacles(Transform o)
        {
            const float H = 6f; // 역사 벽 높이 (시야를 막는다)

            // ── 역사 (z -30 ~ -18) ──
            Block(o, "Station_West", -41.5f, -24f, 31f, 12f, H);   // 맵 서쪽 끝까지 막아 광장→플랫폼은 역사를 지나야 한다
            // 역 찻집: 남쪽 문(x -19), 북쪽 문(x -15, 플랫폼으로)
            Block(o, "Cafe_South_L", -23f, -29.75f, 6f, 0.5f, H);
            Block(o, "Cafe_South_R", -15f, -29.75f, 6f, 0.5f, H);
            Block(o, "Cafe_North_L", -21f, -18.25f, 10f, 0.5f, H);
            Block(o, "Cafe_North_R", -12.5f, -18.25f, 1f, 0.5f, H);
            Block(o, "Cafe_Counter", -24f, -23f, 1f, 4f, 1.1f);
            Block(o, "Station_MidWest", -8.5f, -24f, 7f, 12f, H);
            // 가운데 홀 (x -5 ~ 5)은 열어 둔다. 검문 초소만
            Block(o, "Checkpoint_Booth", -4f, -26f, 1.5f, 1.5f, 2.2f);
            Block(o, "Station_MidEast", 7.5f, -24f, 5f, 12f, H);
            Block(o, "VIP_Room", 17f, -24f, 14f, 12f, H);         // 귀빈 대합실 (지금 안중근의사기념관 자리)
            Block(o, "Station_East", 39.5f, -24f, 31f, 12f, H);

            // ── 1번 플랫폼 짐수레 ──
            Block(o, "Platform_Cart_1", -30f, -10f, 2f, 1f, 1.2f);
            Block(o, "Platform_Cart_2", -22f, -6.5f, 2f, 1f, 1.2f);
            Block(o, "Platform_Cart_3", 30f, -10f, 2f, 1f, 1.2f);
            // 환영객 구역 접수대 (일본 관할 검문을 붙이는 자리 — 통행증을 보여 주는 곳)
            Block(o, "Welcome_Desk", -17.5f, -12.5f, 1.2f, 0.8f, 1f);

            // ── 1번 선로: 이토 특별열차 (객차 4량 + 기관차). 2호차가 이토의 차 ──
            for (int i = 0; i < 4; i++)
                Block(o, $"Special_Car_{i + 1}", i * 12f, -1f, 11f, 2.8f, 3.5f);
            Block(o, "Special_Locomotive", 48f, -1f, 10f, 2.8f, 4f);

            // ── 2번 선로 화물 열차 (엄폐) ──
            Block(o, "Freight_W1", -40f, 6f, 12f, 3f, 3f);
            Block(o, "Freight_W2", -26f, 6f, 12f, 3f, 3f);
            Block(o, "Freight_E1", 20f, 6f, 12f, 3f, 3f);
            Block(o, "Freight_E2", 34f, 6f, 12f, 3f, 3f);

            // ── 화물 창고 (북쪽 가운데가 탈출로) ──
            Block(o, "Warehouse_W", -36f, 16f, 22f, 8f, 5f);
            Block(o, "Warehouse_E", 36f, 16f, 22f, 8f, 5f);

            // ── 역 앞 광장 둘레 러시아식 거리 ──
            Block(o, "Square_Bld_W", -47f, -42f, 16f, 16f, 7f);
            Block(o, "Square_Bld_E", 47f, -42f, 16f, 16f, 7f);
            Block(o, "Carriage_1", -16f, -40f, 2f, 4f, 2f);
            Block(o, "Carriage_2", 15f, -43f, 2f, 4f, 2f);
        }

        // ───────── NavMesh 굽기 뒤 ─────────

        static void BuildHarbinActors(Ctx ctx)
        {
            var k = LoadKit();
            var hk = LoadHarbinEnemies();
            var zones = new GameObject("Zones").transform;
            var labels = new GameObject("Labels").transform;
            var markers = new GameObject("Markers").transform;

            // ── 영웅 (대역): 1P 소월 자리 = 윤서진, 2P 윤기상 자리 = 강태오 ──
            var units = new GameObject("Units").transform;
            CreateHeroes(ctx, k, units, 0, new Vector3(-3f, 1f, -44f), 1, new Vector3(0.5f, 1f, -44f), true);
            // 한인 마부 (협력자 [창작], 역 앞 광장의 마차 곁 — NPC 자리 표지, 12-18 ③ 요청). 협력 규칙은 아직 없음
            NpcMarker(units, "Ally_Coachman", new Vector3(-9f, 1f, -45f), 90f, "한인 마부 (협력자)");

            // 배경음·경보 음악 (④, 곡 파일은 아직 없음 — MissionMusic의 calm·alarm 칸에 넣는다)
            new GameObject("MissionMusic").AddComponent<HistoryGame.Missions.MissionMusic>();

            // ── 그림자 구역 (아침 해는 남동쪽 → 그늘은 북서쪽) ──
            CreateShadow("Shadow_Freight_W", new Vector3(-33f, 0f, 8.8f), new Vector3(20f, 3f, 2.5f));
            CreateShadow("Shadow_Freight_E", new Vector3(27f, 0f, 8.8f), new Vector3(20f, 3f, 2.5f));
            CreateShadow("Shadow_StationEaves_W", new Vector3(-36f, 0f, -16.5f), new Vector3(20f, 3f, 2.5f));
            CreateShadow("Shadow_Carriage", new Vector3(-17f, 0f, -36.5f), new Vector3(4f, 3f, 3f));

            // ── 바닥 표시: 플랫폼, 선로, 관할 ──
            DecalAt(zones, "Platform_Floor", new Vector3(0f, 0f, -11f), new Vector2(100f, 14f), new Color(0.55f, 0.52f, 0.48f, 0.6f));
            DecalAt(zones, "Track_1", new Vector3(0f, 0f, -1f), new Vector2(110f, 3f), new Color(0.25f, 0.2f, 0.17f, 0.9f), 0.03f);
            DecalAt(zones, "Track_2", new Vector3(0f, 0f, 6f), new Vector2(110f, 3f), new Color(0.25f, 0.2f, 0.17f, 0.9f), 0.03f);
            DecalAt(zones, "Square_Floor", new Vector3(0f, 0f, -40f), new Vector2(64f, 20f), new Color(0.6f, 0.58f, 0.5f, 0.5f));

            // ── 안중근의 길 (호위 장치가 생기기 전까지 표지로만) [사실] 찻집 → 환영객 구역 → 의장대 뒤 ──
            var path = new[]
            {
                (new Vector3(-19f, 0f, -24f), "안중근 경로 1 · 07:00 역 찻집"),
                (new Vector3(-15f, 0f, -16.5f), "경로 2 · 찻집 북문"),
                (new Vector3(-9f, 0f, -11f), "경로 3 · 일본인 환영객 구역"),
                (new Vector3(4f, 0f, -8f), "경로 4 · 09:30 의장대 뒤"),
            };
            foreach (var (pos, text) in path)
            {
                DecalAt(markers, $"Path_{text}", pos, new Vector2(1.2f, 1.2f), new Color(1f, 0.85f, 0.3f, 0.8f), 0.05f);
                PlaceLabel(labels, text, pos, 0.6f);
            }

            // ── 실존 인물 자리 (조작·제압 불가, 지금은 표지) ──
            NpcMarker(markers, "NPC_AnJunggeun", new Vector3(-19f, 1f, -24f), "안중근 (호위 대상)", new Color(0.9f, 0.9f, 0.6f));
            NpcMarker(markers, "NPC_Kawakami", new Vector3(-9f, 1f, -9f), "가와카미 총영사 (지휘형, 08:30부터)", new Color(1f, 0.6f, 0.6f));
            NpcMarker(markers, "NPC_ItoArrival", new Vector3(12f, 1f, -3.2f), "09:00 이토 하차 자리", new Color(0.8f, 0.8f, 0.8f));

            // ── 맵 물체 ──
            var props = new GameObject("Props").transform;
            CreateProp<Stash>(props, "Stash_Cafe", new Vector3(-24f, 0.3f, -20f), new Vector3(1.2f, 0.6f, 0.8f),
                new Color(0.45f, 0.32f, 0.2f), PrimitiveType.Cube);
            CreateProp<RockPile>(props, "RockPile_Yard", new Vector3(-10f, 0.2f, 12f), new Vector3(1.4f, 0.4f, 1.4f),
                new Color(0.5f, 0.5f, 0.52f), PrimitiveType.Sphere);

            // ── 적 ──
            var enemies = new GameObject("Enemies").transform;

            // 러시아 철도 관할 (푸름): 역 홀 검문 + 광장·플랫폼 순찰
            var gateW = CreateEnemy("RU_Gendarme_GateW", new Vector3(-3.5f, 1f, -16.5f), 180f, hk.gendarme, null, ctx, enemies);
            var gateE = CreateEnemy("RU_Gendarme_GateE", new Vector3(3.5f, 1f, -16.5f), 180f, hk.gendarme, null, ctx, enemies);
            var routeSquare = CreateRoute("Route_Square", enemies, new Vector3(-30f, 0f, -35f), new Vector3(30f, 0f, -35f));
            CreateEnemy("RU_Gendarme_Square", new Vector3(-30f, 1f, -35f), 90f, hk.gendarme, routeSquare, ctx, enemies);
            var routePlatform = CreateRoute("Route_Platform", enemies, new Vector3(-42f, 0f, -12.5f), new Vector3(42f, 0f, -12.5f));
            CreateEnemy("RU_Gendarme_Platform", new Vector3(-42f, 1f, -12.5f), 90f, hk.gendarme, routePlatform, ctx, enemies);

            // 의장대: 선로 쪽을 보고 서 있다(등은 플랫폼 쪽) — 안중근은 그 뒤에서 다가갔다 [사실]
            for (int i = 0; i < 7; i++)
                CreateEnemy($"RU_HonorGuard_{i + 1}", new Vector3(i * 3f, 1f, -5.5f), 0f, hk.honorGuard, null, ctx, enemies);
            // 이토 차 문 앞 등 맞댄 보초
            CreateEnemy("RU_Sentry_DoorW", new Vector3(11f, 1f, -3.4f), 270f, hk.gendarme, null, ctx, enemies);
            CreateEnemy("RU_Sentry_DoorE", new Vector3(13f, 1f, -3.4f), 90f, hk.gendarme, null, ctx, enemies);

            // 일본 관할 (붉음): 환영객 구역 경찰 둘 + 조선인 얼굴을 살피는 밀정 둘 [창작]
            var jpW = CreateEnemy("JP_ConsulPolice_W", new Vector3(-17.5f, 1f, -9f), 90f, hk.consulPolice, null, ctx, enemies);
            var jpE = CreateEnemy("JP_ConsulPolice_E", new Vector3(-0.5f, 1f, -13f), 270f, hk.consulPolice, null, ctx, enemies);
            CreateEnemy("JP_Spy_HallExit", new Vector3(-9f, 1f, -16f), 180f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);
            CreateEnemy("JP_Spy_Welcome", new Vector3(-20f, 1f, -13.5f), 90f, k.Spy, null, ctx, enemies)
                .transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);

            // ── 검문 ──
            var booth = GameObject.Find("Checkpoint_Booth");
            var hallCheck = booth.AddComponent<Checkpoint>();
            Edit(hallCheck, so =>
            {
                so.FindProperty("displayName").stringValue = "하얼빈역 홀 (러시아 철도)";
                so.FindProperty("jurisdiction").enumValueIndex = (int)Jurisdiction.RussianRailway;
                so.FindProperty("zoneCenter").vector3Value = new Vector3(0f, 0f, -19f);
                so.FindProperty("zoneSize").vector3Value = new Vector3(10f, 3f, 3f);
                var guards = so.FindProperty("guards");
                guards.arraySize = 2;
                guards.GetArrayElementAtIndex(0).objectReferenceValue = gateW.GetComponent<EnemyController>();
                guards.GetArrayElementAtIndex(1).objectReferenceValue = gateE.GetComponent<EnemyController>();
            });

            // 환영객 구역: 일본 경찰 관할. 접수대에 검문을 붙인다
            var welcome = GameObject.Find("Welcome_Desk");
            var welcomeCheck = welcome.AddComponent<Checkpoint>();
            Edit(welcomeCheck, so =>
            {
                so.FindProperty("displayName").stringValue = "일본인 환영객 구역";
                so.FindProperty("jurisdiction").enumValueIndex = (int)Jurisdiction.JapanesePolice;
                so.FindProperty("zoneCenter").vector3Value = new Vector3(-8f, 0f, -11f);
                so.FindProperty("zoneSize").vector3Value = new Vector3(12f, 3f, 6f);
                var guards = so.FindProperty("guards");
                guards.arraySize = 2;
                guards.GetArrayElementAtIndex(0).objectReferenceValue = jpW.GetComponent<EnemyController>();
                guards.GetArrayElementAtIndex(1).objectReferenceValue = jpE.GetComponent<EnemyController>();
            });

            // ── 장소 이름표 ──
            PlaceLabel(labels, "역 앞 광장", new Vector3(0f, 0f, -38f), 0.5f);
            PlaceLabel(labels, "하얼빈역 (러시아 철도 관할)", new Vector3(0f, 0f, -31f), 7f);
            PlaceLabel(labels, "역 찻집", new Vector3(-19f, 0f, -24f), 3.5f);
            PlaceLabel(labels, "귀빈 대합실", new Vector3(17f, 0f, -24f), 7f);
            PlaceLabel(labels, "1번 플랫폼", new Vector3(-36f, 0f, -14f), 0.5f);
            PlaceLabel(labels, "일본인 환영객 구역", new Vector3(-9f, 0f, -14.5f), 0.5f);
            PlaceLabel(labels, "의장대", new Vector3(9f, 0f, -7.5f), 0.5f);
            PlaceLabel(labels, "이토 특별열차 (2호차)", new Vector3(12f, 0f, -1f), 4.5f);
            PlaceLabel(labels, "화물 열차 · 화물 창고", new Vector3(-33f, 0f, 6f), 4f);
            PlaceLabel(labels, "탈출로 (북쪽)", new Vector3(0f, 0f, 18f), 0.5f);

            SetupCamera(ctx, new Vector3(0f, 22f, -62f), new Vector2(-48f, -75f), new Vector2(48f, 8f), 35f);
        }

        // ───────── 도우미 ─────────

        static (EnemyData gendarme, EnemyData honorGuard, EnemyData consulPolice) LoadHarbinEnemies()
        {
            var gendarme = LoadOrCreate<EnemyData>(EnemyDataFolder, "Enemy_RussianGendarme", d =>
            {
                d.displayName = "러시아 헌병";
                d.nearDistance = 7f;
                d.farDistance = 13f;
                d.viewAngle = 100f;
                d.nearDetectSeconds = 0.6f;
                d.farDetectSeconds = 2.2f;
                d.chaseSpeed = 4.8f;
            });
            var honorGuard = LoadOrCreate<EnemyData>(EnemyDataFolder, "Enemy_HonorGuard", d =>
            {
                d.displayName = "의장대";
                d.nearDistance = 4f;
                d.farDistance = 8f;
                d.viewAngle = 60f;        // 차렷 자세로 앞(선로)만 본다
                d.nearDetectSeconds = 1f;
                d.farDetectSeconds = 3f;
                d.turnSpeed = 90f;
            });
            var consulPolice = LoadOrCreate<EnemyData>(EnemyDataFolder, "Enemy_ConsulatePolice", d =>
            {
                d.displayName = "총영사관 경찰";
                d.nearDistance = 6f;
                d.farDistance = 12f;
                d.viewAngle = 95f;
            });
            return (gendarme, honorGuard, consulPolice);
        }

        static void DecalAt(Transform parent, string name, Vector3 center, Vector2 size, Color color, float lift = 0.02f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            var decal = go.AddComponent<GroundDecal>();
            Edit(decal, so =>
            {
                so.FindProperty("size").vector2Value = size;
                so.FindProperty("color").colorValue = color;
                so.FindProperty("lift").floatValue = lift;
            });
        }

        /// <summary>실존 인물 자리 표지: 충돌 없는 캡슐 + 이름표 (조작·제압 대상 아님)</summary>
        static void NpcMarker(Transform parent, string name, Vector3 position, string text, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
                go.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = color };
            Label(go.transform, text, 1.6f, color);
        }

        /// <summary>10월 아침: 남동쪽 낮은 해, 맑고 찬 빛. 그림자는 북서쪽으로</summary>
        static void SetMorningLighting()
        {
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type != LightType.Directional)
                    continue;
                l.color = new Color(1f, 0.93f, 0.82f);
                l.intensity = 1.1f;
                l.shadows = LightShadows.Soft;
                l.transform.rotation = Quaternion.Euler(30f, -35f, 0f);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.57f, 0.62f);
        }
    }
}
