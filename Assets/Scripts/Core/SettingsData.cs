using System;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Persistent audio and graphics preferences stored inside SaveData.
    /// </summary>
    [Serializable]
    public class SettingsData
    {
        public float masterVolume = 1f;
        public float musicVolume = 0.8f;
        public float sfxVolume = 0.9f;
        public float voiceVolume = 1f;
        public int qualityLevel = 2;
    }
}
