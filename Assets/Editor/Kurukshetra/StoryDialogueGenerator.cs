using System.Collections.Generic;
using Kurukshetra.Story;
using UnityEditor;
using UnityEngine;

namespace Kurukshetra.EditorTools
{
    /// <summary>
    /// Generates original, respectful DialogueData and ChapterData ScriptableObjects under Assets/Story.
    /// </summary>
    public static class StoryDialogueGenerator
    {
        /// <summary>
        /// Creates DialogueData and ChapterData assets for Act I, War Day beats, and Act III.
        /// </summary>
        [MenuItem("Tools/Kurukshetra/Generate Story Chapters & Dialogues")]
        public static void GenerateStoryAssets()
        {
            SceneBuildHelper.EnsureFolder("Assets/Story");

            DialogueData ch1Dlg = CreateDialogue("Dialogue_Ch1_Tournament", new[]
            {
                Node("n1", "Sanjaya", "Before the elders of Hastinapura, Drona's pupils gather to display their discipline with bow and mace.", "n2"),
                Node("n2", "Drona", "Steady your breath, Arjuna. Even the Brahmastra answers stillness of mind before strength of arm.", "n3"),
                Node("n3", "Karna", "Whatever mark this prince can strike, I can match. Let the arena judge skill rather than lineage.", "n4"),
                ChoiceNode("n4", "Sanjaya", "Murmurs rise across the gallery as Karna is challenged over his birth, while Duryodhana steps forward with a crown.", new[]
                {
                    Choice("Speak in Karna's favor (+Dharma)", 8f, StoryFlagIds.StoodForKarna, true, "n5"),
                    Choice("Remain silent beside the elders", 0f, StoryFlagIds.StoodForKarna, false, "n5")
                }),
                Node("n5", "Duryodhana", "From this hour, Karna rules Anga. Raise your bows—let sunset decide who leaves first.", "")
            });

            DialogueData ch3Dlg = CreateDialogue("Dialogue_Ch3_DiceHall", new[]
            {
                Node("n1", "Sanjaya", "In the painted hall of Hastinapura, ivory dice settle the fate of a kingdom without a single arrow drawn.", "n2"),
                ChoiceNode("n2", "Yudhishthira", "A vow of restraint binds us, yet every heart in this court feels the weight of injustice.", new[]
                {
                    Choice("Counsel patience and keep the dharma vow (+Dharma)", 10f, "", false, "n3"),
                    Choice("Speak fiercely against the court's silence (-Dharma)", -5f, "", false, "n3")
                }),
                Node("n3", "Sanjaya", "With quiet dignity, Draupadi's words echo through the hall. Thirteen years of exile lie ahead before dawn returns.", "")
            });

            DialogueData ch6Dlg = CreateDialogue("Dialogue_Ch6_PeaceMission", new[]
            {
                Node("n1", "Krishna", "Grant the Pandavas five small villages, Duryodhana, and spare two branches of one family from ruin.", "n2"),
                ChoiceNode("n2", "Krishna", "How earnestly do the Pandavas press this final offer of peace?", new[]
                {
                    Choice("Plead for reconciliation until the last breath (+Dharma)", 10f, StoryFlagIds.PeaceEffort, true, "n3"),
                    Choice("Deliver the terms firmly and prepare for refusal", 0f, StoryFlagIds.PeaceEffort, false, "n3")
                }),
                Node("n3", "Karna", "Outside the hall, Kunti reveals my birthright—yet loyalty to a friend cannot be traded at the brink of war.", "")
            });

            DialogueData ch7Dlg = CreateDialogue("Dialogue_Ch7_Gita", new[]
            {
                Node("n1", "Arjuna", "Look upon both armies, Madhava. Kinsmen and teachers stand opposite us—my bow slips from my hand.", "n2"),
                ChoiceNode("n2", "Krishna", "Ask what weighs heaviest on your heart before the conch shells sound.", new[]
                {
                    Choice("How can one act without being bound by grief?", 0f, "", false, "n3"),
                    Choice("What is true steadiness when duty feels unbearable?", 0f, "", false, "n3")
                }),
                Node("n3", "Krishna", "Do your appointed duty without clinging to fear or reward. Arise, Partha—stand firm in clarity.", "")
            });

            CreateChapter(1, "The Tournament of Hastinapura", "TournamentGrounds", "Arjuna", "Complete archery drills, choose whether to speak for Karna, and duel until sunset.", false, ch1Dlg);
            CreateChapter(2, "The Swayamvara of Panchala", "SwayamvaraHall", "Arjuna", "Strike the rotating target by reading its reflection in the oil pool.", false, null);
            CreateChapter(3, "The Dice Hall", "HastinapuraCourt", "Yudhishthira", "Navigate the court dialogue choices as exile begins.", true, ch3Dlg);
            CreateChapter(4, "Penance on Indrakila", "IndrakilaForest", "Arjuna", "Show reverence to the Kirata hunter to unlock the Pashupatastra.", false, null);
            CreateChapter(5, "The Hidden Year", "Battlefield", "Bhima", "Defend Virata's borders against the Kaurava host.", false, null);
            CreateChapter(6, "The Mission of Peace", "HastinapuraCourt", "Arjuna", "Witness Krishna's peace embassy and Kunti's meeting with Karna.", true, ch6Dlg);
            CreateChapter(7, "The Gita Interlude", "GitaChariot", "Arjuna", "Speak with Krishna between the frozen armies before Day 1 begins.", true, ch7Dlg);

            // War Day beats and Act III original dialogues
            CreateDialogue("Dialogue_Day10_Bhishma", new[]
            {
                Node("n1", "Sanjaya", "On the tenth day, Bhishma lowers his bow before Shikhandi, honoring an ancient vow.", "n2"),
                Node("n2", "Bhishma", "Yudhishthira, rule not by anger nor fear, but as a guardian of all who dwell in the realm.", "")
            });

            CreateDialogue("Dialogue_Day13_Chakravyuha", new[]
            {
                Node("n1", "Abhimanyu", "I know the secret to enter the spiral formation—if the gate closes behind me, I will hold the center alone.", "n2"),
                Node("n2", "Sanjaya", "Seven rings close like coiled iron around the young warrior who refuses to turn back.", "")
            });

            CreateDialogue("Dialogue_Day14_Jayadratha", new[]
            {
                Node("n1", "Krishna", "Keep your eyes on the horizon, Arjuna; a warrior's vow is tested in the last moments before dusk.", "n2"),
                Node("n2", "Karna", "Night falls across the field. Ghatotkacha presses our ranks—only the Vasavi Shakti remains.", "")
            });

            CreateDialogue("Dialogue_Day15_Drona", new[]
            {
                Node("n1", "Sanjaya", "Rumors echo through the dust. Every warrior looks toward Yudhishthira for the truth.", "n2"),
                ChoiceNode("n2", "Yudhishthira", "Speak what you will to Drona—whether half-truth or clear refusal, the battle turns.", new[]
                {
                    Choice("Repeat the half-truth softly (-Dharma)", -12f, StoryFlagIds.DroneChoice, true, "n3"),
                    Choice("Refuse deception even under pressure (+Dharma)", 12f, StoryFlagIds.DroneChoice, false, "n3")
                }),
                Node("n3", "Ashwatthama", "My father lays down his arms! Stand if you dare—the Narayanastra answers stillness alone!", "")
            });

            CreateDialogue("Dialogue_Day16_Karna", new[]
            {
                Node("n1", "Karna", "Shalya, hold the reins steady. I gave Kunti my word: her four sons stand spared, yet Arjuna and I must meet.", "")
            });

            CreateDialogue("Dialogue_Act3_Aftermath", new[]
            {
                Node("n1", "Sanjaya", "Dawn rises over a silent plain. Gandhari and Dhritarashtra mourn what no throne can restore.", "n2"),
                Node("n2", "Krishna", "Carry the weight of duty forward with humility, Yudhishthira; peace is built in every day that follows.", "")
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Kurukshetra] Generated original Story Chapters and DialogueData assets.");
        }

        private static DialogueData CreateDialogue(string assetName, DialogueNodeData[] nodes)
        {
            string path = $"Assets/Story/{assetName}.asset";
            DialogueData asset = AssetDatabase.LoadAssetAtPath<DialogueData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("conversationId").stringValue = assetName;
            SerializedProperty listProp = so.FindProperty("nodes");
            listProp.ClearArray();
            for (int i = 0; i < nodes.Length; i++)
            {
                listProp.InsertArrayElementAtIndex(i);
                SerializedProperty nProp = listProp.GetArrayElementAtIndex(i);
                nProp.FindPropertyRelative("nodeId").stringValue = nodes[i].nodeId;
                nProp.FindPropertyRelative("speakerName").stringValue = nodes[i].speakerName;
                nProp.FindPropertyRelative("lineText").stringValue = nodes[i].lineText;
                nProp.FindPropertyRelative("nextNodeId").stringValue = nodes[i].nextNodeId;

                SerializedProperty cProp = nProp.FindPropertyRelative("choices");
                cProp.ClearArray();
                for (int c = 0; c < nodes[i].choices.Count; c++)
                {
                    cProp.InsertArrayElementAtIndex(c);
                    SerializedProperty item = cProp.GetArrayElementAtIndex(c);
                    item.FindPropertyRelative("choiceText").stringValue = nodes[i].choices[c].choiceText;
                    item.FindPropertyRelative("dharmaDelta").floatValue = nodes[i].choices[c].dharmaDelta;
                    item.FindPropertyRelative("flagToSet").stringValue = nodes[i].choices[c].flagToSet;
                    item.FindPropertyRelative("flagValue").boolValue = nodes[i].choices[c].flagValue;
                    item.FindPropertyRelative("nextNodeId").stringValue = nodes[i].choices[c].nextNodeId;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static void CreateChapter(int num, string title, string scene, string heroId, string objective, bool storyOnly, DialogueData dlg)
        {
            string path = $"Assets/Story/Chapter_{num:D2}.asset";
            ChapterData asset = AssetDatabase.LoadAssetAtPath<ChapterData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ChapterData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("chapterNumber").intValue = num;
            so.FindProperty("chapterTitle").stringValue = title;
            so.FindProperty("sceneName").stringValue = scene;
            so.FindProperty("defaultHeroId").stringValue = heroId;
            so.FindProperty("objectiveSummary").stringValue = objective;
            so.FindProperty("isStoryOnly").boolValue = storyOnly;
            so.FindProperty("openingDialogue").objectReferenceValue = dlg;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static DialogueNodeData Node(string id, string speaker, string line, string nextId)
        {
            return new DialogueNodeData { nodeId = id, speakerName = speaker, lineText = line, nextNodeId = nextId };
        }

        private static DialogueNodeData ChoiceNode(string id, string speaker, string line, DialogueChoiceData[] choices)
        {
            return new DialogueNodeData
            {
                nodeId = id,
                speakerName = speaker,
                lineText = line,
                choices = new List<DialogueChoiceData>(choices)
            };
        }

        private static DialogueChoiceData Choice(string text, float dharmaDelta, string flag, bool flagVal, string nextId)
        {
            return new DialogueChoiceData
            {
                choiceText = text,
                dharmaDelta = dharmaDelta,
                flagToSet = flag,
                flagValue = flagVal,
                nextNodeId = nextId
            };
        }
    }
}
