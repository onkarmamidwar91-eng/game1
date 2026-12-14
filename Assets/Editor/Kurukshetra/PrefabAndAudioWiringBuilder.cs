using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Enemies;
using Kurukshetra.Player;
using Kurukshetra.Story;
using Kurukshetra.UI;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Builds .prefab assets from Blender FBX models, wires Audio WAVs into ScriptableObjects, and creates the Credits scene.
    /// </summary>
    public static class PrefabAndAudioWiringBuilder
    {
        /// <summary>
        /// Generates Projectile, Weapon, Hero, and Enemy prefabs and links models and audio clips into ScriptableObjects.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Prefabs & Wire Audio")]
        public static void BuildPrefabsAndWireAudio()
        {
            SceneBuildHelper.ConfigureArtImporters();
            SceneBuildHelper.EnsureTags("Enemy", "Boss");
            SceneBuildHelper.EnsureFolder("Assets/Prefabs/Projectiles");
            SceneBuildHelper.EnsureFolder("Assets/Prefabs/Weapons");
            SceneBuildHelper.EnsureFolder("Assets/Prefabs/Heroes");
            SceneBuildHelper.EnsureFolder("Assets/Prefabs/Enemies");

            GameObject arrowPrefab = BuildProjectilePrefab("Arrow", "Arrow", false);
            GameObject sunArrowPrefab = BuildProjectilePrefab("SunArrow", "SunArrow", false);
            GameObject brahmaPrefab = BuildAstraPrefab("Brahmastra", "Brahmastra", typeof(BrahmastraEffect));
            GameObject pashupatiPrefab = BuildAstraPrefab("Pashupatastra", "Pashupatastra", typeof(PashupatastraEffect));
            BuildProjectilePrefab("NarayanastraArrow", "NarayanastraArrow", false);

            GameObject gandivaPrefab = BuildWeaponPrefab("Gandiva", "Gandiva", false);
            GameObject vijayaPrefab = BuildWeaponPrefab("Vijaya", "Vijaya", false);
            GameObject gadaPrefab = BuildWeaponPrefab("Gada", "Gada_Bhima", true);
            GameObject vasaviPrefab = BuildWeaponPrefab("VasaviShakti", "VasaviShakti", true);
            GameObject wheelPrefab = BuildWeaponPrefab("ChariotWheel", "ChariotWheel", true);
            GameObject khadgaPrefab = BuildWeaponPrefab("Khadga", "Khadga", true);
            GameObject bhalaPrefab = BuildWeaponPrefab("Bhala", "Bhala", true);

            WireWeaponAsset("Gandiva", gandivaPrefab, arrowPrefab, "SFX_BowRelease");
            WireWeaponAsset("Vijaya", vijayaPrefab, sunArrowPrefab, "SFX_BowRelease");
            WireWeaponAsset("Gada", gadaPrefab, null, "SFX_GadaSlam");
            WireWeaponAsset("VasaviShakti", vasaviPrefab, null, "SFX_HitImpact");
            WireWeaponAsset("ChariotWheel", wheelPrefab, null, "SFX_HitImpact");
            WireWeaponAsset("Khadga", khadgaPrefab, null, "SFX_SwordSlash");
            WireWeaponAsset("Bhala", bhalaPrefab, null, "SFX_HitImpact");

            WireAstraAsset("Brahmastra", brahmaPrefab, "SFX_Brahmastra");
            WireAstraAsset("Pashupatastra", pashupatiPrefab, "SFX_Pashupatastra");
            WireAstraAsset("Narayanastra", null, "SFX_Shankh");

            BuildHeroPrefab("Arjuna", "Hero_Arjuna", typeof(GandivaBowBehavior));
            BuildHeroPrefab("Karna", "Hero_Karna", typeof(VijayaBowBehavior));
            BuildHeroPrefab("Bhima", "Hero_Bhima", typeof(GadaWeaponBehavior));
            BuildHeroPrefab("Abhimanyu", "Hero_Abhimanyu", typeof(ChariotWheelBehavior));
            BuildHeroPrefab("Nakula", "Hero_Nakula", typeof(KhadgaWeaponBehavior));
            BuildHeroPrefab("Yudhishthira", "Hero_Yudhishthira", typeof(BhalaWeaponBehavior));

            GameObject infantryPrefab = BuildEnemyPrefab("Enemy_Infantry", "Enemy_Infantry", EnemyType.Infantry, 80, 3.6f, 2.0f, 12, null);
            GameObject archerPrefab = BuildEnemyPrefab("Enemy_Archer", "Enemy_Archer", EnemyType.Archer, 60, 3.2f, 12.0f, 10, arrowPrefab);
            GameObject elitePrefab = BuildEnemyPrefab("Enemy_CharioteerElite", "Enemy_CharioteerElite", EnemyType.CharioteerElite, 150, 4.4f, 2.5f, 20, null);

            GameObject bhishmaPrefab = BuildEnemyPrefab("Boss_Bhishma", "Boss_Bhishma", EnemyType.Boss, 600, 3.2f, 2.6f, 24, null);
            GameObject dronaPrefab = BuildEnemyPrefab("Boss_Drona", "Boss_Drona", EnemyType.Boss, 520, 3.8f, 10.0f, 22, arrowPrefab);
            GameObject ashwatthamaPrefab = BuildEnemyPrefab("Boss_Ashwatthama", "Boss_Ashwatthama", EnemyType.Boss, 500, 4.2f, 3.0f, 25, null);
            GameObject duryodhanaPrefab = BuildEnemyPrefab("Boss_Duryodhana", "Boss_Duryodhana", EnemyType.Boss, 550, 3.8f, 2.8f, 28, null);

            WireDayPrefabs(infantryPrefab, archerPrefab, elitePrefab, bhishmaPrefab, dronaPrefab, ashwatthamaPrefab, duryodhanaPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Kurukshetra] Built Projectile, Weapon, Hero, and Enemy prefabs and wired WAV audio clips.");
        }

        /// <summary>
        /// Creates Assets/Scenes/Credits.unity for Phase 7.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Build Credits Scene")]
        public static void BuildCreditsScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.06f, 0.05f, 0.04f);
            }

            Canvas canvas = SceneBuildHelper.CreateCanvas("CreditsCanvas");
            SceneBuildHelper.CreateFullScreenBackdrop(canvas.transform, "Assets/Art/UI/KeyArt/KeyArt_BootSplash.png", new Color(0.28f, 0.22f, 0.18f, 1f));
            Sprite crest = SceneBuildHelper.LoadSprite("Assets/Art/UI/Frames/Crest_Kurukshetra.png");
            if (crest != null)
            {
                var cObj = new GameObject("Crest");
                cObj.transform.SetParent(canvas.transform, false);
                var cImg = cObj.AddComponent<Image>();
                cImg.sprite = crest;
                cImg.preserveAspect = true;
                cImg.rectTransform.anchorMin = new Vector2(0.5f, 0.86f);
                cImg.rectTransform.anchorMax = new Vector2(0.5f, 0.86f);
                cImg.rectTransform.sizeDelta = new Vector2(460f, 130f);
            }
            Text scrollTxt = SceneBuildHelper.CreateText(
                canvas.transform,
                "CreditsScrollText",
                "KURUKSHETRA: CLASH OF HEROES\n\nInspired by the Mahabharata\n\nCore Framework, Weapons, Astras & Story Systems\nBuilt with Unity 6 (URP) & Blender 5.2\n\nThank you for playing.",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, -150f),
                new Vector2(960f, 600f),
                30);

            CreditsUI credits = canvas.gameObject.AddComponent<CreditsUI>();
            var so = new SerializedObject(credits);
            so.FindProperty("scrollingBlock").objectReferenceValue = scrollTxt.rectTransform;
            so.ApplyModifiedPropertiesWithoutUndo();

            Button backBtn = SceneBuildHelper.CreateButton(canvas.transform, "BackButton", "Main Menu", new Vector2(0.9f, 0.1f), new Vector2(0.9f, 0.1f), Vector2.zero, new Vector2(180f, 46f));
            UnityEventTools.AddPersistentListener(backBtn.onClick, credits.ReturnToMainMenu);

            SceneBuildHelper.CreateEventSystem();
            SceneBuildHelper.SaveAndRegisterScene(scene, "Assets/Scenes/Credits.unity");
        }

        private static GameObject BuildProjectilePrefab(string prefabName, string fbxName, bool heavy)
        {
            GameObject temp = CreateFromFbxOrPrimitive(fbxName, PrimitiveType.Cylinder, new Vector3(0.1f, 0.45f, 0.1f));
            temp.name = prefabName;
            var col = temp.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.28f;
            temp.AddComponent<ProjectileBase>();

            var trail = temp.AddComponent<TrailRenderer>();
            trail.time = heavy ? 0.34f : 0.22f;
            trail.startWidth = heavy ? 0.14f : 0.07f;
            trail.endWidth = 0.005f;
            Shader trailShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (trailShader != null)
            {
                var trailMat = new Material(trailShader);
                trailMat.color = heavy ? new Color(1f, 0.72f, 0.18f, 0.95f) : new Color(1f, 0.94f, 0.75f, 0.88f);
                trail.sharedMaterial = trailMat;
            }
            trail.startColor = heavy ? new Color(1f, 0.78f, 0.22f, 1f) : new Color(1f, 0.95f, 0.8f, 0.9f);
            trail.endColor = heavy ? new Color(1f, 0.35f, 0.05f, 0f) : new Color(1f, 0.75f, 0.3f, 0f);

            string path = $"Assets/Prefabs/Projectiles/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject BuildAstraPrefab(string prefabName, string fbxName, System.Type effectType)
        {
            GameObject temp = CreateFromFbxOrPrimitive(fbxName, PrimitiveType.Capsule, Vector3.one * 0.4f);
            temp.name = prefabName;
            temp.AddComponent(effectType);

            string path = $"Assets/Prefabs/Projectiles/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject BuildWeaponPrefab(string prefabName, string fbxName, bool addMeleeDetector)
        {
            GameObject temp = CreateFromFbxOrPrimitive(fbxName, PrimitiveType.Cube, new Vector3(0.2f, 1.0f, 0.2f));
            temp.name = prefabName;

            if (addMeleeDetector)
            {
                var hitPt = new GameObject("HitPoint_Tip");
                hitPt.transform.SetParent(temp.transform, false);
                hitPt.transform.localPosition = new Vector3(0f, 0.9f, 0f);

                HitDetector hd = temp.AddComponent<HitDetector>();
                var so = new SerializedObject(hd);
                SerializedProperty pts = so.FindProperty("hitPoints");
                pts.arraySize = 1;
                pts.GetArrayElementAtIndex(0).objectReferenceValue = hitPt.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"Assets/Prefabs/Weapons/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void BuildHeroPrefab(string heroId, string fbxName, System.Type behaviorType)
        {
            GameObject temp = CreateFromFbxOrPrimitive(fbxName, PrimitiveType.Capsule, Vector3.one);
            temp.name = $"Hero_{heroId}";
            temp.tag = "Player";

            var cc = temp.AddComponent<CharacterController>();
            cc.center = new Vector3(0f, 0.95f, 0f);
            cc.height = 1.9f;
            cc.radius = 0.38f;

            temp.AddComponent<HeroHealth>();
            temp.AddComponent<HitFeedback>();
            temp.AddComponent<CharacterAnimator>();

            Transform rHand = FindRecursive(temp.transform, "HandSocket_R") ?? CreateSocket(temp.transform, "RightHandSocket", new Vector3(0.42f, 1.05f, 0.25f));
            Transform lHand = FindRecursive(temp.transform, "HandSocket_L") ?? CreateSocket(temp.transform, "LeftHandSocket", new Vector3(-0.42f, 1.05f, 0.25f));
            Transform back = CreateSocket(temp.transform, "BackSocket", new Vector3(0f, 1.25f, -0.26f));
            Transform fireOrigin = CreateSocket(temp.transform, "FireOrigin", new Vector3(0f, 1.35f, 0.7f));

            HeroData hd = AssetDatabase.LoadAssetAtPath<HeroData>($"Assets/ScriptableObjects/Heroes/{heroId}.asset");
            WeaponData startWeapon = hd != null
                ? AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/ScriptableObjects/Weapons/{hd.SignatureWeaponName}.asset")
                : null;
            AstraData startAstra = hd != null
                ? AssetDatabase.LoadAssetAtPath<AstraData>($"Assets/ScriptableObjects/Astras/{hd.SignatureAstraName}.asset")
                : null;

            WeaponController wc = temp.AddComponent<WeaponController>();
            var wcSo = new SerializedObject(wc);
            if (startWeapon != null) wcSo.FindProperty("startingWeapon").objectReferenceValue = startWeapon;
            wcSo.FindProperty("rightHandSocket").objectReferenceValue = rHand;
            wcSo.FindProperty("leftHandSocket").objectReferenceValue = lHand;
            wcSo.FindProperty("backSocket").objectReferenceValue = back;
            wcSo.FindProperty("fireOrigin").objectReferenceValue = fireOrigin;
            wcSo.ApplyModifiedPropertiesWithoutUndo();

            AstraController ac = temp.AddComponent<AstraController>();
            var acSo = new SerializedObject(ac);
            if (startAstra != null) acSo.FindProperty("equippedAstra").objectReferenceValue = startAstra;
            acSo.FindProperty("castOrigin").objectReferenceValue = fireOrigin;
            acSo.FindProperty("weaponController").objectReferenceValue = wc;
            acSo.FindProperty("heroId").stringValue = heroId;
            acSo.ApplyModifiedPropertiesWithoutUndo();
            temp.AddComponent<ThirdPersonPlayerController>();
            Component behaviorComp = temp.AddComponent(behaviorType);
            if (behaviorComp is GandivaBowBehavior gandiva)
            {
                GameObject arrowAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectiles/Arrow.prefab");
                var gSo = new SerializedObject(gandiva);
                if (arrowAsset != null) gSo.FindProperty("arrowPrefab").objectReferenceValue = arrowAsset.GetComponent<ProjectileBase>();
                gSo.FindProperty("fireOrigin").objectReferenceValue = fireOrigin;
                gSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (behaviorComp is VijayaBowBehavior vijaya)
            {
                GameObject sunArrowAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectiles/SunArrow.prefab");
                var vSo = new SerializedObject(vijaya);
                if (sunArrowAsset != null) vSo.FindProperty("sunArrowPrefab").objectReferenceValue = sunArrowAsset.GetComponent<ProjectileBase>();
                vSo.FindProperty("fireOrigin").objectReferenceValue = fireOrigin;
                vSo.ApplyModifiedPropertiesWithoutUndo();
            }
            if (heroId == "Karna")
            {
                temp.AddComponent<KavachKundalPassive>();
                temp.AddComponent<VasaviShaktiBehavior>();
            }

            string path = $"Assets/Prefabs/Heroes/Hero_{heroId}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);

            if (hd != null)
            {
                var hSo = new SerializedObject(hd);
                hSo.FindProperty("characterPrefab").objectReferenceValue = prefab;
                Sprite portrait = SceneBuildHelper.LoadSprite($"Assets/Art/UI/Portraits/Portrait_{heroId}.png");
                if (portrait != null) hSo.FindProperty("portrait").objectReferenceValue = portrait;
                hSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject BuildEnemyPrefab(string prefabName, string fbxName, EnemyType type, int hp, float speed, float range, int dmg, GameObject projPrefab)
        {
            GameObject temp = CreateFromFbxOrPrimitive(fbxName, PrimitiveType.Capsule, Vector3.one);
            temp.name = prefabName;
            temp.tag = "Enemy";

            var col = temp.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.95f, 0f);
            col.height = 1.9f;
            col.radius = 0.4f;

            var agent = temp.AddComponent<NavMeshAgent>();
            agent.baseOffset = 0f;
            agent.height = 1.9f;
            agent.radius = 0.42f;
            agent.speed = speed;
            agent.stoppingDistance = Mathf.Max(1.2f, range * 0.75f);

            EnemyHealth eh = temp.AddComponent<EnemyHealth>();
            var ehSo = new SerializedObject(eh);
            ehSo.FindProperty("maxHealth").intValue = hp;
            ehSo.ApplyModifiedPropertiesWithoutUndo();

            EnemyAI ai = temp.AddComponent<EnemyAI>();
            var aiSo = new SerializedObject(ai);
            aiSo.FindProperty("enemyType").enumValueIndex = (int)type;
            aiSo.FindProperty("moveSpeed").floatValue = speed;
            aiSo.FindProperty("attackRange").floatValue = range;
            aiSo.FindProperty("attackDamage").intValue = dmg;
            if (projPrefab != null)
            {
                aiSo.FindProperty("projectilePrefab").objectReferenceValue = projPrefab.GetComponent<ProjectileBase>();
            }
            aiSo.ApplyModifiedPropertiesWithoutUndo();
            temp.AddComponent<CharacterAnimator>();

            string path = $"Assets/Prefabs/Enemies/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void WireDayPrefabs(GameObject infantry, GameObject archer, GameObject elite, GameObject bhishma, GameObject drona, GameObject ashwatthama, GameObject duryodhana)
        {
            for (int day = 1; day <= 18; day++)
            {
                DayData dd = AssetDatabase.LoadAssetAtPath<DayData>($"Assets/ScriptableObjects/Days/Day_{day:D2}.asset");
                if (dd == null) continue;

                var so = new SerializedObject(dd);
                SerializedProperty list = so.FindProperty("enemyPrefabs");
                list.ClearArray();
                list.InsertArrayElementAtIndex(0);
                list.GetArrayElementAtIndex(0).objectReferenceValue = infantry;
                list.InsertArrayElementAtIndex(1);
                list.GetArrayElementAtIndex(1).objectReferenceValue = archer;
                if (day >= 5)
                {
                    list.InsertArrayElementAtIndex(2);
                    list.GetArrayElementAtIndex(2).objectReferenceValue = elite;
                }

                GameObject boss = day <= 10 ? bhishma : (day <= 15 ? (day == 15 ? ashwatthama : drona) : duryodhana);
                so.FindProperty("bossPrefab").objectReferenceValue = boss;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void WireWeaponAsset(string weaponName, GameObject weaponPrefab, GameObject projectilePrefab, string sfxName)
        {
            WeaponData wd = AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/ScriptableObjects/Weapons/{weaponName}.asset");
            if (wd == null) return;

            var so = new SerializedObject(wd);
            so.FindProperty("weaponPrefab").objectReferenceValue = weaponPrefab;
            if (projectilePrefab != null) so.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{sfxName}.wav");
            if (clip != null) so.FindProperty("hitSfx").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireAstraAsset(string astraName, GameObject vfxPrefab, string sfxName)
        {
            AstraData ad = AssetDatabase.LoadAssetAtPath<AstraData>($"Assets/ScriptableObjects/Astras/{astraName}.asset");
            if (ad == null) return;

            var so = new SerializedObject(ad);
            if (vfxPrefab != null) so.FindProperty("vfxPrefab").objectReferenceValue = vfxPrefab;
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/{sfxName}.wav");
            if (clip != null) so.FindProperty("castSfx").objectReferenceValue = clip;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject CreateFromFbxOrPrimitive(string fbxName, PrimitiveType fallback, Vector3 fallbackScale)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Models/{fbxName}.fbx");
            if (model != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
                if (Quaternion.Angle(inst.transform.localRotation, Quaternion.identity) > 1f)
                {
                    var wrapper = new GameObject(fbxName);
                    inst.transform.SetParent(wrapper.transform, false);
                    return wrapper;
                }
                return inst;
            }

            GameObject go = GameObject.CreatePrimitive(fallback);
            go.transform.localScale = fallbackScale;
            return go;
        }

        private static Transform CreateSocket(Transform parent, string socketName, Vector3 localPos)
        {
            var obj = new GameObject(socketName);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            return obj.transform;
        }

        private static Transform FindRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
