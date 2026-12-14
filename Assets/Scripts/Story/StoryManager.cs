using System;
using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Story
{
    /// <summary>
    /// Manages campaign chapter progression, moral choice flags, and Act III ending evaluation.
    /// </summary>
    public class StoryManager : MonoBehaviour
    {
        public static StoryManager Instance { get; private set; }

        [SerializeField] private List<ChapterData> campaignChapters = new List<ChapterData>();

        private readonly Dictionary<string, bool> flags = new Dictionary<string, bool>();

        /// <summary>
        /// Current chapter index (1-based).
        /// </summary>
        public int CurrentChapter { get; private set; } = 1;

        /// <summary>
        /// Raised whenever a story flag is updated.
        /// </summary>
        public event Action<string, bool> OnFlagChanged;

        /// <summary>
        /// Raised when a chapter is completed.
        /// </summary>
        public event Action<int> OnChapterCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            if (SaveSystem.Instance != null)
            {
                SyncFromSave(SaveSystem.Instance.CurrentData);
                SaveSystem.Instance.OnSaveLoaded += SyncFromSave;
            }
        }

        /// <summary>
        /// Sets or updates a named story flag and persists it via SaveSystem.
        /// </summary>
        public void SetFlag(string flagId, bool value)
        {
            if (string.IsNullOrEmpty(flagId))
            {
                return;
            }

            flags[flagId] = value;

            if (SaveSystem.Instance != null)
            {
                List<StoryFlagEntry> entries = SaveSystem.Instance.CurrentData.storyFlags;
                StoryFlagEntry existing = entries.Find(e => e.key == flagId);
                if (existing != null)
                {
                    existing.value = value;
                }
                else
                {
                    entries.Add(new StoryFlagEntry { key = flagId, value = value });
                }

                SaveSystem.Instance.Save();
            }

            OnFlagChanged?.Invoke(flagId, value);
        }

        /// <summary>
        /// Returns the boolean value of a story flag (false if unset).
        /// </summary>
        public bool GetFlag(string flagId)
        {
            return !string.IsNullOrEmpty(flagId) && flags.TryGetValue(flagId, out bool value) && value;
        }

        /// <summary>
        /// Looks up ChapterData by 1-based chapter number.
        /// </summary>
        public ChapterData GetChapter(int chapterNumber)
        {
            for (int i = 0; i < campaignChapters.Count; i++)
            {
                if (campaignChapters[i] != null && campaignChapters[i].ChapterNumber == chapterNumber)
                {
                    return campaignChapters[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Marks the given chapter complete, advances furthestChapter, and saves progress.
        /// </summary>
        public void CompleteChapter(int chapterNumber)
        {
            CurrentChapter = Mathf.Max(CurrentChapter, chapterNumber + 1);

            if (SaveSystem.Instance != null)
            {
                if (CurrentChapter > SaveSystem.Instance.CurrentData.furthestChapter)
                {
                    SaveSystem.Instance.CurrentData.furthestChapter = CurrentChapter;
                }

                SaveSystem.Instance.Save();
            }

            OnChapterCompleted?.Invoke(chapterNumber);
        }

        /// <summary>
        /// Evaluates which Act III ending applies from the player's Dharma score and story flags.
        /// </summary>
        public EndingType EvaluateEnding()
        {
            DharmaManager dm = DharmaManager.Instance != null ? DharmaManager.Instance : GetComponent<DharmaManager>();
            float dharma = dm != null
                ? dm.Value
                : (SaveSystem.Instance != null ? SaveSystem.Instance.CurrentData.dharmaValue : 50f);

            float adjustedDharma = dharma;
            if (GetFlag(StoryFlagIds.StoodForKarna)) adjustedDharma += 2f;
            if (GetFlag(StoryFlagIds.PeaceEffort)) adjustedDharma += 3f;
            if (GetFlag(StoryFlagIds.LowStrike)) adjustedDharma -= 5f;

            if (adjustedDharma >= 70f)
            {
                return EndingType.Dharmaraja;
            }

            if (adjustedDharma >= 30f)
            {
                return EndingType.CostOfVictory;
            }

            return EndingType.HollowThrone;
        }

        /// <summary>
        /// Unlocks the Kaurava Path after the player reaches their first ending.
        /// </summary>
        public void UnlockKauravaPath()
        {
            if (SaveSystem.Instance != null && !SaveSystem.Instance.CurrentData.kauravaPathUnlocked)
            {
                SaveSystem.Instance.CurrentData.kauravaPathUnlocked = true;
                SaveSystem.Instance.Save();
            }
        }

        private void SyncFromSave(SaveData data)
        {
            flags.Clear();
            if (data == null)
            {
                return;
            }

            CurrentChapter = Mathf.Max(1, data.furthestChapter);

            if (data.storyFlags != null)
            {
                for (int i = 0; i < data.storyFlags.Count; i++)
                {
                    StoryFlagEntry entry = data.storyFlags[i];
                    if (!string.IsNullOrEmpty(entry.key))
                    {
                        flags[entry.key] = entry.value;
                    }
                }
            }
        }
    }
}
