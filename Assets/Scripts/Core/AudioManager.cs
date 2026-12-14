using System;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Manages music, SFX, and voice audio channels with persistent volume settings.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource voiceSource;

        private SettingsData settings = new SettingsData();

        /// <summary>
        /// Raised whenever audio volume settings change.
        /// </summary>
        public event Action<SettingsData> OnVolumeChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureAudioSources();
        }

        private void Start()
        {
            if (SaveSystem.Instance != null)
            {
                ApplySettings(SaveSystem.Instance.CurrentData.settings);
                SaveSystem.Instance.OnSaveLoaded += data => ApplySettings(data.settings);
            }
            else
            {
                ApplySettings(settings);
            }
        }

        /// <summary>
        /// Plays a looping music track on the music channel.
        /// </summary>
        public void PlayMusic(AudioClip clip, bool loop = true)
        {
            if (clip == null || musicSource == null)
            {
                return;
            }

            if (musicSource.clip == clip && musicSource.isPlaying)
            {
                return;
            }

            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.Play();
        }

        /// <summary>
        /// Stops the current music track.
        /// </summary>
        public void StopMusic()
        {
            if (musicSource != null)
            {
                musicSource.Stop();
            }
        }

        /// <summary>
        /// Plays a one-shot sound effect on the SFX channel.
        /// </summary>
        public void PlaySFX(AudioClip clip, float volumeScale = 1f)
        {
            if (clip == null || sfxSource == null)
            {
                return;
            }

            sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        /// <summary>
        /// Plays a voice-over or narration line on the voice channel.
        /// </summary>
        public void PlayVoice(AudioClip clip)
        {
            if (clip == null || voiceSource == null)
            {
                return;
            }

            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.Play();
        }

        /// <summary>
        /// Applies and optionally saves volume levels for master, music, SFX, and voice channels.
        /// </summary>
        public void SetVolumes(float master, float music, float sfx, float voice, bool persist = true)
        {
            settings.masterVolume = Mathf.Clamp01(master);
            settings.musicVolume = Mathf.Clamp01(music);
            settings.sfxVolume = Mathf.Clamp01(sfx);
            settings.voiceVolume = Mathf.Clamp01(voice);

            ApplySettings(settings);

            if (persist && SaveSystem.Instance != null)
            {
                SaveSystem.Instance.CurrentData.settings = settings;
                SaveSystem.Instance.Save();
            }
        }

        private void ApplySettings(SettingsData data)
        {
            if (data == null)
            {
                return;
            }

            settings = data;
            AudioListener.volume = Mathf.Clamp01(settings.masterVolume);

            if (musicSource != null)
            {
                musicSource.volume = Mathf.Clamp01(settings.musicVolume);
            }

            if (sfxSource != null)
            {
                sfxSource.volume = Mathf.Clamp01(settings.sfxVolume);
            }

            if (voiceSource != null)
            {
                voiceSource.volume = Mathf.Clamp01(settings.voiceVolume);
            }

            OnVolumeChanged?.Invoke(settings);
        }

        private void EnsureAudioSources()
        {
            if (musicSource == null)
            {
                musicSource = CreateChildAudioSource("MusicChannel", true);
            }

            if (sfxSource == null)
            {
                sfxSource = CreateChildAudioSource("SFXChannel", false);
            }

            if (voiceSource == null)
            {
                voiceSource = CreateChildAudioSource("VoiceChannel", false);
            }
        }

        private AudioSource CreateChildAudioSource(string childName, bool loop)
        {
            var child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }
    }
}
