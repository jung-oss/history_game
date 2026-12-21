using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Missions;
using HistoryGame.Units;
using UnityEditor;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 안동 1920 맵: 들어갈 수 있는 2층 집 2채와 이륭양행 뒷마당·경비견 (사용자 제안 승인 2026-12-16, 모두 [창작]).
    ///
    /// 집 A — 중국인 잡화점 겸 살림집 (이륭양행 서쪽, x −26~−14 · z 42~50)
    ///   1층: 가게·부엌(개먹이), 가택 수색 중인 순사 1명(늘). 2층: 창고(돌무더기), 순사 1명(50%)
    /// 집 B — 일본인 상점 겸 순사 하숙 (이륭양행 동쪽, x 14~24 · z 42~50)
    ///   1층: 가게(개먹이), 순사 1명(50%). 2층: 비번 순사 1명(늘), 진짜 통행증
    /// 뒷마당 — 이륭양행 북쪽(z 52~58). 영사관 경찰이 뒷골목을 감시하려고 풀어 둔 경비견 2마리.
    ///   이륭양행 북쪽 벽 가운데 뒷문, 마당 동쪽 담 쪽문 → 집 B 뒤 → 맵 동쪽 가장자리 → 강변 (거리 순찰을 피하는 길)
    ///
    /// 층 높이 3m: 1층 천장(2층 바닥 아래) 2.8m — NavMesh 에이전트 높이 2 통과. 계단 경사 약 37° (한계 45°).
    /// 2층 창문: ②의 TraversalPoint(종류 3 창문) 표지 (12-18). 지금은 표지만 — 길찾기·이동은 ②가 규칙을 더할 때 바뀐다.
    /// 개먹이·진짜 통행증: ②의 ItemPickup (12-18) — 영웅이 1.6m 안에 오면 저절로 줍고 자리가 꺼진다.
    /// 먹이 던지기·개가 먹는 동안 시야 꺼짐·개집은 ②의 다음 작업.
    /// 아트: art_source/blender/andong1920.py two_story_house·IryungYard (집이름_GroundFloor / Floor2_집이름 / Cutaway_집이름_Upper).
    /// </summary>
    public static partial class SandboxBuilder
    {
        const float FloorHeight = 3f;          // 2층 바닥 윗면 높이
        const float SlabThickness = 0.2f;
        const float HouseWallHeight = 6f;      // 2층 벽 위까지
        const float HouseWall = 0.4f;          // 벽 두께
        const float StairRun = 4f;             // 계단 수평 길이 (오르는 높이 3m → 약 37°)
        const float StairWidth = 1.3f;
        const string RandomGuardDataFolder = "Assets/_Project/Data/Map";
        const string GuardDogDataPath = "Assets/_Project/Data/Enemies/Enemy_GuardDog.asset";

        // 집 넓이 (x 최소·최대, z 최소·최대)
        static readonly Rect HouseA = Rect.MinMaxRect(-26f, 42f, -14f, 50f);
        static readonly Rect HouseB = Rect.MinMaxRect(14f, 42f, 24f, 50f);

        // ───────── 굽기 전: 벽·바닥·계단 ─────────

        /// <summary>2층 집 한 채. doorX = 남쪽 문 가운데 x, stairFromWest = 계단이 서쪽에서 올라가 동쪽에서 끝나는가</summary>
        static void BuildTwoStoryHouse(Transform o, string id, Rect r, float doorX, bool stairFromWest)
        {
            const float door = 1.4f;
            float h = HouseWallHeight;
            float t = HouseWall;
            var inside = Rect.MinMaxRect(r.xMin + t * 0.5f, r.yMin + t * 0.5f, r.xMax - t * 0.5f, r.yMax - t * 0.5f);

            // 바깥 벽 — 남쪽 벽은 문을 사이에 두고 둘. 남쪽 벽은 영웅이 집 안에 있으면 숨긴다(안이 보이게)
            float dl = doorX - door * 0.5f, dr = doorX + door * 0.5f;
            Cutaway(Block(o, $"{id}_Wall_S_L", (r.xMin + dl) * 0.5f, r.yMin, dl - r.xMin, t, h), inside, false);
            Cutaway(Block(o, $"{id}_Wall_S_R", (dr + r.xMax) * 0.5f, r.yMin, r.xMax - dr, t, h), inside, false);
            Block(o, $"{id}_Wall_N", r.center.x, r.yMax, r.width, t, h);
            Block(o, $"{id}_Wall_W", r.xMin, r.center.y, t, r.height, h);
            Block(o, $"{id}_Wall_E", r.xMax, r.center.y, t, r.height, h);

            // 계단: 북쪽 벽을 따라. 아래 끝 → 위 끝
            float stairZ = inside.yMax - StairWidth * 0.5f - 0.05f;
            float lowX = stairFromWest ? inside.xMin + 1.8f : inside.xMax - 1.8f;
            float highX = stairFromWest ? lowX + StairRun : lowX - StairRun;
            float len = Mathf.Sqrt(StairRun * StairRun + FloorHeight * FloorHeight);
            float angle = Mathf.Atan2(FloorHeight, StairRun) * Mathf.Rad2Deg * (stairFromWest ? 1f : -1f);
            var stair = CreateBlock($"{id}_Stair", new Vector3((lowX + highX) * 0.5f, FloorHeight * 0.5f, stairZ),
                new Vector3(len, SlabThickness, StairWidth), o);
            stair.transform.rotation = Quaternion.Euler(0f, 0f, angle);

            // 2층 바닥: 계단 구멍(계단 위)을 비우고 두 조각
            float holeZ = stairZ - StairWidth * 0.5f - 0.1f;          // 이 z부터 북쪽은 계단 줄
            float slabY = FloorHeight - SlabThickness * 0.5f;
            var main = CreateBlock($"{id}_Floor2_Main",
                new Vector3(inside.center.x, slabY, (inside.yMin + holeZ) * 0.5f),
                new Vector3(inside.width, SlabThickness, holeZ - inside.yMin), o);
            Cutaway(main, inside, true);
            // 계단 위 끝에서 이어지는 2층 바닥 (계단 줄의 나머지)
            float landMin = stairFromWest ? highX : inside.xMin;
            float landMax = stairFromWest ? inside.xMax : highX;
            var landing = CreateBlock($"{id}_Floor2_Landing",
                new Vector3((landMin + landMax) * 0.5f, slabY, (holeZ + inside.yMax) * 0.5f),
                new Vector3(landMax - landMin, SlabThickness, inside.yMax - holeZ), o);
            Cutaway(landing, inside, true);
        }

        /// <summary>회색 상자 조각에 잘라 보기: 집 안 넓이로 판단. below = 2층 바닥(영웅이 아래층에 있을 때만 숨김)</summary>
        static GameObject Cutaway(GameObject part, Rect inside, bool below)
        {
            var cut = part.AddComponent<RoofCutaway>();
            Edit(cut, so =>
            {
                so.FindProperty("useArea").boolValue = true;
                so.FindProperty("area").rectValue = inside;
                so.FindProperty("onlyWhenBelow").boolValue = below;
                so.FindProperty("hideWhenBehind").boolValue = false;
            });
            return part;
        }

        /// <summary>집 안 가구 (1층·2층 높이를 받는다)</summary>
        static void Furniture(Transform o, string name, float x, float z, float sizeX, float sizeZ, float height, float floorY)
        {
            CreateBlock(name, new Vector3(x, floorY + height * 0.5f, z), new Vector3(sizeX, height, sizeZ), o);
        }

        static void BuildAndongHouses(Transform o)
        {
            // 집 A: 문 x −20, 계단은 서쪽에서 동쪽으로 올라감
            BuildTwoStoryHouse(o, "HouseA", HouseA, -20f, true);
            Furniture(o, "HouseA_Kitchen", -24.6f, 43.3f, 2f, 1.4f, 0.9f, 0f);          // 부엌 부뚜막
            Furniture(o, "HouseA_Counter", -16.5f, 45.5f, 1f, 3f, 1f, 0f);             // 가게 계산대
            Furniture(o, "HouseA_Up_Sacks", -24.5f, 45f, 2f, 2f, 1.2f, FloorHeight);    // 2층 창고 포대

            // 집 B: 문 x 19, 계단은 동쪽에서 서쪽으로 올라감
            BuildTwoStoryHouse(o, "HouseB", HouseB, 19f, false);
            Furniture(o, "HouseB_Shelf", 15.2f, 43.3f, 1.6f, 1.4f, 0.9f, 0f);          // 가게 진열대
            Furniture(o, "HouseB_Up_Futon", 15.5f, 45.5f, 2f, 3f, 0.4f, FloorHeight);  // 2층 하숙방 이불장
            Furniture(o, "HouseB_Up_Desk", 22.6f, 43.4f, 1.4f, 1f, 0.8f, FloorHeight);  // 2층 책상 (통행증)
        }

        /// <summary>이륭양행 뒷마당 담 (높은 담 2.2m). 북쪽 벽 뒷문은 Iryung_North_L/R 사이</summary>
        // 개 우리 (마당 북서쪽 모서리)
        const float PenXMax = -4.8f, PenZMin = 55.6f, PenGateXMin = -7.2f, PenGateXMax = -5.6f;

        static void BuildIryungYard(Transform o)
        {
            const float wall = 2.2f;
            Block(o, "IryungYard_Wall_N", 0f, 58f, 16.5f, 0.4f, wall);
            Block(o, "IryungYard_Wall_W", -8f, 55f, 0.4f, 6f, wall);
            // 동쪽 담: z 54~56 쪽문
            Block(o, "IryungYard_Wall_E_S", 8f, 53f, 0.4f, 2f, wall);
            Block(o, "IryungYard_Wall_E_N", 8f, 57f, 0.4f, 2f, wall);
            // 개 우리 (12-18, ②의 DogKennel): 마당 북서쪽 모서리. 북·서는 마당 담, 동·남은 1m 담, 남쪽에 문 1.6m.
            //   개가 안까지 걸어 들어가야 하므로 지붕 없는 우리로 둔다(NavMesh가 안쪽에 생김). 개집 그림은 아트에서 우리 안 구석에
            Block(o, "IryungYard_Pen_E", PenXMax, (PenZMin + 58f) * 0.5f, 0.3f, 58f - PenZMin, 1f);
            Block(o, "IryungYard_Pen_S_W", (-8f + PenGateXMin) * 0.5f, PenZMin, PenGateXMin + 8f, 0.3f, 1f);
            Block(o, "IryungYard_Pen_S_E", (PenGateXMax + PenXMax) * 0.5f, PenZMin, PenXMax - PenGateXMax, 0.3f, 1f);
        }

        // ───────── 굽기 뒤: 순사·경비견·아이템 ─────────

        static void BuildAndongHouseActors(Ctx ctx, Kit k, Transform enemies, Transform props, Transform labels)
        {
            var randomData = LoadOrCreate<RandomGuardData>(RandomGuardDataFolder, "RandomGuard_Default", d => d.optionalChance = 0.5f);
            float up = FloorHeight + 1f;

            // 집 A: 1층 가택 수색 순사(늘) — 가게와 부엌을 오간다
            var routeA = CreateRoute("Route_HouseA_Search", enemies,
                new Vector3(-22.5f, 0f, 44.2f), new Vector3(-16.5f, 0f, 43.2f));
            CreateEnemy("Constable_HouseA_Search", new Vector3(-22.5f, 1f, 44.2f), 90f, k.Constable, routeA, ctx, enemies);
            // 2층 창고 순사 (50%)
            var upA = CreateEnemy("Constable_HouseA_Upstairs", new Vector3(-18f, up, 44.5f), 270f, k.Constable, null, ctx, enemies);
            RandomGuards(enemies, "RandomGuards_HouseA", randomData, upA);

            // 집 B: 2층 비번 순사(늘), 1층 가게 순사(50%)
            CreateEnemy("Constable_HouseB_OffDuty", new Vector3(18f, up, 44.5f), 90f, k.Constable, null, ctx, enemies);
            var downB = CreateEnemy("Constable_HouseB_Shop", new Vector3(20.5f, 1f, 44f), 180f, k.Constable, null, ctx, enemies);
            RandomGuards(enemies, "RandomGuards_HouseB", randomData, downB);

            // 뒷마당 경비견 2마리 (영사관 경찰의 감시견 [창작])
            var dogData = AssetDatabase.LoadAssetAtPath<EnemyData>(GuardDogDataPath);
            if (dogData == null)
            {
                Debug.LogWarning($"[안동 맵] {GuardDogDataPath}가 없어 경비견을 놓지 않았습니다 (② 둘째 묶음 확인).");
            }
            else
            {
                // 목줄(leashRadius): 처음 자리에서 이 거리 밖으로 안 나감 → 마당 밖 먹이에는 안 감 (② 12-18)
                //   개 1은 뒷문 쪽, 우리까지 닿음(3.2m). 개 2는 쪽문 쪽, 쪽문(x 8) 안에 머묾 — 우리까지는 못 가서 다른 방법으로 따돌린다
                var dogRoute1 = CreateRoute("Route_YardDog_BackDoor", enemies, new Vector3(-4f, 0f, 54.6f), new Vector3(-0.5f, 0f, 54.6f));
                Leash(CreateEnemy("Dog_IryungYard_1", new Vector3(-4f, 1f, 54.6f), 90f, dogData, dogRoute1, ctx, enemies), 6f);
                var dogRoute2 = CreateRoute("Route_YardDog_Gate", enemies, new Vector3(3.5f, 0f, 56.3f), new Vector3(6.5f, 0f, 55f));
                Leash(CreateEnemy("Dog_IryungYard_2", new Vector3(3.5f, 1f, 56.3f), 90f, dogData, dogRoute2, ctx, enemies), 4.5f);

                // 개 우리 문 (②의 DogKennel): 개가 우리 안에서 먹는 동안 문 앞에 멈춰 서면 닫는다
                var kennel = new GameObject("IryungYard_Kennel");
                kennel.transform.SetParent(props, false);
                kennel.transform.position = new Vector3((PenGateXMin + PenGateXMax) * 0.5f, 0f, PenZMin - 0.7f);
                var dk = kennel.AddComponent<DogKennel>();
                Edit(dk, so =>
                {
                    so.FindProperty("displayName").stringValue = "개 우리";
                    so.FindProperty("zoneCenter").vector3Value = new Vector3((-8f + PenXMax) * 0.5f, 0f, (PenZMin + 58f) * 0.5f);
                    so.FindProperty("zoneSize").vector3Value = new Vector3(PenXMax + 8f - 0.3f, 2f, 58f - PenZMin - 0.3f);
                });
                PlaceLabel(labels, "개 우리 (먹이로 들인 뒤 문 닫기)", kennel.transform.position, 1.6f);
            }

            // 아이템 자리 (줍기 규칙은 ②)
            Pickup(ItemSpot(props, "Item_DogFood_HouseA", new Vector3(-24.6f, 1.05f, 43.3f), "개먹이"), ItemKind.DogFood);
            Pickup(ItemSpot(props, "Item_DogFood_HouseB", new Vector3(15.2f, 1.05f, 43.3f), "개먹이"), ItemKind.DogFood);
            Pickup(ItemSpot(props, "Item_RealPass_HouseB", new Vector3(22.6f, FloorHeight + 0.95f, 43.4f), "진짜 통행증 (일본 경찰용)"),
                ItemKind.RealPass, Jurisdiction.JapanesePolice);
            // 집 A 2층: 돌무더기 (지금 규칙 그대로 동작)
            CreateProp<RockPile>(props, "RockPile_HouseA_Up", new Vector3(-21f, FloorHeight + 0.2f, 44f), new Vector3(1.2f, 0.4f, 1.2f),
                new Color(0.5f, 0.5f, 0.52f), PrimitiveType.Sphere);

            // 2층 창문 표지 (이동 지점 3번 — 컴포넌트가 생기면 실제로)
            TraversalMark(props, "Traversal_Window_HouseA", new Vector3(-24f, FloorHeight, 41.6f), TraversalKind.Window);
            TraversalMark(props, "Traversal_Window_HouseB", new Vector3(16f, FloorHeight, 41.6f), TraversalKind.Window);
            PlaceLabel(labels, "창문 (이동 지점 3)", new Vector3(-24f, FloorHeight, 41.6f), 1.8f);
            PlaceLabel(labels, "창문 (이동 지점 3)", new Vector3(16f, FloorHeight, 41.6f), 1.8f);

            PlaceLabel(labels, "잡화점 (2층 집)", new Vector3(HouseA.center.x, 0f, HouseA.yMin - 0.6f), HouseWallHeight + 0.6f);
            PlaceLabel(labels, "일본인 상점·순사 하숙 (2층 집)", new Vector3(HouseB.center.x, 0f, HouseB.yMin - 0.6f), HouseWallHeight + 0.6f);
            PlaceLabel(labels, "이륭양행 뒷마당 (경비견)", new Vector3(0f, 0f, 57f), 2.6f);
            PlaceLabel(labels, "쪽문", new Vector3(8.6f, 0f, 55f), 2.4f);
        }

        static void Leash(GameObject enemy, float radius)
        {
            Edit(enemy.GetComponent<EnemyController>(), so => so.FindProperty("leashRadius").floatValue = radius);
        }

        static void RandomGuards(Transform parent, string name, RandomGuardData data, params GameObject[] optional)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var set = go.AddComponent<RandomGuardSet>();
            Edit(set, so =>
            {
                so.FindProperty("data").objectReferenceValue = data;
                var list = so.FindProperty("optional");
                list.arraySize = optional.Length;
                for (int i = 0; i < optional.Length; i++)
                    list.GetArrayElementAtIndex(i).objectReferenceValue = optional[i].GetComponent<EnemyController>();
            });
        }

        /// <summary>줍는 물건 (②의 ItemPickup)</summary>
        static void Pickup(GameObject spot, ItemKind kind, Jurisdiction jurisdiction = Jurisdiction.JapanesePolice, int count = 1)
        {
            var pickup = spot.AddComponent<ItemPickup>();
            Edit(pickup, so =>
            {
                so.FindProperty("kind").intValue = (int)kind;
                so.FindProperty("jurisdiction").intValue = (int)jurisdiction;
                so.FindProperty("count").intValue = count;
            });
        }

        /// <summary>이동 지점 표지 (②의 TraversalPoint). NavMeshLink는 ②가 번호별 규칙을 더할 때 함께 붙인다</summary>
        static void TraversalMark(Transform parent, string name, Vector3 position, TraversalKind kind)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var point = go.AddComponent<TraversalPoint>();
            Edit(point, so => so.FindProperty("kind").intValue = (int)kind);
        }

        /// <summary>아이템 자리: 충돌 없는 작은 상자 + 이름표</summary>
        static GameObject ItemSpot(Transform parent, string name, Vector3 position, string text)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.45f, 0.3f, 0.35f);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
                go.GetComponent<Renderer>().sharedMaterial = new Material(shader) { color = new Color(0.85f, 0.8f, 0.65f) };
            Label(go.transform, text, 0.8f, new Color(1f, 0.95f, 0.8f));
            return go;
        }
    }
}
