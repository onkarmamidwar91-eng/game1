using Kurukshetra.Combat;
using Kurukshetra.Core;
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
    /// Editor builders for Menu, HeroSelect, Tournament, Swayamvara, Court, Indrakila, Gita, and Ending scenes.
    /// </summary>
    public static class SceneBuilders_MenusAndStory
    {
        /// <summary>
        /// Builds MainMenu.unity and HeroSelect.unity with Blender dais/banner/lamp props and HeroData integration.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Menu Scenes")]
        public static void BuildMenuScenes()
        {
            BuildMainMenu();
            BuildHeroSelect();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Builds TournamentGrounds.unity for Chapter 1.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Tournament Scene")]
        public static void BuildTournamentScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.82f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.008f;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.78f, 0.50f);
                sun.intensity = 1.6f;
                sun.transform.rotation = Quaternion.Euler(18f, -40f, 0f);
            }

            GameObject arena = SceneBuildHelper.PlaceModel("Tournament_Arena", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.EnsureMeshColliders(arena);

            GameObject arjunaPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Heroes/Hero_Arjuna.prefab");
            GameObject playerObj = arjunaPrefab != null
                ? (GameObject)PrefabUtility.InstantiatePrefab(arjunaPrefab)
                : SceneBuildHelper.PlaceModel("Hero_Arjuna", new Vector3(-2.6f, 0f, -1.5f), Quaternion.Euler(0f, 90f, 0f));
            playerObj.transform.SetPositionAndRotation(new Vector3(-2.6f, 0.05f, -1.5f), Quaternion.Euler(0f, 90f, 0f));

            GameObject karnaObj = SceneBuildHelper.PlaceModel("Hero_Karna", new Vector3(2.6f, 0f, -1.5f), Quaternion.Euler(0f, -90f, 0f));
            var kCol = karnaObj.AddComponent<CapsuleCollider>();
            kCol.center = new Vector3(0f, 1f, 0f);
            kCol.height = 2f;
            kCol.radius = 0.5f;
            TargetDummy karnaDummy = karnaObj.AddComponent<TargetDummy>();

            SceneBuildHelper.PlaceModel("TorchStand", new Vector3(-5.2f, 0f, 1.5f), Quaternion.identity);
            SceneBuildHelper.PlaceModel("TorchStand", new Vector3(5.2f, 0f, 1.5f), Quaternion.identity);

            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 2.3f, -8.5f), Quaternion.Euler(8f, 0f, 0f));
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            DialogueUI dlg = CreateDialogueBox(canvas.transform, "Assets/Story/Dialogue_Ch1_Tournament.asset");
            Text status = SceneBuildHelper.CreateText(canvas.transform, "StatusText", "Chapter 1: Tournament of Hastinapura", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1050f, 54f), 26);
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "NextChapterBtn", "Proceed to Swayamvara >", new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(320f, 54f));

            var ctrlObj = new GameObject("TournamentController");
            TournamentController ctrl = ctrlObj.AddComponent<TournamentController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("dialogueUI").objectReferenceValue = dlg;
            so.FindProperty("tournamentDialogue").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/Story/Dialogue_Ch1_Tournament.asset");
            so.FindProperty("statusText").objectReferenceValue = status;
            so.FindProperty("karnaTarget").objectReferenceValue = karnaDummy;
            so.FindProperty("nextChapterButtonObj").objectReferenceValue = nextBtn.gameObject;
            so.FindProperty("playerRoot").objectReferenceValue = playerObj;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(nextBtn.onClick, ctrl.ProceedToSwayamvara);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_MenuTheme.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/TournamentGrounds.unity");
        }

        /// <summary>
        /// Builds SwayamvaraHall.unity for Chapter 2.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Swayamvara Scene")]
        public static void BuildSwayamvaraScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject hall = SceneBuildHelper.PlaceModel("Swayamvara_Hall", Vector3.zero, Quaternion.identity);
            Transform target = hall.transform.Find("Swayamvara_RotatingTarget");
            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 2.2f, -8.5f), Quaternion.Euler(-16f, 0f, 0f));
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            Text prompt = SceneBuildHelper.CreateText(canvas.transform, "PromptText", "Swayamvara of Panchala", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(1080f, 64f), 26);
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "NextCourtBtn", "Proceed to Hastinapura Court >", new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(360f, 54f));

            var ctrlObj = new GameObject("SwayamvaraController");
            SwayamvaraController ctrl = ctrlObj.AddComponent<SwayamvaraController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("rotatingTarget").objectReferenceValue = target;
            so.FindProperty("promptText").objectReferenceValue = prompt;
            so.FindProperty("nextButtonObj").objectReferenceValue = nextBtn.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(nextBtn.onClick, ctrl.ProceedToCourt);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_MenuTheme.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/SwayamvaraHall.unity");
        }

        /// <summary>
        /// Builds HastinapuraCourt.unity for Chapters 3, 5 (Virata), and 6 (Peace Mission).
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Court Scene")]
        public static void BuildCourtScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SceneBuildHelper.PlaceModel("Court_Hall", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.PlaceModel("Court_DiceTable", Vector3.zero, Quaternion.identity);
            SceneBuildHelper.PlaceModel("Court_Mannequin", new Vector3(-2.5f, 0f, 1.5f), Quaternion.Euler(0f, 120f, 0f));
            SceneBuildHelper.PlaceModel("Court_Mannequin", new Vector3(2.5f, 0f, 1.5f), Quaternion.Euler(0f, -120f, 0f));

            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(new Vector3(-7f, 3.2f, -6f), Quaternion.Euler(14f, 45f, 0f));
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            DialogueUI dlg = CreateDialogueBox(canvas.transform, "Assets/Story/Dialogue_Ch3_DiceHall.asset");
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "NextIndrakilaBtn", "Proceed to Indrakila Forest >", new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(360f, 54f));

            var progObj = new GameObject("StoryDialogueProgression");
            StoryDialogueProgression prog = progObj.AddComponent<StoryDialogueProgression>();
            var pSo = new SerializedObject(prog);
            pSo.FindProperty("dialogueUI").objectReferenceValue = dlg;
            pSo.FindProperty("chapterNumber").intValue = 3;
            pSo.FindProperty("nextSceneName").stringValue = "IndrakilaForest";
            pSo.FindProperty("continueButtonObj").objectReferenceValue = nextBtn.gameObject;
            pSo.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(nextBtn.onClick, prog.ProceedNext);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_GitaInterlude.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/HastinapuraCourt.unity");
        }

        /// <summary>
        /// Builds IndrakilaForest.unity for Chapter 4.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Indrakila Scene")]
        public static void BuildIndrakilaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SceneBuildHelper.PlaceModel("Indrakila_Clearing", Vector3.zero, Quaternion.identity);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.58f, 0.68f, 0.72f);
            RenderSettings.fogDensity = 0.015f;

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            Text info = SceneBuildHelper.CreateText(canvas.transform, "InstructionText", "Indrakila Forest", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -45f), new Vector2(1080f, 64f), 26);
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "NextMapBtn", "Return to Campaign Map >", new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), Vector2.zero, new Vector2(320f, 54f));

            var ctrlObj = new GameObject("IndrakilaController");
            IndrakilaController ctrl = ctrlObj.AddComponent<IndrakilaController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("instructionText").objectReferenceValue = info;
            so.FindProperty("nextButtonObj").objectReferenceValue = nextBtn.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(nextBtn.onClick, ctrl.ProceedToCampaignMap);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_GitaInterlude.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/IndrakilaForest.unity");
        }

        /// <summary>
        /// Builds GitaChariot.unity for Chapter 7.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Gita Scene")]
        public static void BuildGitaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject chariot = SceneBuildHelper.PlaceModel("Gita_Chariot", Vector3.zero, Quaternion.identity);

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            DialogueUI dlg = CreateDialogueBox(canvas.transform, "Assets/Story/Dialogue_Ch7_Gita.asset");

            var ctrlObj = new GameObject("GitaInterludeController");
            GitaInterludeController ctrl = ctrlObj.AddComponent<GitaInterludeController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("chariotCenter").objectReferenceValue = chariot.transform;
            so.FindProperty("dialogueUI").objectReferenceValue = dlg;
            so.FindProperty("gitaDialogue").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DialogueData>("Assets/Story/Dialogue_Ch7_Gita.asset");
            so.ApplyModifiedPropertiesWithoutUndo();

            Button skipBtn = SceneBuildHelper.CreateButton(canvas.transform, "SkipButton", "Skip Interlude", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -40f), new Vector2(180f, 44f));
            UnityEventTools.AddPersistentListener(skipBtn.onClick, ctrl.SkipInterlude);

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_GitaInterlude.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/GitaChariot.unity");
        }

        /// <summary>
        /// Builds AftermathEndings.unity for Act III (Silence After, Coronation, and Great Journey).
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Ending Scenes")]
        public static void BuildEndingScenes()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject himalaya = SceneBuildHelper.PlaceModel("Himalaya_Path", new Vector3(0f, 0f, 0f), Quaternion.identity);

            Canvas canvas = SceneBuildHelper.CreateCanvas();
            Text title = SceneBuildHelper.CreateText(canvas.transform, "EndingTitle", "Act III — The Crown of Ash", new Vector2(0.5f, 0.8f), new Vector2(0.5f, 0.8f), Vector2.zero, new Vector2(900f, 60f), 36);
            Text body = SceneBuildHelper.CreateText(canvas.transform, "EndingSummary", "", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 180f), 24);
            Button menuBtn = SceneBuildHelper.CreateButton(canvas.transform, "ReturnMenuButton", "Return to Main Menu", new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(260f, 52f));

            var ctrlObj = new GameObject("EndingSceneController");
            EndingSceneController ctrl = ctrlObj.AddComponent<EndingSceneController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("endingTitleText").objectReferenceValue = title;
            so.FindProperty("endingSummaryText").objectReferenceValue = body;
            so.FindProperty("himalayaWalkGroup").objectReferenceValue = himalaya;
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(menuBtn.onClick, ctrl.ReturnToMainMenu);
            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_MenuTheme.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/AftermathEndings.unity");
        }

        private static void BuildMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.24f, 0.14f, 0.09f);
            RenderSettings.fogDensity = 0.018f;
            Light sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1.0f, 0.72f, 0.42f);
                sun.intensity = 1.4f;
                sun.transform.rotation = Quaternion.Euler(14f, -35f, 0f);
            }

            SceneBuildHelper.PlaceModel("GroundTile_A", new Vector3(0f, 0f, 4f), Quaternion.identity);
            SceneBuildHelper.PlaceModel("Menu_Banner", new Vector3(-3.4f, 0f, 4.2f), Quaternion.Euler(0f, 18f, 0f));
            SceneBuildHelper.PlaceModel("TorchStand", new Vector3(3.3f, 0f, 4.2f), Quaternion.identity);
            SceneBuildHelper.PlaceModel("Menu_OilLamps", new Vector3(3.3f, 2.35f, 4.2f), Quaternion.identity);
            SceneBuildHelper.PlaceModel("DistantRidge", new Vector3(0f, 0f, 24f), Quaternion.identity);

            var lampLightObj = new GameObject("LampWarmLight");
            lampLightObj.transform.position = new Vector3(3.1f, 2.1f, 3.8f);
            Light lampLight = lampLightObj.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.color = new Color(1.0f, 0.62f, 0.24f);
            lampLight.intensity = 4.5f;
            lampLight.range = 10f;

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.14f, 0.09f, 0.07f);
                Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 1.85f, -5.2f), Quaternion.Euler(3f, 0f, 0f));
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas("MainMenuCanvas");
            SceneBuildHelper.CreateFullScreenBackdrop(canvas.transform, "Assets/Art/UI/KeyArt/KeyArt_MainMenu.png", new Color(0.90f, 0.86f, 0.82f, 1f));
            MainMenuUI menu = canvas.gameObject.AddComponent<MainMenuUI>();

            var menuCard = new GameObject("MenuPanel");
            menuCard.transform.SetParent(canvas.transform, false);
            var cardImg = menuCard.AddComponent<Image>();
            SceneBuildHelper.ApplyFrame(cardImg, "Assets/Art/UI/Frames/Frame_Panel.png", new Color(0.06f, 0.04f, 0.03f, 0.78f), true);
            var cardRect = cardImg.rectTransform;
            cardRect.anchorMin = new Vector2(0.37f, 0.16f);
            cardRect.anchorMax = new Vector2(0.63f, 0.69f);
            cardRect.offsetMin = Vector2.zero;
            cardRect.offsetMax = Vector2.zero;

            Sprite crest = SceneBuildHelper.LoadSprite("Assets/Art/UI/Frames/Crest_Kurukshetra.png");
            if (crest != null)
            {
                var crestObj = new GameObject("TitleCrest");
                crestObj.transform.SetParent(canvas.transform, false);
                var cImg = crestObj.AddComponent<Image>();
                cImg.sprite = crest;
                cImg.preserveAspect = true;
                cImg.raycastTarget = false;
                cImg.rectTransform.anchorMin = new Vector2(0.5f, 0.91f);
                cImg.rectTransform.anchorMax = new Vector2(0.5f, 0.91f);
                cImg.rectTransform.sizeDelta = new Vector2(480f, 135f);
            }

            Text titleTxt = SceneBuildHelper.CreateText(canvas.transform, "Title", "KURUKSHETRA: CLASH OF HEROES", new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(1240f, 76f), 50);
            titleTxt.color = new Color(0.99f, 0.86f, 0.46f, 1f);
            Button playBtn = SceneBuildHelper.CreateButton(canvas.transform, "PlayButton", "Play", new Vector2(0.5f, 0.61f), new Vector2(0.5f, 0.61f), Vector2.zero, new Vector2(320f, 54f));
            Button contBtn = SceneBuildHelper.CreateButton(canvas.transform, "ContinueButton", "Continue", new Vector2(0.5f, 0.515f), new Vector2(0.5f, 0.515f), Vector2.zero, new Vector2(320f, 54f));
            Button chapBtn = SceneBuildHelper.CreateButton(canvas.transform, "ChapterSelectButton", "Campaign Map", new Vector2(0.5f, 0.42f), new Vector2(0.5f, 0.42f), Vector2.zero, new Vector2(320f, 54f));
            Button setBtn = SceneBuildHelper.CreateButton(canvas.transform, "SettingsButton", "Settings", new Vector2(0.5f, 0.325f), new Vector2(0.5f, 0.325f), Vector2.zero, new Vector2(320f, 54f));
            Button quitBtn = SceneBuildHelper.CreateButton(canvas.transform, "QuitButton", "Quit", new Vector2(0.5f, 0.23f), new Vector2(0.5f, 0.23f), Vector2.zero, new Vector2(320f, 54f));

            var settingsPanel = new GameObject("SettingsPanel");
            settingsPanel.transform.SetParent(canvas.transform, false);
            var sImg = settingsPanel.AddComponent<Image>();
            SceneBuildHelper.ApplyFrame(sImg, "Assets/Art/UI/Frames/Frame_Panel.png", new Color(0.08f, 0.06f, 0.05f, 0.94f), true);
            var sRect = sImg.rectTransform;
            sRect.anchorMin = new Vector2(0.25f, 0.2f);
            sRect.anchorMax = new Vector2(0.75f, 0.8f);
            sRect.offsetMin = Vector2.zero;
            sRect.offsetMax = Vector2.zero;
            SettingsUI settingsUI = settingsPanel.AddComponent<SettingsUI>();
            Slider master = SceneBuildHelper.CreateSlider(settingsPanel.transform, "MasterVolume", new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), Vector2.zero, new Vector2(360f, 24f), Color.yellow);
            master.interactable = true;
            var sSo = new SerializedObject(settingsUI);
            sSo.FindProperty("masterSlider").objectReferenceValue = master;
            sSo.ApplyModifiedPropertiesWithoutUndo();
            Button closeSet = SceneBuildHelper.CreateButton(settingsPanel.transform, "CloseSettings", "Save & Close", new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), Vector2.zero, new Vector2(200f, 44f));
            UnityEventTools.AddPersistentListener(closeSet.onClick, settingsUI.ApplyAndSave);
            UnityEventTools.AddBoolPersistentListener(closeSet.onClick, menu.ToggleSettings, false);
            settingsPanel.SetActive(false);

            var mSo = new SerializedObject(menu);
            mSo.FindProperty("firstSelectedButton").objectReferenceValue = playBtn;
            mSo.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            mSo.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(playBtn.onClick, menu.Play);
            UnityEventTools.AddPersistentListener(contBtn.onClick, menu.ContinueGame);
            UnityEventTools.AddPersistentListener(chapBtn.onClick, menu.OpenChapterSelect);
            UnityEventTools.AddBoolPersistentListener(setBtn.onClick, menu.ToggleSettings, true);
            UnityEventTools.AddPersistentListener(quitBtn.onClick, menu.QuitGame);

            SceneBuildHelper.AddSceneMusic("Assets/Audio/Music_MenuTheme.wav");
            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/MainMenu.unity");
        }

        private static void BuildHeroSelect()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SceneBuildHelper.PlaceModel("Hero_Dais", Vector3.zero, Quaternion.identity);

            var ringPivot = new GameObject("HeroRingPivot");
            ringPivot.transform.position = new Vector3(0f, 0.4f, 0f);
            string[] heroIds = { "Arjuna", "Karna", "Bhima", "Abhimanyu", "Nakula", "Yudhishthira" };
            for (int i = 0; i < heroIds.Length; i++)
            {
                float ang = (Mathf.PI * 2f * i) / heroIds.Length;
                float deg = ang * Mathf.Rad2Deg;
                Vector3 slotPos = new Vector3(Mathf.Sin(ang) * 1.15f, -0.01f, -Mathf.Cos(ang) * 1.15f);
                Quaternion slotRot = Quaternion.Euler(0f, -deg + 180f, 0f);
                GameObject modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Models/Hero_{heroIds[i]}.fbx");
                GameObject slotObj;
                if (modelPrefab != null)
                {
                    slotObj = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab);
                    slotObj.transform.SetParent(ringPivot.transform, false);
                    slotObj.transform.localPosition = slotPos;
                    slotObj.transform.localRotation = slotRot;
                    slotObj.transform.localScale = Vector3.one * 0.72f;
                }
                else
                {
                    slotObj = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    slotObj.transform.SetParent(ringPivot.transform, false);
                    slotObj.transform.localPosition = slotPos + Vector3.up * 0.65f;
                    slotObj.transform.localScale = Vector3.one * 0.65f;
                }
                slotObj.name = $"HeroSlot_{heroIds[i]}";
            }

            if (Camera.main != null)
            {
                Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 2.2f, -4.5f), Quaternion.Euler(14f, 0f, 0f));
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas("HeroSelectCanvas");
            HeroSelectUI ui = canvas.gameObject.AddComponent<HeroSelectUI>();

            var headerBox = new GameObject("HeaderPanel");
            headerBox.transform.SetParent(canvas.transform, false);
            var hImg = headerBox.AddComponent<Image>();
            SceneBuildHelper.ApplyFrame(hImg, "Assets/Art/UI/Frames/Frame_Panel.png", new Color(0.08f, 0.05f, 0.04f, 0.85f), true);
            hImg.rectTransform.anchorMin = new Vector2(0.24f, 0.77f);
            hImg.rectTransform.anchorMax = new Vector2(0.76f, 0.96f);
            hImg.rectTransform.offsetMin = Vector2.zero;
            hImg.rectTransform.offsetMax = Vector2.zero;

            Image portraitImg = SceneBuildHelper.CreatePortraitMedallion(canvas.transform, "HeroPortraitMedallion", "Assets/Art/UI/Portraits/Portrait_Arjuna.png", new Vector2(0.12f, 0.52f), Vector2.zero, 240f);
            Text nameTxt = SceneBuildHelper.CreateText(canvas.transform, "HeroNameText", "Arjuna", new Vector2(0.5f, 0.90f), new Vector2(0.5f, 0.90f), Vector2.zero, new Vector2(760f, 50f), 36);
            Text statsTxt = SceneBuildHelper.CreateText(canvas.transform, "HeroStatsText", "", new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(820f, 90f), 24);
            Text lockTxt = SceneBuildHelper.CreateText(canvas.transform, "LockText", "Unlocked", new Vector2(0.5f, 0.27f), new Vector2(0.5f, 0.27f), Vector2.zero, new Vector2(460f, 40f), 22);
            Button prevBtn = SceneBuildHelper.CreateButton(canvas.transform, "PrevHero", "< Prev", new Vector2(0.2f, 0.15f), new Vector2(0.2f, 0.15f), Vector2.zero, new Vector2(180f, 54f));
            Button confirmBtn = SceneBuildHelper.CreateButton(canvas.transform, "ConfirmHero", "Enter Battle", new Vector2(0.5f, 0.15f), new Vector2(0.5f, 0.15f), Vector2.zero, new Vector2(260f, 58f));
            Button nextBtn = SceneBuildHelper.CreateButton(canvas.transform, "NextHero", "Next >", new Vector2(0.8f, 0.15f), new Vector2(0.8f, 0.15f), Vector2.zero, new Vector2(180f, 54f));

            var so = new SerializedObject(ui);
            so.FindProperty("daisRingPivot").objectReferenceValue = ringPivot.transform;
            so.FindProperty("heroNameText").objectReferenceValue = nameTxt;
            so.FindProperty("statsText").objectReferenceValue = statsTxt;
            so.FindProperty("lockStatusText").objectReferenceValue = lockTxt;
            so.FindProperty("confirmButton").objectReferenceValue = confirmBtn;
            so.FindProperty("heroPortraitImage").objectReferenceValue = portraitImg;

            SerializedProperty listProp = so.FindProperty("heroes");
            listProp.ClearArray();
            for (int i = 0; i < heroIds.Length; i++)
            {
                HeroData hd = AssetDatabase.LoadAssetAtPath<HeroData>($"Assets/ScriptableObjects/Heroes/{heroIds[i]}.asset");
                if (hd != null)
                {
                    int idx = listProp.arraySize;
                    listProp.InsertArrayElementAtIndex(idx);
                    listProp.GetArrayElementAtIndex(idx).objectReferenceValue = hd;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(prevBtn.onClick, ui.PreviousHero);
            UnityEventTools.AddPersistentListener(nextBtn.onClick, ui.NextHero);
            UnityEventTools.AddPersistentListener(confirmBtn.onClick, ui.ConfirmHero);

            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/HeroSelect.unity");
        }

        private static DialogueUI CreateDialogueBox(Transform canvasRoot, string defaultDialoguePath)
        {
            var panel = new GameObject("DialoguePanel");
            panel.transform.SetParent(canvasRoot, false);
            var img = panel.AddComponent<Image>();
            SceneBuildHelper.ApplyFrame(img, "Assets/Art/UI/Frames/Frame_Dialogue.png", new Color(0.08f, 0.05f, 0.04f, 0.90f), true);
            var rect = img.rectTransform;
            rect.anchorMin = new Vector2(0.08f, 0.04f);
            rect.anchorMax = new Vector2(0.92f, 0.34f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Text speaker = SceneBuildHelper.CreateText(panel.transform, "SpeakerText", "Sanjaya", new Vector2(0.04f, 0.76f), new Vector2(0.6f, 0.94f), Vector2.zero, Vector2.zero, 28, TextAnchor.MiddleLeft);
            speaker.color = new Color(0.98f, 0.82f, 0.44f, 1f);
            speaker.rectTransform.offsetMin = Vector2.zero;
            speaker.rectTransform.offsetMax = Vector2.zero;

            Text body = SceneBuildHelper.CreateText(panel.transform, "BodyText", "", new Vector2(0.04f, 0.24f), new Vector2(0.96f, 0.74f), Vector2.zero, Vector2.zero, 25, TextAnchor.UpperLeft);
            body.rectTransform.offsetMin = Vector2.zero;
            body.rectTransform.offsetMax = Vector2.zero;

            var choiceContainer = new GameObject("ChoiceContainer");
            choiceContainer.transform.SetParent(panel.transform, false);
            var cRect = choiceContainer.AddComponent<RectTransform>();
            cRect.anchorMin = new Vector2(0.04f, 0.05f);
            cRect.anchorMax = new Vector2(0.75f, 0.24f);
            cRect.offsetMin = Vector2.zero;
            cRect.offsetMax = Vector2.zero;
            var layout = choiceContainer.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12f;

            Button contBtn = SceneBuildHelper.CreateButton(panel.transform, "ContinueButton", "Continue >", new Vector2(0.88f, 0.14f), new Vector2(0.88f, 0.14f), Vector2.zero, new Vector2(200f, 48f));

            DialogueUI dlg = panel.AddComponent<DialogueUI>();
            var so = new SerializedObject(dlg);
            so.FindProperty("speakerText").objectReferenceValue = speaker;
            so.FindProperty("bodyText").objectReferenceValue = body;
            so.FindProperty("continueButton").objectReferenceValue = contBtn;
            so.FindProperty("choiceContainer").objectReferenceValue = choiceContainer.transform;
            so.FindProperty("defaultConversation").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DialogueData>(defaultDialoguePath);
            Sprite btnSprite = SceneBuildHelper.LoadSprite("Assets/Art/UI/Frames/Frame_Button.png");
            if (btnSprite != null) so.FindProperty("choiceButtonSprite").objectReferenceValue = btnSprite;
            so.FindProperty("choiceFont").objectReferenceValue = SceneBuildHelper.GetReleaseFont(true);
            so.ApplyModifiedPropertiesWithoutUndo();

            UnityEventTools.AddPersistentListener(contBtn.onClick, dlg.AdvanceOrSkip);
            return dlg;
        }
    }
}
