using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEditor;
using UnityEngine;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Editor utility creating all HeroData, WeaponData, AstraData, and 18 DayData ScriptableObjects.
    /// </summary>
    public static class CampaignDataGenerator
    {
        /// <summary>
        /// Generates all HeroData, WeaponData, AstraData, and 18 DayData assets under Assets/ScriptableObjects.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Generate Campaign Assets")]
        public static void GenerateAllDataAssets()
        {
            GenerateHeroes();
            GenerateWeapons();
            GenerateAstras();
            GenerateWarDays();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Kurukshetra] Generated 6 HeroData, 7 WeaponData, 3 AstraData, and 18 DayData assets.");
        }

        private static void GenerateHeroes()
        {
            EnsureFolder("Assets/ScriptableObjects/Heroes");
            CreateHero("Arjuna", "Archer", 6.5f, 9.5f, 100, "Gandiva", "Pashupatastra");
            CreateHero("Karna", "Archer & Duelist", 6.2f, 9.2f, 110, "Vijaya", "Brahmastra");
            CreateHero("Bhima", "Mace Tank", 5.2f, 7.8f, 160, "Gada", "Brahmastra");
            CreateHero("Abhimanyu", "Chariot-Wheel Fighter", 6.8f, 9.8f, 95, "ChariotWheel", "Brahmastra");
            CreateHero("Nakula", "Swordsman", 7.4f, 10.8f, 95, "Khadga", "Brahmastra");
            CreateHero("Yudhishthira", "Spear & Support", 5.8f, 8.4f, 120, "Bhala", "Brahmastra");
        }

        private static void GenerateWeapons()
        {
            EnsureFolder("Assets/ScriptableObjects/Weapons");
            CreateWeapon("Gandiva", WeaponType.Bow, 20, 60, 1.1f, 35f, 15f, 8f, 15f, WeaponSocket.LeftHand);
            CreateWeapon("Vijaya", WeaponType.Bow, 18, 48, 1.3f, 35f, 15f, 10f, 25f, WeaponSocket.LeftHand);
            CreateWeapon("Gada", WeaponType.Mace, 25, 80, 0.85f, 3.0f, 30f, 12f, 20f, WeaponSocket.RightHand);
            CreateWeapon("VasaviShakti", WeaponType.Thrown, 400, 400, 1.0f, 40f, 0f, 999f, 0f, WeaponSocket.RightHand);
            CreateWeapon("ChariotWheel", WeaponType.Wheel, 22, 50, 1.25f, 2.5f, 15f, 6f, 15f, WeaponSocket.RightHand);
            CreateWeapon("Khadga", WeaponType.Sword, 14, 35, 1.6f, 2.0f, 10f, 7f, 15f, WeaponSocket.RightHand);
            CreateWeapon("Bhala", WeaponType.Spear, 20, 55, 1.0f, 2.5f, 15f, 15f, 0f, WeaponSocket.RightHand);
        }

        private static void GenerateAstras()
        {
            EnsureFolder("Assets/ScriptableObjects/Astras");
            CreateAstra("Brahmastra", "A 40m piercing beam dealing 300 damage and scorching the earth.", 60f, 20f, 2f, 0f, 1, new string[0]);
            CreateAstra("Pashupatastra", "Arjuna's righteous purge dealing 500 damage to all visible enemies.", 80f, 30f, 3f, 70f, 1, new[] { "Arjuna" });
            CreateAstra("Narayanastra", "Ashwatthama's homing volley countered only by stillness and Block.", 70f, 25f, 2.5f, 0f, 1, new string[0]);
        }

        private static void GenerateWarDays()
        {
            EnsureFolder("Assets/ScriptableObjects/Days");
            for (int day = 1; day <= 18; day++)
            {
                string commander = day <= 10 ? "Bhishma" : (day <= 15 ? "Drona" : (day <= 17 ? "Karna" : "Shalya"));
                string boss = day == 10 ? "Bhishma" : (day == 13 ? "Chakravyuha" : (day == 14 ? "Jayadratha" : (day == 15 ? "Drona & Ashwatthama" : (day == 17 ? "Karna" : (day == 18 ? "Duryodhana" : commander)))));
                string unlockHero = day == 5 ? "Nakula" : (day == 10 ? "Karna" : (day == 12 ? "Yudhishthira" : (day == 13 ? "Abhimanyu" : string.Empty)));
                string formation = (day % 4) switch
                {
                    1 => "Krauncha",
                    2 => "Garuda",
                    3 => "Padma",
                    _ => "Chakra"
                };

                string path = $"Assets/ScriptableObjects/Days/Day_{day:D2}.asset";
                DayData asset = AssetDatabase.LoadAssetAtPath<DayData>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<DayData>();
                    AssetDatabase.CreateAsset(asset, path);
                }

                var so = new SerializedObject(asset);
                so.FindProperty("dayNumber").intValue = day;
                so.FindProperty("commanderName").stringValue = commander;
                so.FindProperty("dayTitle").stringValue = $"Day {day}: {commander}'s Command";
                so.FindProperty("formationName").stringValue = formation;
                so.FindProperty("isNightBattle").boolValue = day == 14;
                so.FindProperty("waveCount").intValue = 3 + (day / 5);
                so.FindProperty("enemiesPerWave").intValue = 5 + day;
                so.FindProperty("dharmaTarget").floatValue = 50f + day;
                so.FindProperty("bossName").stringValue = boss;
                so.FindProperty("unlockHeroId").stringValue = unlockHero;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateHero(string id, string role, float moveSpeed, float sprintSpeed, int hp, string weapon, string astra)
        {
            string path = $"Assets/ScriptableObjects/Heroes/{id}.asset";
            HeroData asset = AssetDatabase.LoadAssetAtPath<HeroData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HeroData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("heroId").stringValue = id;
            so.FindProperty("heroName").stringValue = id;
            so.FindProperty("role").stringValue = role;
            so.FindProperty("moveSpeed").floatValue = moveSpeed;
            so.FindProperty("sprintSpeed").floatValue = sprintSpeed;
            so.FindProperty("maxHealth").intValue = hp;
            so.FindProperty("signatureWeaponName").stringValue = weapon;
            so.FindProperty("signatureAstraName").stringValue = astra;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateWeapon(string name, WeaponType type, int lightDmg, int heavyDmg, float speed, float range, float staminaCost, float specialCd, float specialStamina, WeaponSocket socket)
        {
            string path = $"Assets/ScriptableObjects/Weapons/{name}.asset";
            WeaponData asset = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<WeaponData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("weaponName").stringValue = name;
            so.FindProperty("weaponType").enumValueIndex = (int)type;
            so.FindProperty("lightDamage").intValue = lightDmg;
            so.FindProperty("heavyDamage").intValue = heavyDmg;
            so.FindProperty("attackSpeed").floatValue = speed;
            so.FindProperty("range").floatValue = range;
            so.FindProperty("staminaCost").floatValue = staminaCost;
            so.FindProperty("specialCooldown").floatValue = specialCd;
            so.FindProperty("specialStaminaCost").floatValue = specialStamina;
            so.FindProperty("socket").enumValueIndex = (int)socket;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateAstra(string name, string desc, float cost, float cd, float charge, float minDharma, int uses, string[] allowedHeroes)
        {
            string path = $"Assets/ScriptableObjects/Astras/{name}.asset";
            AstraData asset = AssetDatabase.LoadAssetAtPath<AstraData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<AstraData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("astraName").stringValue = name;
            so.FindProperty("description").stringValue = desc;
            so.FindProperty("dharmaCost").floatValue = cost;
            so.FindProperty("cooldown").floatValue = cd;
            so.FindProperty("chargeTime").floatValue = charge;
            so.FindProperty("minimumDharmaRequired").floatValue = minDharma;
            so.FindProperty("usesPerBattle").intValue = uses;
            SerializedProperty listProp = so.FindProperty("allowedHeroIds");
            listProp.ClearArray();
            for (int i = 0; i < allowedHeroes.Length; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                listProp.GetArrayElementAtIndex(i).stringValue = allowedHeroes[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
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
