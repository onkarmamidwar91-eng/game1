using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Binds volume sliders and graphics quality dropdown to AudioManager and SaveSystem.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Slider voiceSlider;
        [SerializeField] private Dropdown qualityDropdown;

        private void OnEnable()
        {
            SettingsData s = SaveSystem.Instance != null ? SaveSystem.Instance.CurrentData.settings : new SettingsData();
            if (masterSlider != null) masterSlider.value = s.masterVolume;
            if (musicSlider != null) musicSlider.value = s.musicVolume;
            if (sfxSlider != null) sfxSlider.value = s.sfxVolume;
            if (voiceSlider != null) voiceSlider.value = s.voiceVolume;
            if (qualityDropdown != null) qualityDropdown.value = Mathf.Clamp(s.qualityLevel, 0, Mathf.Max(0, QualitySettings.names.Length - 1));
        }

        /// <summary>
        /// Applies and persists the current UI audio and quality settings.
        /// </summary>
        public void ApplyAndSave()
        {
            float master = masterSlider != null ? masterSlider.value : 1f;
            float music = musicSlider != null ? musicSlider.value : 0.8f;
            float sfx = sfxSlider != null ? sfxSlider.value : 0.9f;
            float voice = voiceSlider != null ? voiceSlider.value : 1f;
            int quality = qualityDropdown != null ? qualityDropdown.value : QualitySettings.GetQualityLevel();

            QualitySettings.SetQualityLevel(quality);
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.CurrentData.settings.qualityLevel = quality;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.SetVolumes(master, music, sfx, voice, true);
            }
        }
    }
}
