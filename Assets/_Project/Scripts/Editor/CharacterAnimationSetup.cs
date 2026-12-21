using System.Collections.Generic;
using System.Linq;
using HistoryGame.Enemies;
using HistoryGame.Units;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HistoryGame.EditorTools
{
    /// <summary>
    /// 시험용: 열린 씬의 영웅·적 캡슐에 3D 임시 모델을 붙이고 애니메이션을 건다.
    /// 메뉴: HistoryGame → 애니메이션 → 영웅·적에 3D 모델·동작 적용
    ///
    /// 동작: 대기·걷기·달리기(Kevin Iglesias), 말 걸기(Kevin Talk01),
    ///       능력·상태 동작 19종(Assets/_Project/Animations/Clips/HG@*.fbx — art_source/characters/anim_clips.py로 만듦)
    ///
    /// 모델 위치 (Blender 생성기 art_source/characters/build_character.py가 만든 FBX.
    /// 나중에 Tripo 등으로 만든 모델을 같은 이름으로 덮어쓰면 그대로 쓰인다)
    ///   영웅: Assets/_Project/Art/Characters/{이름}/{이름}.fbx
    ///   적:   Assets/_Project/Art/Characters/Enemies/{이름}/{이름}.fbx
    ///   NPC:  Assets/_Project/Art/Characters/Npcs/{이름}/{이름}.fbx (오브젝트 이름으로 찾음)
    ///   동물: Assets/_Project/Art/Animals/{이름}/{이름}.fbx (Generic 뼈대, 동작이 FBX 안에 함께 있음
    ///         — art_source/characters/build_animal.py). 컨트롤러는 AC_Dog.
    ///
    /// 다시 눌러도 된다 (이전 모델을 지우고 새로 붙인다).
    /// "N단계 씬 만들기"로 씬을 다시 만들면 모델이 사라지니 그때 다시 누른다.
    /// </summary>
    public static class CharacterAnimationSetup
    {
        const string MenuPath = "HistoryGame/애니메이션/영웅·적에 3D 모델·동작 적용";

        const string HeroFolder = "Assets/_Project/Art/Characters";
        const string EnemyFolder = "Assets/_Project/Art/Characters/Enemies";
        const string NpcFolder = "Assets/_Project/Art/Characters/Npcs";
        const string AnimalFolder = "Assets/_Project/Art/Animals";
        const string DogControllerPath = "Assets/_Project/Animations/Controllers/AC_Dog.controller";

        const string AnimRoot = "Assets/Kevin Iglesias/Human Animations/Animations/Male";
        const string IdleClipPath = AnimRoot + "/Idles/HumanM@Idle01.fbx";
        const string WalkClipPath = AnimRoot + "/Movement/Walk/HumanM@Walk01_Forward.fbx";
        const string RunClipPath = AnimRoot + "/Movement/Run/HumanM@Run01_Forward.fbx";
        const string TalkClipPath = AnimRoot + "/Social/Conversation/HumanM@Talk01.fbx";

        const string ClipFolder = "Assets/_Project/Animations/Clips";
        const string MaskPath = "Assets/_Project/Animations/Masks/UpperBody.mask";

        /// <summary>직접 만든 동작: 이름 → 반복 여부</summary>
        static readonly (string name, bool loop)[] CustomClips =
        {
            ("Crouch_Idle", true), ("Crouch_Walk", true), ("Throw", false), ("Strike", false),
            ("Kneel_Work", true), ("Lockpick", true), ("PickUp", false), ("Carry_Upper", true),
            ("Disguise", false), ("ShowPass", false), ("Bound_Kneel", true),
            ("Enemy_Unconscious", true), ("Enemy_TiedUp", true), ("Enemy_Carried", true),
            ("Hesitate", false), ("Countersign", false), ("Puzzled", false),
            ("Frisk", true), ("Frisked", true),
            // 이동 지점 (TraversalKind 1~6, 7 개구멍은 Crouch_Walk)
            ("Vault_Low", false), ("Climb_High", false), ("Window", false),
            ("Ladder", true), ("Hang_Truss", true), ("Rope", true),
            ("Boost_Give", true), ("Rope_Throw", false), ("Lantern_Sweep", false),
        };

        const string ControllerFolder = "Assets/_Project/Animations/Controllers";
        const string ControllerPath = ControllerFolder + "/AC_Sample_Locomotion.controller";

        // 블렌드 기준 속도(m/s): 이 속도에서 각 동작이 100%
        const float WalkSpeed = 1.6f;
        const float RunSpeed = 3.6f;
        const float CrouchWalkSpeed = 0.6f;   // 포복(12-16). 실제 포복 속도는 ② Unit.crouchSpeedMultiplier

        const string ModelChildName = "Model";

        /// <summary>HeroData 애셋 이름 → 모델 이름</summary>
        static readonly Dictionary<string, string> HeroModels = new()
        {
            { "Hero_Infiltrator", "Kang" },
            { "Hero_Disguise", "Seojin" },
        };

        /// <summary>EnemyData 애셋 이름 → 모델 이름</summary>
        static readonly Dictionary<string, string> EnemyModels = new()
        {
            { "Enemy_Constable", "Constable" },
            { "Enemy_BridgeLantern", "Constable" },          // 철교 등불 보초 (1920 철교 경비) — 순사 모델 + 손등불(실행 때 UnitFxDirector가 듦)
            { "Enemy_MilitaryPolice", "MilitaryPolice" },
            { "Enemy_Spy", "Spy" },
            { "Enemy_CheckpointOfficer", "CheckpointOfficer" },
            { "Enemy_Detective", "Detective" },
            // 하얼빈역(1909) 전용 임시 모델 (build_character.py, 12-16)
            { "Enemy_RussianGendarme", "RussianGendarme" },  // 러시아 헌병 (RU_Gendarme_*, RU_Sentry_*)
            { "Enemy_HonorGuard", "HonorGuard" },            // 러시아 의장대 (RU_HonorGuard_*)
            { "Enemy_ConsulatePolice", "ConsulatePolice" },  // 일본 총영사관 경찰 (JP_ConsulPolice_*)
        };

        /// <summary>EnemyData 애셋 이름 → 동물 모델 이름 (Generic). ②가 개 EnemyData를 만들면 이 이름으로 붙는다.</summary>
        static readonly Dictionary<string, string> AnimalModels = new()
        {
            { "Enemy_GuardDog", "GuardDog" },   // 경비견 (적 유닛 문서, 360도 시야)
        };

        /// <summary>
        /// NPC 오브젝트 이름 → 모델 이름. 이름이 같거나 "이름_"으로 시작하면 붙인다.
        /// Unit이 붙은 협력자는 UnitAnimator, 나머지는 NpcAnimator로 움직임을 넘긴다.
        /// </summary>
        static readonly (string objectName, string model)[] NpcModels =
        {
            ("Ally_Boatman", "Boatman"),        // 뱃사공 (MVP 미션)
            ("Ally_1P_Boatman", "Boatman"),     // 뱃사공 (샌드박스)
            // 신의주 접선 후보 (④, 12-18). 진짜·밀정은 겉모습이 같고 등짐만 다르다 (보따리 / 지게). 옛 Contact는 없어짐.
            ("Liaison_A", "LiaisonMerchant"),   // 장사꾼 차림의 사내
            ("Liaison_B", "LiaisonPorter"),     // 지게꾼 차림의 사내
            // 2순위 NPC (결정 기록 12-18). 실존 인물은 사진 없이 나이·직업·복장으로 만든 [창작] 모델
            ("NPC_Shaw", "Shaw"),               // 조지 L. 쇼 (이륭양행, 1순위)
            ("NPC_KimSeongbaek", "KimSeongbaek"), // 김성백 (하얼빈 집주인)
            ("NPC_YuDongha", "YuDongha"),       // 유동하 (통역·연락, 18세)
            ("NPC_UDeoksun", "UDeoksun"),       // 우덕순 (연초 행상)
            ("NPC_JoDoseon", "JoDoseon"),       // 조도선 (러시아어 통역)
            ("Ally_Coachman", "Coachman"),      // 한인 마부 (협력자, 창작)
            ("NPC_AnJunggeun", "AnJunggeun"),   // 안중근 자리 표지 (하얼빈역, ④)
            ("NPC_Kawakami", "Kawakami"),       // 가와카미 총영사 자리 표지 (하얼빈역, ④)
        };

        [MenuItem(MenuPath)]
        static void Apply()
        {
            string msg = ApplyToOpenScene();
            EditorUtility.DisplayDialog("3D 모델 적용", msg, "확인");
        }

        /// <summary>
        /// 열린 씬의 영웅·적 캡슐에 3D 모델·동작을 붙인다. 메뉴와 같은 일을 하되 창을 띄우지 않는다.
        /// ④ 맵의 씬 생성·아트 입히기 코드가 씬을 다 만든 뒤 한 줄로 부른다:
        ///     HistoryGame.EditorTools.CharacterAnimationSetup.ApplyToOpenScene();
        /// 여러 번 불러도 결과가 같다(기존 모델을 지우고 다시 붙임). 결과 요약 문장을 돌려주고 콘솔에도 남긴다.
        /// </summary>
        public static string ApplyToOpenScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return "플레이 중에는 모델을 붙일 수 없습니다.";

            // 유닛 효과·소리 데이터(Resources)도 함께 만들거나 갱신한다
            UnitFxSetup.EnsureData();

            var idle = LoadClip(IdleClipPath, "HumanM@Idle01");
            var walk = LoadClip(WalkClipPath, "HumanM@Walk01_Forward");
            var run = LoadClip(RunClipPath, "HumanM@Run01_Forward");
            if (idle == null || walk == null || run == null)
            {
                const string err = "Kevin Iglesias Human Basic Motions FREE의 Idle01 / Walk01_Forward / Run01_Forward를 찾지 못했습니다.";
                Debug.LogWarning("[캐릭터 적용] " + err);
                return err;
            }
            var talk = LoadClip(TalkClipPath, "HumanM@Talk01");

            var custom = new Dictionary<string, AnimationClip>();
            var missingClips = new List<string>();
            foreach (var (name, loop) in CustomClips)
            {
                string path = $"{ClipFolder}/HG@{name}.fbx";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    missingClips.Add(path);
                    continue;
                }
                ConfigureClipImporter(path, name, loop);
                var clip = ClipIn(path);
                if (clip != null)
                    custom[name] = clip;
            }

            var controller = CreateController(idle, walk, run, talk, custom);

            var done = new List<string>();
            var missing = new HashSet<string>();
            var failed = new HashSet<string>();

            foreach (var hero in Object.FindObjectsByType<Hero>(FindObjectsInactive.Include))
            {
                string key = hero.Data != null && HeroModels.TryGetValue(hero.Data.name, out var k) ? k
                    : HeroModels.TryGetValue(hero.gameObject.name, out var k2) ? k2 : null;
                if (key == null)
                    continue;
                var animator = Setup(hero.gameObject, $"{HeroFolder}/{key}/{key}.fbx", controller, missing, failed);
                if (animator == null)
                    continue;
                var ua = hero.GetComponent<UnitAnimator>();
                if (ua == null)
                    ua = Undo.AddComponent<UnitAnimator>(hero.gameObject);
                SetAnimatorField(ua, animator);
                done.Add($"{hero.gameObject.name} ← {key}");
            }

            AnimatorController dogController = null;
            foreach (var enemy in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Include))
            {
                if (enemy.Data != null && AnimalModels.TryGetValue(enemy.Data.name, out var animalKey))
                {
                    string animalPath = $"{AnimalFolder}/{animalKey}/{animalKey}.fbx";
                    dogController ??= CreateDogController(animalPath);
                    var dogAnimator = dogController == null ? null : SetupGeneric(enemy.gameObject, animalPath, dogController, missing, failed);
                    if (dogAnimator == null)
                        continue;
                    var da = enemy.GetComponent<EnemyAnimator>();
                    if (da == null)
                        da = Undo.AddComponent<EnemyAnimator>(enemy.gameObject);
                    SetAnimatorField(da, dogAnimator);
                    done.Add($"{enemy.gameObject.name} ← {animalKey}");
                    continue;
                }
                string key = enemy.Data != null && EnemyModels.TryGetValue(enemy.Data.name, out var k) ? k : GuessEnemy(enemy.gameObject.name);
                if (key == null)
                    continue;
                var animator = Setup(enemy.gameObject, $"{EnemyFolder}/{key}/{key}.fbx", controller, missing, failed);
                if (animator == null)
                    continue;
                var ea = enemy.GetComponent<EnemyAnimator>();
                if (ea == null)
                    ea = Undo.AddComponent<EnemyAnimator>(enemy.gameObject);
                SetAnimatorField(ea, animator);
                done.Add($"{enemy.gameObject.name} ← {key}");
            }

            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                var go = t.gameObject;
                if (go.name == ModelChildName || go.GetComponent<Hero>() != null || go.GetComponent<EnemyController>() != null)
                    continue;
                string key = NpcModelFor(go.name);
                if (key == null)
                    continue;
                var animator = Setup(go, $"{NpcFolder}/{key}/{key}.fbx", controller, missing, failed);
                if (animator == null)
                    continue;
                if (go.GetComponent<Unit>() != null)
                {
                    var ua = go.GetComponent<UnitAnimator>();
                    if (ua == null)
                        ua = Undo.AddComponent<UnitAnimator>(go);
                    SetAnimatorField(ua, animator);
                }
                else
                {
                    var na = go.GetComponent<NpcAnimator>();
                    if (na == null)
                        na = Undo.AddComponent<NpcAnimator>(go);
                    SetAnimatorField(na, animator);
                }
                done.Add($"{go.name} ← {key}");
            }

            if (done.Count > 0)
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            string msg = done.Count == 0
                ? "모델을 붙일 영웅·적을 찾지 못했습니다. 미션 씬이나 샌드박스 씬을 연 뒤 다시 실행하세요."
                : $"{done.Count}명에게 모델을 붙였습니다.\n\n" + string.Join("\n", done) +
                  "\n\n씬을 저장(Ctrl+S)한 뒤 Play로 확인하세요.";
            if (missing.Count > 0)
                msg += "\n\n모델 파일이 없어 건너뜀:\n" + string.Join("\n", missing);
            if (failed.Count > 0)
                msg += "\n\nHumanoid 뼈대 연결 실패 (모델 클릭 → Rig 탭 → Configure 확인):\n" + string.Join("\n", failed);
            if (missingClips.Count > 0)
                msg += "\n\n동작 파일이 없어 그 동작은 빠짐:\n" + string.Join("\n", missingClips);
            Debug.Log("[캐릭터 적용] " + msg);
            return msg;
        }

        [MenuItem(MenuPath, true)]
        static bool CanApply() => !EditorApplication.isPlayingOrWillChangePlaymode;

        // ───────── 단계별 ─────────

        static string NpcModelFor(string objectName)
        {
            foreach (var (name, model) in NpcModels)
                if (objectName == name || objectName.StartsWith(name + "_"))
                    return model;
            return null;
        }

        static string GuessEnemy(string objectName)
        {
            if (objectName.StartsWith("Constable")) return "Constable";
            if (objectName.StartsWith("MP_") || objectName.StartsWith("MilitaryPolice")) return "MilitaryPolice";
            if (objectName.StartsWith("Spy")) return "Spy";
            return null;
        }

        /// <summary>모델을 붙이고 Animator를 설정해 돌려준다. 실패하면 null.</summary>
        static Animator Setup(GameObject owner, string modelPath, AnimatorController controller,
            HashSet<string> missing, HashSet<string> failed)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                missing.Add(modelPath);
                return null;
            }
            var avatar = PrepareHumanoid(modelPath);
            if (avatar == null)
            {
                failed.Add(modelPath);
                return null;
            }

            var model = AttachModel(owner, modelAsset);
            var animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = Undo.AddComponent<Animator>(model);
            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false; // 이동은 NavMesh가 맡는다
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        // ───────── 동물 (Generic) ─────────

        /// <summary>동물 FBX를 Generic으로 가져오고, 안의 동작을 짧은 이름(Dog_Walk 등)·반복으로 맞춘다. 실패하면 null.</summary>
        static Avatar PrepareGeneric(string modelPath)
        {
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                return null;
            bool changed = false;
            if (importer.animationType != ModelImporterAnimationType.Generic)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed = true;
            }
            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;
            foreach (var c in clips)
            {
                string shortName = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1);
                if (c.name != shortName || !c.loopTime)
                {
                    c.name = shortName;
                    c.loopTime = true;
                    changed = true;
                }
            }
            if (changed)
            {
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
        }

        static AnimationClip GenericClip(string modelPath, string name) =>
            AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        static Animator SetupGeneric(GameObject owner, string modelPath, AnimatorController controller,
            HashSet<string> missing, HashSet<string> failed)
        {
            var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelAsset == null)
            {
                missing.Add(modelPath);
                return null;
            }
            var avatar = PrepareGeneric(modelPath);
            var model = AttachModel(owner, modelAsset);
            var animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = Undo.AddComponent<Animator>(model);
            animator.runtimeAnimatorController = controller;
            animator.avatar = avatar;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return animator;
        }

        /// <summary>
        /// 개 컨트롤러 (같은 파일을 비워 다시 채움 — GUID 유지).
        ///  Locomotion(대기·걷기·달리기) ↔ Knocked(1~3이면 엎드림) / Alert 1 냄새 맡기 · 2 짖기 (멈춰 있을 때)
        /// </summary>
        static AnimatorController CreateDogController(string modelPath)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) == null)
                return null;
            PrepareGeneric(modelPath);
            var idle = GenericClip(modelPath, "Dog_Idle");
            var walk = GenericClip(modelPath, "Dog_Walk");
            var run = GenericClip(modelPath, "Dog_Run");
            if (idle == null || walk == null || run == null)
                return null;

            EnsureFolder(ControllerFolder);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DogControllerPath);
            if (controller == null)
                controller = AnimatorController.CreateAnimatorControllerAtPath(DogControllerPath);
            else
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(DogControllerPath))
                    if (sub != null && sub != controller)
                        Object.DestroyImmediate(sub, true);
                controller.parameters = new AnimatorControllerParameter[0];
                controller.layers = new AnimatorControllerLayer[0];
                controller.AddLayer("Base Layer");
            }
            controller.AddParameter(AnimNames.MoveSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimNames.Knocked, AnimatorControllerParameterType.Int);
            controller.AddParameter(AnimNames.Alert, AnimatorControllerParameterType.Int);
            var sm = controller.layers[0].stateMachine;

            var loco = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = AnimNames.MoveSpeed;
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, DogWalkSpeed);
            tree.AddChild(run, DogRunSpeed);
            sm.defaultState = loco;

            var lie = GenericClip(modelPath, "Dog_Lie");
            if (lie != null)
            {
                var s = sm.AddState("Lie");
                s.motion = lie;
                var into = sm.AddAnyStateTransition(s);
                into.canTransitionToSelf = false;
                into.hasExitTime = false;
                into.duration = 0.3f;
                into.AddCondition(AnimatorConditionMode.Greater, 0f, AnimNames.Knocked);
                var back = s.AddTransition(loco);
                back.hasExitTime = false;
                back.duration = 0.3f;
                back.AddCondition(AnimatorConditionMode.Equals, 0f, AnimNames.Knocked);
            }
            AddStillState(sm, loco, "Sniff", GenericClip(modelPath, "Dog_Sniff"), (int)AlertAnim.Sniff);
            AddStillState(sm, loco, "Bark", GenericClip(modelPath, "Dog_Bark"), (int)AlertAnim.Bark);
            AssetDatabase.SaveAssets();
            return controller;
        }

        // 개 블렌드 기준 속도(m/s)
        const float DogWalkSpeed = 1.3f;
        const float DogRunSpeed = 4.0f;

        /// <summary>Alert 값이 맞고 멈춰 있을 때만 들어가는 상태 (움직이면 바로 Locomotion으로)</summary>
        static void AddStillState(AnimatorStateMachine sm, AnimatorState loco, string stateName, Motion motion, int alert)
        {
            if (motion == null)
                return;
            var s = sm.AddState(stateName);
            s.motion = motion;
            var into = loco.AddTransition(s);
            into.hasExitTime = false;
            into.duration = 0.2f;
            into.AddCondition(AnimatorConditionMode.Equals, alert, AnimNames.Alert);
            into.AddCondition(AnimatorConditionMode.Less, 0.4f, AnimNames.MoveSpeed);
            var off = s.AddTransition(loco);
            off.hasExitTime = false;
            off.duration = 0.2f;
            off.AddCondition(AnimatorConditionMode.NotEqual, alert, AnimNames.Alert);
            var moving = s.AddTransition(loco);
            moving.hasExitTime = false;
            moving.duration = 0.15f;
            moving.AddCondition(AnimatorConditionMode.Greater, 0.6f, AnimNames.MoveSpeed);
        }

        static void SetAnimatorField(Object component, Animator animator)
        {
            var so = new SerializedObject(component);
            so.FindProperty("animator").objectReferenceValue = animator;
            so.ApplyModifiedProperties();
        }

        /// <summary>모델을 Humanoid로 설정하고 Avatar를 돌려준다. 뼈 연결이 안 되면 null.</summary>
        static Avatar PrepareHumanoid(string modelPath)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
            return avatar != null && avatar.isValid && avatar.isHuman ? avatar : null;
        }

        static AnimationClip LoadClip(string path, string nameForSearch)
        {
            var clip = ClipIn(path);
            if (clip != null)
                return clip;
            foreach (string guid in AssetDatabase.FindAssets(nameForSearch + " t:Model"))
            {
                clip = ClipIn(AssetDatabase.GUIDToAssetPath(guid));
                if (clip != null)
                    return clip;
            }
            return null;
        }

        static AnimationClip ClipIn(string fbxPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(fbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        }

        /// <summary>직접 만든 동작 FBX를 Humanoid·반복·루트 고정으로 가져오게 설정한다 (이미 맞으면 건드리지 않음).</summary>
        static void ConfigureClipImporter(string path, string clipName, bool loop)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
                return;

            var c = clips[0];
            bool same = c.name == clipName && c.loopTime == loop && c.loopPose == loop
                        && c.lockRootRotation && c.keepOriginalOrientation
                        && c.lockRootHeightY && c.keepOriginalPositionY
                        && c.lockRootPositionXZ && c.keepOriginalPositionXZ && clips.Length == 1;
            if (same)
                return;

            c.name = clipName;
            c.loopTime = loop;
            c.loopPose = loop;
            // 루트를 움직이지 않는다 (이동은 NavMesh). "원래 위치 기준"이라 무릎 꿇으면 몸이 실제로 내려간다
            c.lockRootRotation = true;
            c.keepOriginalOrientation = true;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            c.heightFromFeet = false;
            c.lockRootPositionXZ = true;
            c.keepOriginalPositionXZ = true;
            importer.clipAnimations = new[] { c };
            importer.SaveAndReimport();
        }

        static AvatarMask GetOrCreateUpperMask()
        {
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(MaskPath);
            if (mask != null)
                return mask;
            EnsureFolder(System.IO.Path.GetDirectoryName(MaskPath).Replace('\\', '/'));
            mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool upper = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head
                             || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                             || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers
                             || part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                mask.SetHumanoidBodyPartActive(part, upper);
            }
            AssetDatabase.CreateAsset(mask, MaskPath);
            return mask;
        }

        /// <summary>
        /// 영웅·적이 함께 쓰는 컨트롤러. 실행할 때마다 새로 만든다.
        ///  기본 레이어: Locomotion(대기·걷기·달리기) ↔ CrouchMove(웅크림)
        ///    + 아무 상태에서: Knocked(적 기절·포박·업힘), Captured(붙잡힘), Channel(시전 중), 트리거(한 번 동작)
        ///  Carry 레이어: 상체만, 가중치는 UnitAnimator가 업고 있을 때 1로 올린다
        /// </summary>
        static AnimatorController CreateController(AnimationClip idle, AnimationClip walk, AnimationClip run,
            AnimationClip talk, Dictionary<string, AnimationClip> clips)
        {
            EnsureFolder(ControllerFolder);
            // 지우고 새로 만들면 GUID가 바뀌어 저장해 둔 다른 씬의 연결이 끊긴다 → 같은 파일을 비우고 다시 채운다
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
                    if (sub != null && sub != controller)
                        Object.DestroyImmediate(sub, true);
                controller.parameters = new AnimatorControllerParameter[0];
                controller.layers = new AnimatorControllerLayer[0];
                controller.AddLayer("Base Layer");
            }
            controller.AddParameter(AnimNames.MoveSpeed, AnimatorControllerParameterType.Float);
            controller.AddParameter(AnimNames.Crouch, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimNames.Captured, AnimatorControllerParameterType.Bool);
            controller.AddParameter(AnimNames.Channel, AnimatorControllerParameterType.Int);
            controller.AddParameter(AnimNames.Knocked, AnimatorControllerParameterType.Int);
            controller.AddParameter(AnimNames.Traverse, AnimatorControllerParameterType.Int);

            var sm = controller.layers[0].stateMachine;

            // 이동
            var loco = controller.CreateBlendTreeInController("Locomotion", out var tree, 0);
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = AnimNames.MoveSpeed;
            tree.useAutomaticThresholds = false;
            tree.AddChild(idle, 0f);
            tree.AddChild(walk, WalkSpeed);
            tree.AddChild(run, RunSpeed);
            sm.defaultState = loco;

            if (clips.TryGetValue("Crouch_Idle", out var cIdle) && clips.TryGetValue("Crouch_Walk", out var cWalk))
            {
                var crouch = controller.CreateBlendTreeInController("CrouchMove", out var ctree, 0);
                ctree.blendType = BlendTreeType.Simple1D;
                ctree.blendParameter = AnimNames.MoveSpeed;
                ctree.useAutomaticThresholds = false;
                ctree.AddChild(cIdle, 0f);
                ctree.AddChild(cWalk, CrouchWalkSpeed);

                var toCrouch = loco.AddTransition(crouch);
                toCrouch.hasExitTime = false;
                toCrouch.duration = 0.2f;
                toCrouch.AddCondition(AnimatorConditionMode.If, 0f, AnimNames.Crouch);
                var toStand = crouch.AddTransition(loco);
                toStand.hasExitTime = false;
                toStand.duration = 0.2f;
                toStand.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimNames.Crouch);
            }

            // 순서가 우선순위: 쓰러짐 → 붙잡힘 → 시전 → 한 번 동작
            AddIntState(sm, loco, "Unconscious", Get(clips, "Enemy_Unconscious"), AnimNames.Knocked, (int)KnockedAnim.Unconscious);
            AddIntState(sm, loco, "TiedUp", Get(clips, "Enemy_TiedUp"), AnimNames.Knocked, (int)KnockedAnim.TiedUp);
            AddIntState(sm, loco, "Carried", Get(clips, "Enemy_Carried"), AnimNames.Knocked, (int)KnockedAnim.Carried);

            var bound = Get(clips, "Bound_Kneel");
            if (bound != null)
            {
                var s = sm.AddState("Captured");
                s.motion = bound;
                var into = sm.AddAnyStateTransition(s);
                into.canTransitionToSelf = false;
                into.hasExitTime = false;
                into.duration = 0.2f;
                into.AddCondition(AnimatorConditionMode.If, 0f, AnimNames.Captured);
                var back = s.AddTransition(loco);
                back.hasExitTime = false;
                back.duration = 0.25f;
                back.AddCondition(AnimatorConditionMode.IfNot, 0f, AnimNames.Captured);
            }

            AddIntState(sm, loco, "KneelWork", Get(clips, "Kneel_Work"), AnimNames.Channel, (int)ChannelAnim.KneelWork);
            AddIntState(sm, loco, "LockpickWork", Get(clips, "Lockpick"), AnimNames.Channel, (int)ChannelAnim.Lockpick);
            AddIntState(sm, loco, "TalkWork", talk, AnimNames.Channel, (int)ChannelAnim.Talk);
            AddIntState(sm, loco, "FriskWork", Get(clips, "Frisk"), AnimNames.Channel, (int)ChannelAnim.Frisk);
            AddIntState(sm, loco, "FriskedPose", Get(clips, "Frisked"), AnimNames.Channel, (int)ChannelAnim.Frisked);
            AddIntState(sm, loco, "BoostGive", Get(clips, "Boost_Give"), AnimNames.Channel, (int)ChannelAnim.Boost);
            AddIntState(sm, loco, "RopeThrowWork", Get(clips, "Rope_Throw"), AnimNames.Channel, (int)ChannelAnim.RopeThrow);

            // 이동 지점 (번호 = TraversalKind). 값이 그 번호인 동안 그 동작 — ②의 이동 규칙이 UnitAnimator.SetTraversal로 넣는다
            AddIntState(sm, loco, "Trav_LowWall", Get(clips, "Vault_Low"), AnimNames.Traverse, (int)TraversalKind.LowWall);
            AddIntState(sm, loco, "Trav_HighWall", Get(clips, "Climb_High"), AnimNames.Traverse, (int)TraversalKind.HighWall);
            AddIntState(sm, loco, "Trav_Window", Get(clips, "Window"), AnimNames.Traverse, (int)TraversalKind.Window);
            AddIntState(sm, loco, "Trav_Ladder", Get(clips, "Ladder"), AnimNames.Traverse, (int)TraversalKind.Ladder);
            AddIntState(sm, loco, "Trav_TrussHang", Get(clips, "Hang_Truss"), AnimNames.Traverse, (int)TraversalKind.TrussHang);
            AddIntState(sm, loco, "Trav_Rope", Get(clips, "Rope"), AnimNames.Traverse, (int)TraversalKind.Rope);
            AddIntState(sm, loco, "Trav_DogHole", Get(clips, "Crouch_Walk"), AnimNames.Traverse, (int)TraversalKind.DogHole);

            AddOneShot(controller, sm, loco, AnimNames.Throw, Get(clips, "Throw"));
            AddOneShot(controller, sm, loco, AnimNames.Strike, Get(clips, "Strike"));
            AddOneShot(controller, sm, loco, AnimNames.PickUp, Get(clips, "PickUp"));
            AddOneShot(controller, sm, loco, AnimNames.Disguise, Get(clips, "Disguise"));
            AddOneShot(controller, sm, loco, AnimNames.ShowPass, Get(clips, "ShowPass"));
            AddOneShot(controller, sm, loco, AnimNames.Hesitate, Get(clips, "Hesitate"), 0.95f);
            AddOneShot(controller, sm, loco, AnimNames.Countersign, Get(clips, "Countersign"), 0.95f);
            AddOneShot(controller, sm, loco, AnimNames.LanternSweep, Get(clips, "Lantern_Sweep"), 0.97f);
            AddOneShot(controller, sm, loco, AnimNames.Puzzled, Get(clips, "Puzzled"), 0.95f);
            AddOneShot(controller, sm, loco, AnimNames.Talk, talk, 0.5f);

            // 업기 상체 레이어
            var carry = Get(clips, "Carry_Upper");
            if (carry != null)
            {
                controller.AddLayer(AnimNames.CarryLayer);
                var layers = controller.layers;
                int li = layers.Length - 1;
                layers[li].avatarMask = GetOrCreateUpperMask();
                layers[li].defaultWeight = 0f;
                layers[li].blendingMode = AnimatorLayerBlendingMode.Override;
                var cs = layers[li].stateMachine.AddState("CarryUpper");
                cs.motion = carry;
                layers[li].stateMachine.defaultState = cs;
                controller.layers = layers;
            }

            AssetDatabase.SaveAssets();
            return controller;
        }

        static AnimationClip Get(Dictionary<string, AnimationClip> clips, string name) =>
            clips.TryGetValue(name, out var c) ? c : null;

        /// <summary>int 파라미터가 value일 때 들어가고, 아니면 Locomotion으로 돌아오는 상태</summary>
        static void AddIntState(AnimatorStateMachine sm, AnimatorState loco, string stateName, Motion motion, string param, int value)
        {
            if (motion == null)
                return;
            var s = sm.AddState(stateName);
            s.motion = motion;
            var into = sm.AddAnyStateTransition(s);
            into.canTransitionToSelf = false;
            into.hasExitTime = false;
            into.duration = 0.2f;
            into.AddCondition(AnimatorConditionMode.Equals, value, param);
            var back = s.AddTransition(loco);
            back.hasExitTime = false;
            back.duration = 0.2f;
            back.AddCondition(AnimatorConditionMode.NotEqual, value, param);
        }

        /// <summary>트리거로 한 번 나오고 Locomotion으로 돌아오는 동작. 움직이기 시작하면 바로 끊는다.</summary>
        static void AddOneShot(AnimatorController controller, AnimatorStateMachine sm, AnimatorState loco,
            string trigger, Motion motion, float exitTime = 0.92f)
        {
            if (motion == null)
                return;
            controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            var s = sm.AddState(trigger);
            s.motion = motion;
            var into = sm.AddAnyStateTransition(s);
            into.canTransitionToSelf = false;
            into.hasExitTime = false;
            into.duration = 0.1f;
            into.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            var done = s.AddTransition(loco);
            done.hasExitTime = true;
            done.exitTime = exitTime;
            done.duration = 0.2f;
            var moving = s.AddTransition(loco);
            moving.hasExitTime = false;
            moving.duration = 0.15f;
            moving.AddCondition(AnimatorConditionMode.Greater, 0.6f, AnimNames.MoveSpeed);
        }

        /// <summary>캡슐 아래에 모델을 붙인다. 발이 캡슐 바닥에 오도록 맞추고, 크기가 이상하면 사람 키로 맞춘다.</summary>
        static GameObject AttachModel(GameObject owner, GameObject modelAsset)
        {
            var old = owner.transform.Find(ModelChildName);
            if (old != null)
                Undo.DestroyObjectImmediate(old.gameObject);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, owner.transform);
            Undo.RegisterCreatedObjectUndo(model, "3D 모델 붙이기");
            model.name = ModelChildName;

            Vector3 parentScale = owner.transform.lossyScale;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);
            model.transform.localPosition = Vector3.zero;

            foreach (var c in model.GetComponentsInChildren<Collider>())
                c.enabled = false;

            var modelBounds = BoundsOf(model);
            if (modelBounds.size.y > 0.01f && (modelBounds.size.y < 0.8f || modelBounds.size.y > 3f))
            {
                model.transform.localScale *= 1.75f / modelBounds.size.y;
                modelBounds = BoundsOf(model);
            }

            float feetY = owner.transform.position.y - 1f;
            var body = owner.GetComponent<Renderer>();
            if (body != null)
                feetY = body.bounds.min.y;
            model.transform.position += new Vector3(0f, feetY - modelBounds.min.y, 0f);

            SetLayerRecursively(model, owner.layer);
            return model;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            var b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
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
