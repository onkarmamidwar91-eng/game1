using System.Collections.Generic;
using Kurukshetra.Core;
using Kurukshetra.Scenes;
using Kurukshetra.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Editor utility that generates the Boot scene, MainMenu placeholder scene, and registers Build Settings.
    /// </summary>
    public static class BootSceneBuilder
    {
        private const string BootScenePath = "Assets/Scenes/Boot.unity";
        private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
        private const string InputAssetPath = "Assets/Settings/KurukshetraControls.inputactions";

        /// <summary>
        /// Builds Boot.unity and a MainMenu.unity placeholder, wires CoreSystems, and updates Build Settings.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Boot Scene")]
        public static void BuildBootScene()
        {
            EnsureFolder("Assets/Scenes");
            EnsureMainMenuPlaceholder();

            Scene bootScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 1f);
            }

            CreateCoreSystems();
            CreateSplashUI();
            CreateEventSystem();

            var splashObj = new GameObject("BootSplashController");
            splashObj.AddComponent<BootSplashController>();

            EditorSceneManager.SaveScene(bootScene, BootScenePath);
            RegisterBuildScenes();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Kurukshetra] Boot scene built and registered in Build Settings.");
        }

        /// <summary>
        /// Runs quick EditMode checks for DharmaManager clamping/events and SaveSystem JSON persistence.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Verify Phase 1 Core")]
        public static void VerifyPhase1Core()
        {
            var tempObj = new GameObject("Phase1VerificationTemp");
            try
            {
                var dharma = tempObj.AddComponent<DharmaManager>();
                int eventCount = 0;
                float lastValue = -1f;
                dharma.OnChanged += v =>
                {
                    eventCount++;
                    lastValue = v;
                };

                dharma.SetValue(50f);
                eventCount = 0;
                dharma.Change(10f);
                bool singleEvent = eventCount == 1 && Mathf.Approximately(lastValue, 60f);

                dharma.Change(100f);
                bool clampedHigh = Mathf.Approximately(dharma.Value, 100f);

                dharma.Change(-200f);
                bool clampedLow = Mathf.Approximately(dharma.Value, 0f);

                var saveSystem = tempObj.AddComponent<SaveSystem>();
                saveSystem.CurrentData.furthestWarDay = 7;
                saveSystem.Save();
                SaveData reloaded = saveSystem.Load();
                bool saveRoundtrip = reloaded != null && reloaded.furthestWarDay == 7;

                Debug.Log($"[Kurukshetra] Phase 1 Check -> SingleEvent:{singleEvent}, ClampHigh:{clampedHigh}, ClampLow:{clampedLow}, SaveRoundtrip:{saveRoundtrip}");
            }
            finally
            {
                Object.DestroyImmediate(tempObj);
            }
        }

        private static void CreateCoreSystems()
        {
            var root = new GameObject("CoreSystems");
            root.AddComponent<GameManager>();
            root.AddComponent<SceneLoader>();
            root.AddComponent<DharmaManager>();
            root.AddComponent<SaveSystem>();
            root.AddComponent<AudioManager>();
            root.AddComponent<ProjectilePool>();
            InputManager inputManager = root.AddComponent<InputManager>();
            root.AddComponent<StoryManager>();

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);
            if (inputAsset != null)
            {
                var serialized = new SerializedObject(inputManager);
                serialized.FindProperty("inputActions").objectReferenceValue = inputAsset;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateSplashUI()
        {
            var canvasObj = new GameObject("SplashCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObj.AddComponent<GraphicRaycaster>();

            SceneBuildHelper.CreateFullScreenBackdrop(canvasObj.transform, "Assets/Art/UI/KeyArt/KeyArt_BootSplash.png", new Color(0.76f, 0.70f, 0.64f, 1f));

            Sprite crest = SceneBuildHelper.LoadSprite("Assets/Art/UI/Frames/Crest_Kurukshetra.png");
            if (crest != null)
            {
                var crestObj = new GameObject("CrestImage");
                crestObj.transform.SetParent(canvasObj.transform, false);
                var cImg = crestObj.AddComponent<Image>();
                cImg.sprite = crest;
                cImg.preserveAspect = true;
                cImg.rectTransform.anchorMin = new Vector2(0.5f, 0.60f);
                cImg.rectTransform.anchorMax = new Vector2(0.5f, 0.60f);
                cImg.rectTransform.sizeDelta = new Vector2(640f, 180f);
            }

            Text text = SceneBuildHelper.CreateText(canvasObj.transform, "TitleText", "KURUKSHETRA: CLASH OF HEROES", new Vector2(0.1f, 0.30f), new Vector2(0.9f, 0.48f), Vector2.zero, Vector2.zero, 56, TextAnchor.MiddleCenter);
            text.color = new Color(0.98f, 0.84f, 0.44f, 1f);
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
        }

        private static void CreateEventSystem()
        {
            var eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
            eventObj.AddComponent<InputSystemUIInputModule>();
        }

        private static void EnsureMainMenuPlaceholder()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) != null)
            {
                return;
            }

            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.11f, 0.08f, 1f);
            }

            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
        }

        private static void RegisterBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(MainMenuScenePath, true)
            };

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (existing.path != BootScenePath && existing.path != MainMenuScenePath && existing.path != "Assets/Scenes/SampleScene.unity")
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath))
            {
                return;
            }

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
