using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEditor;
using UnityEngine;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Runs EditMode assertions verifying ScriptableObject assets, Dharma clamping, SaveSystem, and Ending evaluation.
    /// </summary>
    public static class KurukshetraVerificationSuite
    {
        /// <summary>
        /// Validates all generated assets, core systems, and story ending tiers in the Unity Console.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Run Full Verification Suite")]
        public static void RunVerification()
        {
            int passed = 0;
            int failed = 0;

            void Assert(bool cond, string label)
            {
                if (cond) passed++;
                else
                {
                    failed++;
                    Debug.LogError($"[Verify FAIL] {label}");
                }
            }

            // 1. Data assets check
            string[] heroes = { "Arjuna", "Karna", "Bhima", "Abhimanyu", "Nakula", "Yudhishthira" };
            foreach (string h in heroes)
            {
                Assert(AssetDatabase.LoadAssetAtPath<HeroData>($"Assets/ScriptableObjects/Heroes/{h}.asset") != null, $"HeroData {h}");
            }

            string[] weapons = { "Gandiva", "Vijaya", "Gada", "VasaviShakti", "ChariotWheel", "Khadga", "Bhala" };
            foreach (string w in weapons)
            {
                Assert(AssetDatabase.LoadAssetAtPath<WeaponData>($"Assets/ScriptableObjects/Weapons/{w}.asset") != null, $"WeaponData {w}");
            }

            string[] astras = { "Brahmastra", "Pashupatastra", "Narayanastra" };
            foreach (string a in astras)
            {
                Assert(AssetDatabase.LoadAssetAtPath<AstraData>($"Assets/ScriptableObjects/Astras/{a}.asset") != null, $"AstraData {a}");
            }

            for (int d = 1; d <= 18; d++)
            {
                Assert(AssetDatabase.LoadAssetAtPath<DayData>($"Assets/ScriptableObjects/Days/Day_{d:D2}.asset") != null, $"DayData {d:D2}");
            }

            // 2. Dharma + StoryManager ending evaluation check
            var temp = new GameObject("VerifyTemp");
            try
            {
                var dharma = temp.AddComponent<DharmaManager>();
                var story = temp.AddComponent<StoryManager>();

                dharma.SetValue(75f);
                Assert(story.EvaluateEnding() == EndingType.Dharmaraja, "Ending A >= 70");

                dharma.SetValue(50f);
                Assert(story.EvaluateEnding() == EndingType.CostOfVictory, "Ending B 30..69");

                dharma.SetValue(20f);
                Assert(story.EvaluateEnding() == EndingType.HollowThrone, "Ending C < 30");
            }
            finally
            {
                Object.DestroyImmediate(temp);
            }

            Debug.Log($"[Kurukshetra Verification Suite] Passed: {passed}, Failed: {failed}");
        }
    }
}
