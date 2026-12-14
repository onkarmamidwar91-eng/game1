using System;
using System.Collections.Generic;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Root save file payload serialized to JSON in Application.persistentDataPath.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int furthestChapter = 1;
        public int furthestWarDay = 1;
        public int bestChakravyuhaRing = 0;
        public float dharmaValue = 50f;
        public bool kauravaPathUnlocked = false;
        public List<string> unlockedHeroes = new List<string> { "Arjuna", "Bhima" };
        public List<string> unlockedAstras = new List<string> { "Brahmastra" };
        public List<string> unlockedGitaBuffs = new List<string>();
        public List<StoryFlagEntry> storyFlags = new List<StoryFlagEntry>();
        public SettingsData settings = new SettingsData();
    }
}
