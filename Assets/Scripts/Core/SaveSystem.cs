using System;
using System.IO;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Reads and writes SaveData JSON files in Application.persistentDataPath.
    /// </summary>
    public class SaveSystem : MonoBehaviour
    {
        private const string SaveFileName = "kurukshetra_save.json";

        public static SaveSystem Instance { get; private set; }

        /// <summary>
        /// Active in-memory save data.
        /// </summary>
        public SaveData CurrentData { get; private set; } = new SaveData();

        /// <summary>
        /// Raised after save data is written or loaded.
        /// </summary>
        public event Action<SaveData> OnSaveLoaded;

        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Load();
        }

        /// <summary>
        /// Saves the current SaveData (or updated state) to disk as formatted JSON.
        /// </summary>
        public void Save()
        {
            if (DharmaManager.Instance != null)
            {
                CurrentData.dharmaValue = DharmaManager.Instance.Value;
            }

            string json = JsonUtility.ToJson(CurrentData, true);
            File.WriteAllText(SaveFilePath, json);
        }

        /// <summary>
        /// Loads SaveData from disk, or initializes defaults if no save exists yet.
        /// </summary>
        public SaveData Load()
        {
            if (File.Exists(SaveFilePath))
            {
                string json = File.ReadAllText(SaveFilePath);
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                CurrentData = loaded ?? new SaveData();
            }
            else
            {
                CurrentData = new SaveData();
            }

            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.SetValue(CurrentData.dharmaValue);
            }

            OnSaveLoaded?.Invoke(CurrentData);
            return CurrentData;
        }

        /// <summary>
        /// Resets save data back to defaults and deletes the save file if present.
        /// </summary>
        public void DeleteSave()
        {
            if (File.Exists(SaveFilePath))
            {
                File.Delete(SaveFilePath);
            }

            CurrentData = new SaveData();
            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.SetValue(CurrentData.dharmaValue);
            }

            OnSaveLoaded?.Invoke(CurrentData);
        }

        /// <summary>
        /// Unlocks a hero by identifier and persists the change.
        /// </summary>
        public void UnlockHero(string heroId)
        {
            if (!string.IsNullOrEmpty(heroId) && !CurrentData.unlockedHeroes.Contains(heroId))
            {
                CurrentData.unlockedHeroes.Add(heroId);
                Save();
            }
        }

        /// <summary>
        /// Returns true if the specified hero has been unlocked.
        /// </summary>
        public bool IsHeroUnlocked(string heroId)
        {
            return CurrentData.unlockedHeroes.Contains(heroId);
        }

        /// <summary>
        /// Records the highest war day reached (1 to 18) and saves.
        /// </summary>
        public void SetFurthestWarDay(int day)
        {
            if (day > CurrentData.furthestWarDay)
            {
                CurrentData.furthestWarDay = Mathf.Clamp(day, 1, 18);
                Save();
            }
        }

        /// <summary>
        /// Records the deepest Chakravyuha ring reached (1 to 7) and saves.
        /// </summary>
        public void SetBestChakravyuhaRing(int ring)
        {
            if (ring > CurrentData.bestChakravyuhaRing)
            {
                CurrentData.bestChakravyuhaRing = Mathf.Clamp(ring, 0, 7);
                Save();
            }
        }
    }
}
