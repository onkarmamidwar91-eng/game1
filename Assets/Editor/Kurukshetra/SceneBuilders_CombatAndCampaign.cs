using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Enemies;
using Kurukshetra.Player;
using Kurukshetra.Scenes;
using Kurukshetra.Story;
using Kurukshetra.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Editor builders for Battlefield, Chakravyuha, Karna Duel, Mace Duel, Campaign Map, and full one-click build.
    /// </summary>
    public static class SceneBuilders_CombatAndCampaign
    {
        /// <summary>
        /// Builds the 80m x 80m Kurukshetra Battlefield arena scene.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Battlefield Scene")]
        public static void BuildBattlefieldScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureGoldenHourLighting();

            // Ground plane + modular tile kit cover
            var envRoot = new GameObject("BattlefieldEnvironment");
            GameObject baseFloor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            baseFloor.name = "BattlefieldFloor";
            baseFloor.transform.SetParent(envRoot.transform);
            baseFloor.transform.localScale = new Vector3(10f, 1f, 10f);
            Collider oldPlaneCol = baseFloor.GetComponent<Collider>();
            if (oldPlaneCol != null) Object.DestroyImmediate(oldPlaneCol);
            BoxCollider solidFloorCol = baseFloor.AddComponent<BoxCollider>();
            solidFloorCol.center = new Vector3(0f, -0.5f, 0f);
            solidFloorCol.size = new Vector3(10f, 1.0f, 10f);
            var floorRend = baseFloor.GetComponent<Renderer>();
            if (floorRend != null)
            {
                var floorMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                floorMat.color = new Color(0.55f, 0.41f, 0.25f, 1f);
                Texture2D sandTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Tex_Alb_stone_947045.png");
                if (sandTex != null)
                {
                    floorMat.mainTexture = sandTex;
                    floorMat.color = Color.white;
                    floorMat.mainTextureScale = new Vector2(18f, 18f);
                }
                AssetDatabase.CreateAsset(floorMat, "Assets/Art/Textures/Mat_BattlefieldFloor.mat");
                floorRend.sharedMaterial = floorMat;
            }

            string[] tiles = { "GroundTile_A", "GroundTile_B", "GroundTile_C" };
            for (int x = -5; x <= 5; x += 1)
            {
                for (int z = -5; z <= 5; z += 1)
                {
                    string tile = tiles[Mathf.Abs(x + z) % tiles.Length];
                    SceneBuildHelper.PlaceModel(tile, new Vector3(x * 4f, 0.01f, z * 4f), Quaternion.identity, envRoot.transform);
                }
            }

            // Camp edges, cover props, and distant ridges
            SceneBuildHelper.PlaceModel("CampTent", new Vector3(-16f, 0f, -34f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("CampTent", new Vector3(16f, 0f, -34f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("WarBanner", new Vector3(-8f, 0f, -32f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("WarBanner", new Vector3(8f, 0f, 32f), Quaternion.Euler(0f, 180f, 0f), envRoot.transform);
            SceneBuildHelper.PlaceModel("TorchStand", new Vector3(-4f, 0f, -30f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("TorchStand", new Vector3(4f, 0f, -30f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("BrokenChariotWheel", new Vector3(-6f, 0f, 3f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("Battle_Rocks", new Vector3(9f, 0f, -4f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("FallenSpearArrows", new Vector3(2f, 0f, 8f), Quaternion.identity, envRoot.transform);
            SceneBuildHelper.PlaceModel("DistantRidge", new Vector3(0f, 0f, 48f), Quaternion.identity, envRoot.transform);

            CreateBoundaryWalls(envRoot.transform, 40f);

            SceneBuildHelper.BakeNavMesh(envRoot, false);
            GameObject hero = SpawnPlayableHero(new Vector3(0f, 0.25f, -14f), "Arjuna");
            WaveSpawner spawner = CreateWaveSpawner(new[] { new Vector3(-10f, 0f, 14f), new Vector3(0f, 0f, 16f), new Vector3(10f, 0f, 14f) });
            BattleHUD hud = CreateBattleHud(hero, spawner);

            var spawnerObj = new GameObject("CombatHeroSpawner");
            CombatHeroSpawner heroSpawner = spawnerObj.AddComponent<CombatHeroSpawner>();
            var hsSo = new SerializedObject(heroSpawner);
            hsSo.FindProperty("defaultHeroId").stringValue = "Arjuna";
            hsSo.FindProperty("currentHero").objectReferenceValue = hero;
            hsSo.FindProperty("battleHud").objectReferenceValue = hud;
            hsSo.FindProperty("waveSpawner").objectReferenceValue = spawner;
            hsSo.ApplyModifiedPropertiesWithoutUndo();

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_Battlefield.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/Battlefield.unity");
        }

        /// <summary>
        /// Builds the 7-ring Chakravyuha challenge scene.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Chakravyuha Scene")]
        public static void BuildChakravyuhaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureGoldenHourLighting();

            GameObject arena = SceneBuildHelper.PlaceModel("Chakravyuha_Arena", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.EnsureMeshColliders(arena);
            SceneBuildHelper.BakeNavMesh(arena, true);

            var gates = new Transform[7];
            for (int i = 0; i < 7; i++)
            {
                float r = 29.5f - i * 3.8f;
                GameObject gate = SceneBuildHelper.PlaceModel("Chakravyuha_Gate", new Vector3(0f, i * 0.3f, r), Quaternion.identity);
                gate.name = $"RingGate_{i + 1}";
                gates[i] = gate.transform;
            }

            GameObject hero = SpawnPlayableHero(new Vector3(0f, 0.4f, 33f), "Abhimanyu");
            CreateBattleHud(hero, null);
            Canvas canvas = SceneBuildHelper.CreateCanvas("ChakravyuhaCanvas");
            Text ringTxt = SceneBuildHelper.CreateText(canvas.transform, "RingText", "Ring 1 / 7", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(520f, 50f), 28);
            Button victoryBtn = SceneBuildHelper.CreateButton(canvas.transform, "ChakravyuhaVictoryBtn", "Return to Campaign Map", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(300f, 54f));

            var mgrObj = new GameObject("ChakravyuhaManager");
            ChakravyuhaManager mgr = mgrObj.AddComponent<ChakravyuhaManager>();
            var so = new SerializedObject(mgr);
            SerializedProperty gateArr = so.FindProperty("ringGates");
            gateArr.arraySize = 7;
            for (int i = 0; i < 7; i++) gateArr.GetArrayElementAtIndex(i).objectReferenceValue = gates[i];
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Infantry.prefab");
            so.FindProperty("ringStatusText").objectReferenceValue = ringTxt;
            so.FindProperty("victoryButtonObj").objectReferenceValue = victoryBtn.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(victoryBtn.onClick, mgr.ReturnToCampaignMap);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_Battlefield.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/Chakravyuha.unity");
        }

        /// <summary>
        /// Builds the Day 17 Karna vs Arjuna duel scene.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Karna Duel Scene")]
        public static void BuildKarnaDuelScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureGoldenHourLighting();

            GameObject arena = SceneBuildHelper.PlaceModel("KarnaDuel_Arena", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.EnsureMeshColliders(arena);
            SceneBuildHelper.BakeNavMesh(arena, true);
            GameObject hero = SpawnPlayableHero(new Vector3(0f, 0.1f, -12f), "Arjuna");
            CreateBattleHud(hero, null);

            GameObject bossObj = SceneBuildHelper.PlaceModel("Hero_Karna", new Vector3(0f, 0f, 12f), Quaternion.Euler(0f, 180f, 0f));
            bossObj.name = "Karna_Boss";
            bossObj.tag = "Boss";
            var bossCol = bossObj.AddComponent<CapsuleCollider>();
            bossCol.center = new Vector3(0f, 1f, 0f);
            bossCol.height = 2f;
            bossCol.radius = 0.45f;

            Canvas canvas = SceneBuildHelper.CreateCanvas("KarnaDuelCanvas");
            Slider bossBar = SceneBuildHelper.CreateSlider(canvas.transform, "BossHealthBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 26f), new Color(0.85f, 0.55f, 0.12f));
            Text outcome = SceneBuildHelper.CreateText(canvas.transform, "OutcomeText", "", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(880f, 80f), 24);
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "ContinueDuelBtn", "Continue to Day 18 >", new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(280f, 52f));

            var choicePanel = CreateChoicePopup(canvas.transform, "WheelChoicePanel", "Karna's chariot wheel has sunk into the earth.");
            Button waitBtn = SceneBuildHelper.CreateButton(choicePanel.transform, "WaitHonorBtn", "Wait in Honor (+Dharma)", new Vector2(0.3f, 0.25f), new Vector2(0.3f, 0.25f), Vector2.zero, new Vector2(260f, 48f));
            Button strikeBtn = SceneBuildHelper.CreateButton(choicePanel.transform, "StrikeNowBtn", "Strike Now (-Dharma)", new Vector2(0.7f, 0.25f), new Vector2(0.7f, 0.25f), Vector2.zero, new Vector2(260f, 48f));

            bossObj.AddComponent<CharacterAnimator>();
            KarnaDuelBoss boss = bossObj.AddComponent<KarnaDuelBoss>();
            GameObject sunArrowGo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectiles/SunArrow.prefab");
            var so = new SerializedObject(boss);
            so.FindProperty("bossHealthBar").objectReferenceValue = bossBar;
            so.FindProperty("wheelChoicePanel").objectReferenceValue = choicePanel;
            so.FindProperty("outcomeText").objectReferenceValue = outcome;
            if (sunArrowGo != null) so.FindProperty("sunArrowPrefab").objectReferenceValue = sunArrowGo.GetComponent<ProjectileBase>();
            so.FindProperty("continueButtonObj").objectReferenceValue = nextBtn.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddBoolPersistentListener(waitBtn.onClick, boss.ResolveWheelChoice, false);
            UnityEventTools.AddBoolPersistentListener(strikeBtn.onClick, boss.ResolveWheelChoice, true);
            UnityEventTools.AddPersistentListener(nextBtn.onClick, boss.ContinueToNext);

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_Battlefield.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/KarnaDuel.unity");
        }

        /// <summary>
        /// Builds the Day 18 Bhima vs Duryodhana lake-shore mace duel scene.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Mace Duel Scene")]
        public static void BuildMaceDuelScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            ConfigureGoldenHourLighting();

            GameObject arena = SceneBuildHelper.PlaceModel("LakeShore_Arena", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.EnsureMeshColliders(arena);
            SceneBuildHelper.BakeNavMesh(arena, true);
            GameObject hero = SpawnPlayableHero(new Vector3(-6f, 0.1f, -6f), "Bhima");
            CreateBattleHud(hero, null);

            GameObject bossObj = SceneBuildHelper.PlaceModel("Boss_Duryodhana", new Vector3(6f, 0f, 6f), Quaternion.Euler(0f, -135f, 0f));
            bossObj.name = "Duryodhana_Boss";
            bossObj.tag = "Boss";
            var bossCol = bossObj.AddComponent<CapsuleCollider>();
            bossCol.center = new Vector3(0f, 1.05f, 0f);
            bossCol.height = 2.1f;
            bossCol.radius = 0.5f;

            Canvas canvas = SceneBuildHelper.CreateCanvas("MaceDuelCanvas");
            Slider bossBar = SceneBuildHelper.CreateSlider(canvas.transform, "BossHealthBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(640f, 26f), new Color(0.75f, 0.16f, 0.12f));
            Text ending = SceneBuildHelper.CreateText(canvas.transform, "EndingText", "", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(880f, 80f), 24);
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "ContinueAftermathBtn", "Proceed to Aftermath >", new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(280f, 52f));

            var choicePanel = CreateChoicePopup(canvas.transform, "LowStrikePanel", "Duryodhana presses relentlessly. Choose your decisive strike:");
            Button fairBtn = SceneBuildHelper.CreateButton(choicePanel.transform, "FairStrikeBtn", "Fair Mace Strike", new Vector2(0.3f, 0.25f), new Vector2(0.3f, 0.25f), Vector2.zero, new Vector2(240f, 48f));
            Button lowBtn = SceneBuildHelper.CreateButton(choicePanel.transform, "LowStrikeBtn", "Low Strike (-Dharma)", new Vector2(0.7f, 0.25f), new Vector2(0.7f, 0.25f), Vector2.zero, new Vector2(240f, 48f));

            bossObj.AddComponent<CharacterAnimator>();
            DuryodhanaDuelBoss boss = bossObj.AddComponent<DuryodhanaDuelBoss>();
            var so = new SerializedObject(boss);
            so.FindProperty("bossHealthBar").objectReferenceValue = bossBar;
            so.FindProperty("lowStrikeChoicePanel").objectReferenceValue = choicePanel;
            so.FindProperty("endingText").objectReferenceValue = ending;
            so.FindProperty("continueButtonObj").objectReferenceValue = nextBtn.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddBoolPersistentListener(fairBtn.onClick, boss.ChooseLowStrike, false);
            UnityEventTools.AddBoolPersistentListener(lowBtn.onClick, boss.ChooseLowStrike, true);
            UnityEventTools.AddPersistentListener(nextBtn.onClick, boss.ContinueToAftermath);

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_Battlefield.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/LakeShoreArena.unity");
        }

        /// <summary>
        /// Builds CampaignMap.unity linking Act I, 18 War Days, Chakravyuha, Duels, Aftermath, and Kaurava Path.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Campaign Map Scene")]
        public static void BuildCampaignMapScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Canvas canvas = SceneBuildHelper.CreateCanvas("CampaignMapCanvas");
            SceneBuildHelper.CreateFullScreenBackdrop(canvas.transform, "Assets/Art/UI/KeyArt/KeyArt_MainMenu.png", new Color(0.38f, 0.30f, 0.24f, 1f));
            CampaignMapUI map = canvas.gameObject.AddComponent<CampaignMapUI>();

            SceneBuildHelper.CreateText(canvas.transform, "Header", "CAMPAIGN MAP — ROAD TO KURUKSHETRA", new Vector2(0.5f, 0.92f), new Vector2(0.5f, 0.92f), Vector2.zero, new Vector2(960f, 54f), 32);

            (string label, string sceneName, int day, bool kaurava)[] nodes =
            {
                ("Ch 1: Tournament", "TournamentGrounds", 1, false),
                ("Ch 2: Swayamvara", "SwayamvaraHall", 1, false),
                ("Ch 3/6: Hastinapura Court", "HastinapuraCourt", 1, false),
                ("Ch 4: Indrakila Forest", "IndrakilaForest", 1, false),
                ("Ch 7: Gita Interlude", "GitaChariot", 1, false),
                ("War Days 1–18 (Battlefield)", "Battlefield", 1, false),
                ("Day 13: Chakravyuha", "Chakravyuha", 13, false),
                ("Day 17: Karna vs Arjuna", "KarnaDuel", 17, false),
                ("Day 18: Bhima vs Duryodhana", "LakeShoreArena", 18, false),
                ("Act III: Aftermath & Endings", "AftermathEndings", 18, false),
                ("Kaurava Path (Karna)", "KarnaDuel", 17, true),
                ("Back to Main Menu", "MainMenu", 1, false)
            };

            for (int i = 0; i < nodes.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                Vector2 anchor = new Vector2(0.22f + col * 0.28f, 0.76f - row * 0.16f);
                var node = nodes[i];
                Button btn = SceneBuildHelper.CreateButton(canvas.transform, $"Node_{i}", node.label, anchor, anchor, Vector2.zero, new Vector2(310f, 54f));
                CampaignMapNodeButton nodeBtn = btn.gameObject.AddComponent<CampaignMapNodeButton>();
                var btnSo = new SerializedObject(nodeBtn);
                btnSo.FindProperty("sceneName").stringValue = node.sceneName;
                btnSo.FindProperty("warDay").intValue = node.day;
                btnSo.FindProperty("kauravaPath").boolValue = node.kaurava;
                btnSo.ApplyModifiedPropertiesWithoutUndo();
            }

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_MenuTheme.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/CampaignMap.unity");
        }

        /// <summary>
        /// Runs all data generators and scene builders in sequence for a complete one-click project build.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Everything (Data + All Scenes)")]
        public static void BuildEverything()
        {
            SceneBuildHelper.EnsureTags("Enemy", "Boss");
            CampaignDataGenerator.GenerateAllDataAssets();
            StoryDialogueGenerator.GenerateStoryAssets();
            PrefabAndAudioWiringBuilder.BuildPrefabsAndWireAudio();
            BootSceneBuilder.BuildBootScene();
            SceneBuilders_MenusAndStory.BuildMenuScenes();
            SceneBuilders_MenusAndStory.BuildTournamentScene();
            SceneBuilders_MenusAndStory.BuildSwayamvaraScene();
            SceneBuilders_MenusAndStory.BuildCourtScene();
            SceneBuilders_MenusAndStory.BuildIndrakilaScene();
            BuildBattlefieldScene();
            BuildChakravyuhaScene();
            SceneBuilders_MenusAndStory.BuildGitaScene();
            BuildKarnaDuelScene();
            BuildMaceDuelScene();
            SceneBuilders_MenusAndStory.BuildEndingScenes();
            BuildCampaignMapScene();
            PrefabAndAudioWiringBuilder.BuildCreditsScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Kurukshetra] All data assets, prefabs, audio wiring, and all scenes built and registered.");
        }

        private static GameObject SpawnPlayableHero(Vector3 pos, string heroId = "Arjuna")
        {
            GameObject heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Heroes/Hero_{heroId}.prefab");
            GameObject hero;
            if (heroPrefab != null)
            {
                hero = (GameObject)PrefabUtility.InstantiatePrefab(heroPrefab);
                hero.name = "HeroPlayer";
                hero.tag = "Player";
                hero.transform.position = pos;
            }
            else
            {
                hero = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                hero.name = "HeroPlayer";
                hero.tag = "Player";
                hero.transform.position = pos;

                Object.DestroyImmediate(hero.GetComponent<CapsuleCollider>());
                var cc = hero.AddComponent<CharacterController>();
                cc.height = 2f;
                cc.radius = 0.4f;

                hero.AddComponent<HeroHealth>();
                hero.AddComponent<HitFeedback>();
                hero.AddComponent<WeaponController>();
                hero.AddComponent<AstraController>();
                hero.AddComponent<ThirdPersonPlayerController>();
            }

            if (Camera.main != null)
            {
                ThirdPersonCameraRig rig = Camera.main.gameObject.AddComponent<ThirdPersonCameraRig>();
                rig.SetTarget(hero.transform);
            }

            return hero;
        }

        private static WaveSpawner CreateWaveSpawner(Vector3[] points)
        {
            var root = new GameObject("WaveSpawner");
            WaveSpawner spawner = root.AddComponent<WaveSpawner>();
            var transforms = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var pt = new GameObject($"KauravaSpawn_{i + 1}");
                pt.transform.SetParent(root.transform);
                pt.transform.position = points[i];
                transforms[i] = pt.transform;
            }

            var so = new SerializedObject(spawner);
            SerializedProperty arr = so.FindProperty("spawnPoints");
            arr.arraySize = transforms.Length;
            for (int i = 0; i < transforms.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = transforms[i];

            SerializedProperty daysProp = so.FindProperty("warDays");
            daysProp.ClearArray();
            for (int d = 1; d <= 18; d++)
            {
                DayData dd = AssetDatabase.LoadAssetAtPath<DayData>($"Assets/ScriptableObjects/Days/Day_{d:D2}.asset");
                if (dd != null)
                {
                    int idx = daysProp.arraySize;
                    daysProp.InsertArrayElementAtIndex(idx);
                    daysProp.GetArrayElementAtIndex(idx).objectReferenceValue = dd;
                }
            }

            so.FindProperty("fallbackEnemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemies/Enemy_Infantry.prefab");
            so.ApplyModifiedPropertiesWithoutUndo();
            return spawner;
        }

        private static BattleHUD CreateBattleHud(GameObject hero, WaveSpawner spawner)
        {
            Canvas canvas = SceneBuildHelper.CreateCanvas("BattleHUDCanvas");
            BattleHUD hud = canvas.gameObject.AddComponent<BattleHUD>();

            Image hudPortrait = SceneBuildHelper.CreatePortraitMedallion(canvas.transform, "HudPortrait", "Assets/Art/UI/Portraits/Portrait_Arjuna.png", new Vector2(0f, 1f), new Vector2(68f, -68f), 104f);
            Slider hp = SceneBuildHelper.CreateSlider(canvas.transform, "HealthBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(286f, -44f), new Vector2(310f, 24f), new Color(0.78f, 0.14f, 0.12f));
            Slider dharma = SceneBuildHelper.CreateSlider(canvas.transform, "DharmaBar", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(286f, -78f), new Vector2(310f, 18f), new Color(0.90f, 0.72f, 0.20f));
            Text astraTxt = SceneBuildHelper.CreateText(canvas.transform, "AstraText", "Brahmastra (Q)", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(180f, 40f), new Vector2(320f, 40f), 20, TextAnchor.MiddleLeft);
            Text waveTxt = SceneBuildHelper.CreateText(canvas.transform, "WaveText", "Wave 1", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -34f), new Vector2(200f, 40f), 22, TextAnchor.MiddleRight);

            GameObject pausePanel = CreateChoicePopup(canvas.transform, "PausePanel", "PAUSED");
            Button resumeBtn = SceneBuildHelper.CreateButton(pausePanel.transform, "ResumeBtn", "Resume", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 44f));
            Button menuBtn = SceneBuildHelper.CreateButton(pausePanel.transform, "MenuBtn", "Main Menu", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(200f, 44f));

            GameObject victoryPanel = CreateChoicePopup(canvas.transform, "VictoryPanel", "VICTORY — DAY CLEARED");
            Button vMapBtn = SceneBuildHelper.CreateButton(victoryPanel.transform, "VictoryMapBtn", "Campaign Map", new Vector2(0.32f, 0.25f), new Vector2(0.32f, 0.25f), Vector2.zero, new Vector2(220f, 48f));
            Button vMenuBtn = SceneBuildHelper.CreateButton(victoryPanel.transform, "VictoryMenuBtn", "Main Menu", new Vector2(0.68f, 0.25f), new Vector2(0.68f, 0.25f), Vector2.zero, new Vector2(220f, 48f));

            GameObject defeatPanel = CreateChoicePopup(canvas.transform, "DefeatPanel", "DEFEATED");
            Button dMenuBtn = SceneBuildHelper.CreateButton(defeatPanel.transform, "DefeatMenuBtn", "Main Menu", new Vector2(0.5f, 0.25f), new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(220f, 44f));

            var so = new SerializedObject(hud);
            so.FindProperty("heroHealth").objectReferenceValue = hero.GetComponent<HeroHealth>();
            so.FindProperty("astraController").objectReferenceValue = hero.GetComponent<AstraController>();
            so.FindProperty("waveSpawner").objectReferenceValue = spawner;
            so.FindProperty("healthSlider").objectReferenceValue = hp;
            so.FindProperty("dharmaSlider").objectReferenceValue = dharma;
            so.FindProperty("astraStatusText").objectReferenceValue = astraTxt;
            so.FindProperty("waveCounterText").objectReferenceValue = waveTxt;
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("victoryPanel").objectReferenceValue = victoryPanel;
            so.FindProperty("defeatPanel").objectReferenceValue = defeatPanel;
            so.FindProperty("heroPortraitImage").objectReferenceValue = hudPortrait;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(resumeBtn.onClick, hud.TogglePause);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, hud.ReturnToMenu);
            UnityEventTools.AddPersistentListener(vMapBtn.onClick, hud.OpenCampaignMap);
            UnityEventTools.AddPersistentListener(vMenuBtn.onClick, hud.ReturnToMenu);
            UnityEventTools.AddPersistentListener(dMenuBtn.onClick, hud.ReturnToMenu);
            return hud;
        }

        private static GameObject CreateChoicePopup(Transform parent, string name, string title)
        {
            var panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            var img = panel.AddComponent<Image>();
            SceneBuildHelper.ApplyFrame(img, "Assets/Art/UI/Frames/Frame_Panel.png", new Color(0.08f, 0.05f, 0.04f, 0.92f), true);
            var rect = img.rectTransform;
            rect.anchorMin = new Vector2(0.25f, 0.3f);
            rect.anchorMax = new Vector2(0.75f, 0.7f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            SceneBuildHelper.CreateText(panel.transform, "Title", title, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(720f, 50f), 26);
            panel.SetActive(false);
            return panel;
        }

        private static void CreateBoundaryWalls(Transform parent, float halfExtent)
        {
            (Vector3 pos, Vector3 scale)[] walls =
            {
                (new Vector3(0f, 3f, halfExtent), new Vector3(halfExtent * 2f, 6f, 1f)),
                (new Vector3(0f, 3f, -halfExtent), new Vector3(halfExtent * 2f, 6f, 1f)),
                (new Vector3(halfExtent, 3f, 0f), new Vector3(1f, 6f, halfExtent * 2f)),
                (new Vector3(-halfExtent, 3f, 0f), new Vector3(1f, 6f, halfExtent * 2f))
            };

            for (int i = 0; i < walls.Length; i++)
            {
                var wall = new GameObject($"BoundaryWall_{i}");
                wall.transform.SetParent(parent);
                wall.transform.position = walls[i].pos;
                var box = wall.AddComponent<BoxCollider>();
                box.size = walls[i].scale;
            }
        }

        private static void ConfigureGoldenHourLighting()
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.76f, 0.58f, 0.40f);
            RenderSettings.fogDensity = 0.008f;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.82f, 0.56f);
                sun.intensity = 1.6f;
                sun.transform.rotation = Quaternion.Euler(22f, -38f, 0f);
            }
        }
    }
}
