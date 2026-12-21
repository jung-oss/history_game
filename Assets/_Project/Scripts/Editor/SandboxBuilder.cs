using System;
using HistoryGame.Abilities;
using HistoryGame.CameraRig;
using HistoryGame.Enemies;
using HistoryGame.Interactables;
using HistoryGame.Players;
using HistoryGame.Units;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 단계별 시험 씬을 메뉴 한 번으로 만든다. (메뉴: HistoryGame)
    /// 씬 파일을 손으로 꾸미는 일을 줄이기 위한 도구.
    /// </summary>
    public static partial class SandboxBuilder
    {
        const string SandboxFolder = "Assets/_Project/Scenes/Sandbox";
        const string EnemyDataFolder = "Assets/_Project/Data/Enemies";
        const string HeroDataFolder = "Assets/_Project/Data/Heroes";
        const string AbilityDataFolder = "Assets/_Project/Data/Abilities";

        /// <summary>씬을 만드는 동안 함께 쓰는 정보</summary>
        class Ctx
        {
            public int GroundLayer;
            public int UnitLayer;
            public int EnemyLayer;
            public int VisionBlockerLayer;
            public Camera Cam;
            public MouseUnitCommander Commander;

            /// <summary>적의 시야를 가리는 레이어: 벽·상자(Default) + 연막</summary>
            public int EnemyObstacleMask => (1 << 0) | (1 << VisionBlockerLayer);
        }

        // ───────── 1단계 ─────────

        [MenuItem("HistoryGame/1단계 - 이동·선택 시험 씬 만들기")]
        public static void BuildMovementSandbox()
        {
            BuildScene("Sandbox_Movement",
                obstacles =>
                {
                    CreateBlock("Wall_Center", new Vector3(0f, 1f, 5f), new Vector3(8f, 2f, 1f), obstacles);
                    CreateBlock("Wall_Left", new Vector3(-10f, 1f, -2f), new Vector3(1f, 2f, 10f), obstacles);
                    CreateBlock("Crate_A", new Vector3(6f, 0.75f, -1f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                    CreateBlock("Crate_B", new Vector3(7.5f, 0.75f, 0.5f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                },
                ctx =>
                {
                    var units = new GameObject("Units").transform;
                    CreateUnit("Hero_1P_A", "변장 요원", 0, new Vector3(-2f, 1f, -5f), ctx.UnitLayer, units);
                    CreateUnit("Hero_1P_B", "침투 요원", 0, new Vector3(0f, 1f, -5f), ctx.UnitLayer, units);
                    CreateUnit("Ally_1P_Boatman", "뱃사공", 0, new Vector3(2f, 1f, -5f), ctx.UnitLayer, units);
                    var p2 = CreateUnit("Hero_2P", "2P 요원 (선택 불가 확인용)", 1, new Vector3(5f, 1f, -8f), ctx.UnitLayer, units);
                    p2.transform.localScale = new Vector3(1f, 1.3f, 1f);
                    SetupCamera(ctx, new Vector3(0f, 18f, -20f), new Vector2(-25f, -40f), new Vector2(25f, 25f));
                });
        }

        // ───────── 2단계 ─────────

        [MenuItem("HistoryGame/2단계 - 적 시야·경계 시험 씬 만들기")]
        public static void BuildStealthSandbox()
        {
            BuildScene("Sandbox_Stealth",
                obstacles =>
                {
                    CreateBlock("Wall_North", new Vector3(0f, 1f, 16f), new Vector3(30f, 2f, 1f), obstacles);
                    CreateBlock("Wall_Center", new Vector3(0f, 1f, 4f), new Vector3(6f, 2f, 1f), obstacles);
                    CreateBlock("Crate_W", new Vector3(-5f, 0.75f, -4f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                    CreateBlock("Crate_E", new Vector3(5f, 0.75f, -4f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                    CreateBlock("Crate_NW", new Vector3(-12f, 0.75f, 6f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                    CreateBlock("Crate_NE", new Vector3(12f, 0.75f, 6f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
                    CreateBlock("Pillar", new Vector3(0f, 1f, -9f), new Vector3(1.5f, 2f, 1.5f), obstacles);
                },
                ctx =>
                {
                    var units = new GameObject("Units").transform;
                    CreateUnit("Hero_1P_A", "변장 요원", 0, new Vector3(-2f, 1f, -16f), ctx.UnitLayer, units);
                    CreateUnit("Hero_1P_B", "침투 요원", 0, new Vector3(0f, 1f, -16f), ctx.UnitLayer, units);
                    CreateUnit("Ally_1P_Boatman", "뱃사공", 0, new Vector3(2f, 1f, -16f), ctx.UnitLayer, units);

                    var constable = LoadOrCreateEnemyData("Enemy_Constable", "순사");
                    var enemies = new GameObject("Enemies").transform;

                    // 순찰하는 순사: 가운데 벽 둘레를 돈다
                    var route = CreateRoute("Route_A", enemies,
                        new Vector3(-9f, 0f, 0f), new Vector3(9f, 0f, 0f),
                        new Vector3(9f, 0f, 9f), new Vector3(-9f, 0f, 9f));
                    CreateEnemy("Constable_Patrol", new Vector3(-9f, 1f, 0f), 90f, constable, route, ctx, enemies);

                    // 보초 순사: 북쪽 벽 앞에서 남쪽을 바라본다
                    CreateEnemy("Constable_Guard", new Vector3(0f, 1f, 12f), 180f, constable, null, ctx, enemies);

                    SetupCamera(ctx, new Vector3(0f, 22f, -28f), new Vector2(-25f, -40f), new Vector2(25f, 25f));
                });
        }

        // ───────── 3단계 ─────────

        [MenuItem("HistoryGame/3단계 - 영웅 능력 시험 씬 만들기")]
        public static void BuildAbilitySandbox()
        {
            BuildScene("Sandbox_Abilities", BuildAbilityObstacles, ctx => BuildAbilityActors(ctx, 0, 0));
        }

        // ───────── 4단계 ─────────

        [MenuItem("HistoryGame/4단계 - 협동 조작 시험 씬 만들기")]
        public static void BuildCoopSandbox()
        {
            // 3단계와 같은 배치. 변장 요원 = 1P, 침투 요원 = 2P
            BuildScene("Sandbox_Coop", BuildAbilityObstacles, ctx => BuildAbilityActors(ctx, 0, 1), AddCoopSession);
        }

        static void AddCoopSession(Ctx ctx)
        {
            var pad1 = new GameObject("Player1_Gamepad").AddComponent<GamepadUnitCommander>();
            Edit(pad1, so =>
            {
                so.FindProperty("playerIndex").intValue = 0;
                so.FindProperty("playerColor").colorValue = new Color(0.4f, 0.75f, 1f);
            });
            pad1.enabled = false;

            var pad2 = new GameObject("Player2_Gamepad").AddComponent<GamepadUnitCommander>();
            Edit(pad2, so =>
            {
                so.FindProperty("playerIndex").intValue = 1;
                // 2P 밝은 하늘색 — 테두리·분할선과 같은 값 (결정 기록 12-18). 실행 중에는 ②의 PlayerColors가 OutlineColors 데이터에서 읽는다
                so.FindProperty("playerColor").colorValue = new Color(0.55f, 0.88f, 1f);
            });
            pad2.enabled = false;

            var session = new GameObject("CoopSession").AddComponent<CoopSession>();
            Edit(session, so =>
            {
                so.FindProperty("mouseCommander").objectReferenceValue = ctx.Commander;
                so.FindProperty("gamepad1P").objectReferenceValue = pad1;
                so.FindProperty("gamepad2P").objectReferenceValue = pad2;
            });
        }

        static void BuildAbilityObstacles(Transform obstacles)
        {
            // 북쪽 방 (문은 NavMesh를 구운 뒤에 단다)
            CreateBlock("Room_South_L", new Vector3(-3.5f, 1f, 8f), new Vector3(5f, 2f, 0.5f), obstacles);
            CreateBlock("Room_South_R", new Vector3(3.5f, 1f, 8f), new Vector3(5f, 2f, 0.5f), obstacles);
            CreateBlock("Room_West", new Vector3(-6f, 1f, 11f), new Vector3(0.5f, 2f, 6.5f), obstacles);
            CreateBlock("Room_East", new Vector3(6f, 1f, 11f), new Vector3(0.5f, 2f, 6.5f), obstacles);
            CreateBlock("Room_North", new Vector3(0f, 1f, 14f), new Vector3(12.5f, 2f, 0.5f), obstacles);
            CreateBlock("Documents", new Vector3(0f, 0.4f, 12f), new Vector3(1f, 0.8f, 0.6f), obstacles);

            // 숨을 곳
            CreateBlock("Crate_A", new Vector3(-4f, 0.75f, -3f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
            CreateBlock("Crate_B", new Vector3(5f, 0.75f, -10f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
            CreateBlock("Crate_C", new Vector3(10f, 0.75f, 2f), new Vector3(1.5f, 1.5f, 1.5f), obstacles);
        }

        /// <summary>영웅·능력·적 수치 파일 묶음 (이미 있으면 조정한 값을 그대로 쓴다)</summary>
        class Kit
        {
            public HeroData DisguiseHero, Infiltrator;
            public AbilityData Disguise, Distract, ForgedPass, Stone, Smoke, Knockout, TieUp, Lockpick, Carry;
            public EnemyData Constable, Spy, MilitaryPolice;
        }

        static Kit LoadKit()
        {
            var k = new Kit
            {
                DisguiseHero = LoadOrCreate<HeroData>(HeroDataFolder, "Hero_Disguise", d => { SetHeroStory(d, true); d.moveSpeed = 3.5f; }),
                Infiltrator = LoadOrCreate<HeroData>(HeroDataFolder, "Hero_Infiltrator", d => { SetHeroStory(d, false); d.moveSpeed = 3.8f; }),

                Disguise = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Disguise", d =>
                    Ability(d, "변장", AbilityTargetType.Self, cost: 30f, cooldown: 3f, range: 0f, duration: 45f,
                        "상인 차림으로 변장한다. 순사·헌병은 의심하지 않지만 밀정은 알아본다. 웅크리면 수상해 보인다.")),
                Distract = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Distract", d =>
                    Ability(d, "시선 끌기", AbilityTargetType.Enemy, cost: 20f, cooldown: 5f, range: 2.5f, duration: 8f,
                        "변장한 채 말을 걸어 적이 잠시 이쪽만 보게 한다.")),
                ForgedPass = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_ForgedPass", d =>
                {
                    Ability(d, "위조 통행증", AbilityTargetType.Checkpoint, cost: 20f, cooldown: 5f, range: 3f, duration: 25f,
                        "변장한 채 검문소 초소에 통행증을 보여 준다. 시간 안에 검문 구역을 지나가야 한다.");
                    d.channelSeconds = 2f;
                }),
                Stone = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Stone", d =>
                    Ability(d, "돌 던지기", AbilityTargetType.Point, cost: 10f, cooldown: 4f, range: 12f, duration: 0f,
                        "돌을 던져 소리를 낸다. 소리가 닿는 적이 그곳을 확인하러 간다. 변장은 풀리지 않는다.")),
                Smoke = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Smoke", d =>
                    Ability(d, "연막", AbilityTargetType.Point, cost: 40f, cooldown: 10f, range: 10f, duration: 8f,
                        "연기를 피워 적의 시야를 가린다.")),
                Knockout = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Knockout", d =>
                    Ability(d, "기절", AbilityTargetType.Enemy, cost: 15f, cooldown: 2f, range: 1.6f, duration: 20f,
                        "나를 보고 있지 않은 적을 기절시킨다. 시간이 지나면 깨어난다.")),
                TieUp = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_TieUp", d =>
                {
                    Ability(d, "포박", AbilityTargetType.Enemy, cost: 0f, cooldown: 0f, range: 1.6f, duration: 0f,
                        "기절한 적을 묶어 깨어나지 못하게 한다.");
                    d.channelSeconds = 2f;
                }),
                Lockpick = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Lockpick", d =>
                {
                    Ability(d, "자물쇠 따기", AbilityTargetType.Door, cost: 0f, cooldown: 0f, range: 1.6f, duration: 0f,
                        "잠긴 문을 연다.");
                    d.channelSeconds = 3f;
                }),
                Carry = LoadOrCreate<AbilityData>(AbilityDataFolder, "Ability_Carry", d =>
                {
                    Ability(d, "업기·내려놓기", AbilityTargetType.Enemy, cost: 0f, cooldown: 0.5f, range: 1.6f, duration: 0f,
                        "포박한 적을 업어 옮긴다. 다른 적에게 발견되면 풀려나므로 숨겨 두자. 다시 누르면 내려놓는다.");
                    d.channelSeconds = 0.8f;
                }),

                Constable = LoadOrCreateEnemyData("Enemy_Constable", "순사"),
                Spy = LoadOrCreate<EnemyData>(EnemyDataFolder, "Enemy_Spy", d =>
                {
                    d.displayName = "밀정";
                    d.seesThroughDisguise = true;
                    d.viewAngle = 110f;
                }),
                MilitaryPolice = LoadOrCreate<EnemyData>(EnemyDataFolder, "Enemy_MilitaryPolice", d =>
                {
                    d.displayName = "헌병";
                    d.nearDistance = 7f;
                    d.farDistance = 14f;
                    d.viewAngle = 100f;
                    d.nearDetectSeconds = 0.5f;
                    d.farDetectSeconds = 2f;
                    d.chaseSpeed = 5f;
                })
            };
            return k;
        }

        // ── 두 영웅의 이름과 사연 (가상 인물, 2026-12-11 결정) ──

        const string DisguiseHeroName = "윤서진";
        const string InfiltratorName = "강태오";

        static void SetHeroStory(HeroData d, bool disguise)
        {
            if (disguise)
            {
                d.displayName = DisguiseHeroName;
                d.role = "변장 요원";
                d.background = "22살. 평양 포목상 집안의 딸로, 아버지의 장사를 따라 안동을 오가며 일본어와 중국어를 익혔다. " +
                               "1919년 만세 운동 뒤 교통국 연락원이 되어 상인 차림으로 국경을 넘나든다.";
            }
            else
            {
                d.displayName = InfiltratorName;
                d.role = "침투 요원";
                d.background = "27살. 신의주에서 자라 열여섯 살 때 압록강 철교 공사장에서 일했고, 그 뒤 철도 인부로 일하며 다리와 철길, 밤길을 훤히 익혔다. " +
                               "안동 교통사무국에서 홍성익과 함께 일하던 동료다.";
            }
        }

        /// <summary>예전에 만든 영웅 파일("변장 요원" 같은 이름만 있던 것)에 이름과 사연을 채운다. 이미 고친 이름은 건드리지 않는다</summary>
        static void UpgradeHeroData(HeroData d, bool disguise)
        {
            if (d == null || d.displayName != (disguise ? "변장 요원" : "침투 요원"))
                return;
            SetHeroStory(d, disguise);
            EditorUtility.SetDirty(d);
        }

        /// <summary>두 영웅을 만든다. 변장 요원: 변장·시선 끌기(·위조 통행증), 침투 요원: 연막·기절·포박·자물쇠·업기</summary>
        static (GameObject disguise, GameObject infiltrator) CreateHeroes(Ctx ctx, Kit k, Transform parent,
            int disguiseOwner, Vector3 disguisePos, int infiltratorOwner, Vector3 infiltratorPos, bool withForgedPass)
        {
            UpgradeHeroData(k.DisguiseHero, true);
            UpgradeHeroData(k.Infiltrator, false);

            var h1 = CreateUnit("Hero_Disguise", k.DisguiseHero.displayName, disguiseOwner, disguisePos, ctx.UnitLayer, parent);
            AddHero(h1, k.DisguiseHero);
            AddAbility<DisguiseAbility>(h1, k.Disguise);
            AddAbility<DistractAbility>(h1, k.Distract);
            if (withForgedPass)
                AddAbility<ForgedPassAbility>(h1, k.ForgedPass);
            AddAbility<StoneAbility>(h1, k.Stone);

            var h2 = CreateUnit("Hero_Infiltrator", k.Infiltrator.displayName, infiltratorOwner, infiltratorPos, ctx.UnitLayer, parent);
            AddHero(h2, k.Infiltrator);
            AddAbility<SmokeAbility>(h2, k.Smoke);
            AddAbility<KnockoutAbility>(h2, k.Knockout);
            AddAbility<TieUpAbility>(h2, k.TieUp);
            AddAbility<LockpickAbility>(h2, k.Lockpick);
            AddAbility<CarryAbility>(h2, k.Carry);
            return (h1, h2);
        }

        static void BuildAbilityActors(Ctx ctx, int disguiseOwner, int infiltratorOwner)
        {
            var k = LoadKit();

            // ── 영웅 ──
            var units = new GameObject("Units").transform;
            CreateHeroes(ctx, k, units, disguiseOwner, new Vector3(-2f, 1f, -16f), infiltratorOwner, new Vector3(2f, 1f, -16f), false);

            // ── 잠긴 문 ──
            CreateDoor("Door_Locked", new Vector3(0f, 1f, 8f), new Vector3(2f, 2f, 0.4f));

            // ── 그림자 구역 ──
            CreateShadow("Shadow_East", new Vector3(8f, 0f, -6f), new Vector3(5f, 3f, 4f));
            CreateShadow("Shadow_West", new Vector3(-10f, 0f, 5f), new Vector3(4f, 3f, 7f));

            // ── 적 ──
            var enemies = new GameObject("Enemies").transform;
            CreateEnemy("Constable_DoorGuard", new Vector3(0f, 1f, 6.5f), 180f, k.Constable, null, ctx, enemies);

            var route = CreateRoute("Route_Yard", enemies,
                new Vector3(-12f, 0f, -2f), new Vector3(12f, 0f, -2f),
                new Vector3(12f, 0f, 4f), new Vector3(-12f, 0f, 4f));
            CreateEnemy("Constable_Patrol", new Vector3(-12f, 1f, -2f), 90f, k.Constable, route, ctx, enemies);

            var spyGo = CreateEnemy("Spy", new Vector3(-9f, 1f, -9f), 90f, k.Spy, null, ctx, enemies);
            spyGo.transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);

            SetupCamera(ctx, new Vector3(0f, 22f, -28f), new Vector2(-25f, -40f), new Vector2(25f, 25f));
        }

        static GameObject CreateDoor(string name, Vector3 position, Vector3 scale)
        {
            var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = name;
            door.transform.position = position;
            door.transform.localScale = scale;
            door.AddComponent<Door>();
            return door;
        }

        // Play 모드 중에는 메뉴를 회색(비활성)으로 표시
        [MenuItem("HistoryGame/1단계 - 이동·선택 시험 씬 만들기", true)]
        [MenuItem("HistoryGame/2단계 - 적 시야·경계 시험 씬 만들기", true)]
        [MenuItem("HistoryGame/3단계 - 영웅 능력 시험 씬 만들기", true)]
        [MenuItem("HistoryGame/4단계 - 협동 조작 시험 씬 만들기", true)]
        [MenuItem("HistoryGame/5단계 - 미션 맵 만들기 (안동 1920)", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────── 공통 ─────────

        static void BuildScene(string sceneName, Action<Transform> buildObstacles, Action<Ctx> buildActors,
            Action<Ctx> finish = null, string folder = SandboxFolder, Vector3? groundScale = null)
        {
            string scenePath = $"{folder}/{sceneName}.unity";
            string navPath = $"{folder}/{sceneName}_NavMesh.asset";

            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Play 모드 중",
                    "Play 모드에서는 씬을 만들 수 없습니다.\n위쪽 ▶ 버튼을 눌러 Play를 끈 뒤 다시 실행하세요.", "확인");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) != null &&
                !EditorUtility.DisplayDialog("시험 씬 다시 만들기",
                    $"{sceneName} 씬이 이미 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
                return;

            var ctx = new Ctx
            {
                GroundLayer = EnsureLayer("Ground", 6),
                UnitLayer = EnsureLayer("Unit", 7),
                EnemyLayer = EnsureLayer("Enemy", 8),
                VisionBlockerLayer = EnsureLayer("VisionBlocker", 9)
            };
            EnsureFolder(folder);

            // 기본 오브젝트(Main Camera, Directional Light)가 들어 있는 새 씬
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ctx.Cam = Camera.main;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = groundScale ?? new Vector3(5f, 1f, 5f);
            ground.layer = ctx.GroundLayer;

            buildObstacles(new GameObject("Obstacles").transform);

            // NavMesh 굽기: 유닛·적은 굽기 뒤에 만들고, 레이어로도 제외한다
            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.layerMask = ~((1 << ctx.UnitLayer) | (1 << ctx.EnemyLayer));
            surface.BuildNavMesh();
            AssetDatabase.DeleteAsset(navPath);
            AssetDatabase.CreateAsset(surface.navMeshData, navPath);

            buildActors(ctx);

            // 1P 지휘자
            var commander = new GameObject("Player1_Commander").AddComponent<MouseUnitCommander>();
            Edit(commander, so =>
            {
                so.FindProperty("playerIndex").intValue = 0;
                so.FindProperty("cam").objectReferenceValue = ctx.Cam;
                so.FindProperty("groundMask").intValue = 1 << ctx.GroundLayer;
                so.FindProperty("unitMask").intValue = 1 << ctx.UnitLayer;
                // 능력 대상: 벽·문(Default), 땅, 유닛, 적. 연막은 뺀다
                so.FindProperty("interactMask").intValue =
                    (1 << 0) | (1 << ctx.GroundLayer) | (1 << ctx.UnitLayer) | (1 << ctx.EnemyLayer);
            });

            // 화면 표시 (기력·능력 막대, 실패 화면)
            var hud = new GameObject("HeroHud").AddComponent<HeroHud>();
            Edit(hud, so => so.FindProperty("commander").objectReferenceValue = commander);

            ctx.Commander = commander;
            finish?.Invoke(ctx);

            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.SaveAssets();

            EditorUtility.DisplayDialog("완료",
                $"{sceneName} 씬을 만들었습니다.\n\nPlay ▶ 를 눌러 가이드의 체크리스트를 확인하세요.", "확인");
        }

        static void SetupCamera(Ctx ctx, Vector3 position, Vector2 boundsMin, Vector2 boundsMax, float sharedMaxDistance = 22f)
        {
            ctx.Cam.transform.SetPositionAndRotation(position, Quaternion.Euler(50f, 0f, 0f));
            var rig = ctx.Cam.gameObject.AddComponent<TopDownCameraRig>();
            Edit(rig, so =>
            {
                so.FindProperty("boundsMin").vector2Value = boundsMin;
                so.FindProperty("boundsMax").vector2Value = boundsMax;
                so.FindProperty("sharedMaxDistance").floatValue = sharedMaxDistance;
                so.FindProperty("splitMaskShader").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Shaders/SplitScreenMask.shader");
            });
        }

        static EnemyData LoadOrCreateEnemyData(string assetName, string displayName)
        {
            string path = $"{EnemyDataFolder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (existing != null)
                return existing; // 이미 조정한 수치는 덮어쓰지 않는다

            EnsureFolder(EnemyDataFolder);
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.displayName = displayName;
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        static PatrolRoute CreateRoute(string name, Transform parent, params Vector3[] points)
        {
            var route = new GameObject(name).AddComponent<PatrolRoute>();
            route.transform.SetParent(parent, false);
            for (int i = 0; i < points.Length; i++)
            {
                var p = new GameObject($"Point_{i}").transform;
                p.SetParent(route.transform, false);
                p.position = points[i];
            }
            return route;
        }

        static GameObject CreateEnemy(string name, Vector3 position, float yaw, EnemyData data, PatrolRoute route, Ctx ctx, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.layer = ctx.EnemyLayer;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = new Vector3(1.1f, 1f, 1.1f);

            var enemy = go.AddComponent<EnemyController>(); // NavMeshAgent 함께 붙음
            go.AddComponent<VisionConeView>();
            Edit(enemy, so =>
            {
                so.FindProperty("data").objectReferenceValue = data;
                so.FindProperty("route").objectReferenceValue = route;
                so.FindProperty("obstacleMask").intValue = ctx.EnemyObstacleMask; // 벽·상자 + 연막
                so.FindProperty("loot").enumValueIndex = (int)LootFor(data);
            });
            return go;
        }

        /// <summary>적 종류별 소지품: 순사 = 열쇠, 헌병 = 진짜 통행증, 밀정 = 밀정 수첩</summary>
        static LootType LootFor(EnemyData data)
        {
            if (data == null) return LootType.None;
            if (data.name.Contains("MilitaryPolice")) return LootType.Pass;
            if (data.name.Contains("Spy")) return LootType.SpyNotebook;
            if (data.name.Contains("Constable")) return LootType.Key;
            return LootType.None;
        }

        static T LoadOrCreate<T>(string folder, string assetName, Action<T> init) where T : ScriptableObject
        {
            string path = $"{folder}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null)
                return existing; // 이미 조정한 수치는 덮어쓰지 않는다

            EnsureFolder(folder);
            var asset = ScriptableObject.CreateInstance<T>();
            init(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void Ability(AbilityData d, string displayName, AbilityTargetType type,
            float cost, float cooldown, float range, float duration, string description)
        {
            d.displayName = displayName;
            d.targetType = type;
            d.energyCost = cost;
            d.cooldown = cooldown;
            d.range = range;
            d.duration = duration;
            d.description = description;
        }

        static void AddHero(GameObject go, HeroData data)
        {
            var hero = go.AddComponent<Hero>();
            Edit(hero, so => so.FindProperty("data").objectReferenceValue = data);
        }

        static void AddAbility<T>(GameObject go, AbilityData data) where T : HeroAbility
        {
            var ability = go.AddComponent<T>();
            Edit(ability, so => so.FindProperty("data").objectReferenceValue = data);
        }

        static void CreateShadow(string name, Vector3 position, Vector3 size)
        {
            var zone = new GameObject(name).AddComponent<ShadowZone>();
            zone.transform.position = position;
            Edit(zone, so => so.FindProperty("size").vector3Value = size);
        }

        static GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Transform parent)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            return block;
        }

        static GameObject CreateUnit(string name, string displayName, int owner, Vector3 position, int layer, Transform parent)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.position = position;

            var unit = go.AddComponent<Unit>(); // NavMeshAgent는 RequireComponent로 함께 붙는다
            Edit(unit, so =>
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("ownerIndex").intValue = owner;
            });
            return go;
        }

        static void Edit(Object target, Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>레이어가 없으면 만든다. 원하는 번호가 차 있으면 빈 번호를 쓴다.</summary>
        static int EnsureLayer(string layerName, int preferredIndex)
        {
            int existing = LayerMask.NameToLayer(layerName);
            if (existing >= 0)
                return existing;

            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tagManager.FindProperty("layers");

            int index = -1;
            if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(preferredIndex).stringValue))
            {
                index = preferredIndex;
            }
            else
            {
                for (int i = 6; i < 32; i++)
                {
                    if (string.IsNullOrEmpty(layers.GetArrayElementAtIndex(i).stringValue))
                    {
                        index = i;
                        break;
                    }
                }
            }

            if (index < 0)
                throw new InvalidOperationException($"빈 레이어 칸이 없어 '{layerName}' 레이어를 만들 수 없습니다.");

            layers.GetArrayElementAtIndex(index).stringValue = layerName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
            return index;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
