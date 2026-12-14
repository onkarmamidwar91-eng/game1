using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Builds the Test Weapon Range and Astra Test Scene along with placeholder WeaponData and AstraData assets.
    /// </summary>
    public static class WeaponAndAstraTestBuilder
    {
        private const string WeaponRangePath = "Assets/Scenes/TestWeaponRange.unity";
        private const string AstraTestPath = "Assets/Scenes/TestAstraRange.unity";

        /// <summary>
        /// Creates Assets/Scenes/TestWeaponRange.unity with target dummies and a runtime weapon swap HUD.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Create Test Weapon Range")]
        public static void CreateTestWeaponRange()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildTestGround();

            GameObject hero = BuildTestHero();
            WeaponController wc = hero.GetComponent<WeaponController>();

            WeaponData gandiva = GetOrCreateWeaponAsset("Gandiva", WeaponType.Bow, 20, 60, 1.2f, 30f, WeaponSocket.LeftHand);
            WeaponData gada = GetOrCreateWeaponAsset("Gada", WeaponType.Mace, 25, 80, 0.9f, 3f, WeaponSocket.RightHand);
            WeaponData khadga = GetOrCreateWeaponAsset("Khadga", WeaponType.Sword, 14, 35, 1.6f, 2.2f, WeaponSocket.RightHand);
            wc.Equip(gandiva);

            SpawnDummyRow(new[] { 4f, 8f, 14f });
            CreateWeaponSwapHud(wc, new[] { gandiva, gada, khadga });
            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, WeaponRangePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kurukshetra] Test Weapon Range created at " + WeaponRangePath);
        }

        /// <summary>
        /// Creates Assets/Scenes/TestAstraRange.unity with dummies at staggered distances for Astra testing.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Create Astra Test Scene")]
        public static void CreateAstraTestScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildTestGround();

            var core = new GameObject("TestCoreSystems");
            core.AddComponent<DharmaManager>();
            core.AddComponent<AudioManager>();
            core.AddComponent<InputManager>();

            GameObject hero = BuildTestHero();
            AstraController astraCtrl = hero.GetComponent<AstraController>();
            AstraData brahmastra = GetOrCreateAstraAsset("Brahmastra", 60f, 2f, 0f, 1);
            astraCtrl.EquipAstra(brahmastra, "Arjuna");

            SpawnDummyRow(new[] { 6f, 14f, 24f, 36f });
            CreateEventSystem();

            EditorSceneManager.SaveScene(scene, AstraTestPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Kurukshetra] Astra Test Scene created at " + AstraTestPath);
        }

        private static void BuildTestGround()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "TestRangeGround";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
        }

        private static GameObject BuildTestHero()
        {
            GameObject hero = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            hero.name = "TestHero";
            hero.transform.position = new Vector3(0f, 1f, 0f);
            hero.AddComponent<HitFeedback>();

            var rightHand = new GameObject("RightHandSocket");
            rightHand.transform.SetParent(hero.transform, false);
            rightHand.transform.localPosition = new Vector3(0.45f, 0.2f, 0.4f);

            var leftHand = new GameObject("LeftHandSocket");
            leftHand.transform.SetParent(hero.transform, false);
            leftHand.transform.localPosition = new Vector3(-0.45f, 0.2f, 0.4f);

            var back = new GameObject("BackSocket");
            back.transform.SetParent(hero.transform, false);
            back.transform.localPosition = new Vector3(0f, 0.3f, -0.35f);

            WeaponController wc = hero.AddComponent<WeaponController>();
            var so = new SerializedObject(wc);
            so.FindProperty("rightHandSocket").objectReferenceValue = rightHand.transform;
            so.FindProperty("leftHandSocket").objectReferenceValue = leftHand.transform;
            so.FindProperty("backSocket").objectReferenceValue = back.transform;
            so.ApplyModifiedPropertiesWithoutUndo();

            hero.AddComponent<AstraController>();
            return hero;
        }

        private static void SpawnDummyRow(float[] zDistances)
        {
            for (int i = 0; i < zDistances.Length; i++)
            {
                GameObject dummy = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                dummy.name = $"TargetDummy_{zDistances[i]:F0}m";
                dummy.transform.position = new Vector3(0f, 1f, zDistances[i]);
                dummy.AddComponent<TargetDummy>();
            }
        }

        private static void CreateWeaponSwapHud(WeaponController controller, WeaponData[] weapons)
        {
            var canvasObj = new GameObject("TestHudCanvas");
            var canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();

            for (int i = 0; i < weapons.Length; i++)
            {
                WeaponData weapon = weapons[i];
                var btnObj = new GameObject($"Equip_{weapon.WeaponName}");
                btnObj.transform.SetParent(canvasObj.transform, false);
                var img = btnObj.AddComponent<Image>();
                img.color = new Color(0.22f, 0.16f, 0.12f, 0.9f);
                var btn = btnObj.AddComponent<Button>();

                var rect = btnObj.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(20f + i * 170f, -20f);
                rect.sizeDelta = new Vector2(155f, 44f);

                var labelObj = new GameObject("Label");
                labelObj.transform.SetParent(btnObj.transform, false);
                var txt = labelObj.AddComponent<Text>();
                txt.text = $"Equip {weapon.WeaponName}";
                txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Color.white;
                var lRect = txt.rectTransform;
                lRect.anchorMin = Vector2.zero;
                lRect.anchorMax = Vector2.one;
                lRect.offsetMin = Vector2.zero;
                lRect.offsetMax = Vector2.zero;

                WeaponSwapButton swapBtn = btnObj.AddComponent<WeaponSwapButton>();
                var bSo = new SerializedObject(swapBtn);
                bSo.FindProperty("weaponController").objectReferenceValue = controller;
                bSo.FindProperty("weaponData").objectReferenceValue = weapon;
                bSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateEventSystem()
        {
            var eventObj = new GameObject("EventSystem");
            eventObj.AddComponent<EventSystem>();
            eventObj.AddComponent<InputSystemUIInputModule>();
        }

        private static WeaponData GetOrCreateWeaponAsset(string name, WeaponType type, int lightDmg, int heavyDmg, float speed, float range, WeaponSocket socket)
        {
            EnsureFolder("Assets/ScriptableObjects/Weapons");
            string path = $"Assets/ScriptableObjects/Weapons/{name}.asset";
            WeaponData asset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponData>();
                var so = new SerializedObject(asset);
                so.FindProperty("weaponName").stringValue = name;
                so.FindProperty("weaponType").enumValueIndex = (int)type;
                so.FindProperty("lightDamage").intValue = lightDmg;
                so.FindProperty("heavyDamage").intValue = heavyDmg;
                so.FindProperty("attackSpeed").floatValue = speed;
                so.FindProperty("range").floatValue = range;
                so.FindProperty("socket").enumValueIndex = (int)socket;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static AstraData GetOrCreateAstraAsset(string name, float cost, float charge, float minDharma, int uses)
        {
            EnsureFolder("Assets/ScriptableObjects/Astras");
            string path = $"Assets/ScriptableObjects/Astras/{name}.asset";
            AstraData asset = AssetDatabase.LoadAssetAtPath<AstraData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<AstraData>();
                var so = new SerializedObject(asset);
                so.FindProperty("astraName").stringValue = name;
                so.FindProperty("dharmaCost").floatValue = cost;
                so.FindProperty("chargeTime").floatValue = charge;
                so.FindProperty("minimumDharmaRequired").floatValue = minDharma;
                so.FindProperty("usesPerBattle").intValue = uses;
                so.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
