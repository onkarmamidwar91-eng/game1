using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Enemies;
using Kurukshetra.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Updates Battlefield HUD (health, dharma, astra cooldown, wave counter) and Pause/Victory/Defeat panels.
    /// </summary>
    public class BattleHUD : MonoBehaviour
    {
        [SerializeField] private Slider healthSlider;
        [SerializeField] private Slider dharmaSlider;
        [SerializeField] private Text astraStatusText;
        [SerializeField] private Text waveCounterText;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private GameObject defeatPanel;

        [SerializeField] private HeroHealth heroHealth;
        [SerializeField] private AstraController astraController;
        [SerializeField] private WaveSpawner waveSpawner;
        [SerializeField] private Image heroPortraitImage;

        /// <summary>
        /// Wires HUD listeners to player, AstraController, and WaveSpawner instances.
        /// </summary>
        public void Bind(HeroHealth health, AstraController astra, WaveSpawner spawner)
        {
            heroHealth = health;
            astraController = astra;
            waveSpawner = spawner;

            if (heroHealth != null)
            {
                heroHealth.OnHealthChanged -= UpdateHealth;
                heroHealth.OnDeath -= ShowDefeat;
                heroHealth.OnHealthChanged += UpdateHealth;
                heroHealth.OnDeath += ShowDefeat;
                UpdateHealth(heroHealth.CurrentHealth, heroHealth.MaxHealth);
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnWaveStarted -= UpdateWave;
                waveSpawner.OnAllWavesCleared -= ShowVictory;
                waveSpawner.OnWaveStarted += UpdateWave;
                waveSpawner.OnAllWavesCleared += ShowVictory;
            }
        }

        private void Start()
        {
            if (heroHealth == null) heroHealth = FindFirstObjectByType<HeroHealth>();
            if (astraController == null) astraController = FindFirstObjectByType<AstraController>();
            if (waveSpawner == null) waveSpawner = FindFirstObjectByType<WaveSpawner>();
            Bind(heroHealth, astraController, waveSpawner);

            if (heroPortraitImage != null && GameSession.SelectedHero != null && GameSession.SelectedHero.Portrait != null)
            {
                heroPortraitImage.sprite = GameSession.SelectedHero.Portrait;
            }

            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.OnChanged += UpdateDharma;
                UpdateDharma(DharmaManager.Instance.Value);
            }

            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnPausePressed += TogglePause;
            }
        }

        private void OnDestroy()
        {
            if (heroHealth != null)
            {
                heroHealth.OnHealthChanged -= UpdateHealth;
                heroHealth.OnDeath -= ShowDefeat;
            }

            if (waveSpawner != null)
            {
                waveSpawner.OnWaveStarted -= UpdateWave;
                waveSpawner.OnAllWavesCleared -= ShowVictory;
            }

            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.OnChanged -= UpdateDharma;
            }

            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnPausePressed -= TogglePause;
            }
        }

        private void Update()
        {
            if (astraStatusText != null && astraController != null && astraController.EquippedAstra != null)
            {
                float cd = astraController.CooldownRemaining;
                astraStatusText.text = cd > 0f
                    ? $"{astraController.EquippedAstra.AstraName}: {cd:F1}s"
                    : $"{astraController.EquippedAstra.AstraName} (Cost {astraController.EquippedAstra.DharmaCost:F0})";
            }
        }

        /// <summary>
        /// Toggles pause overlay and GameManager pause state.
        /// </summary>
        public void TogglePause()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.TogglePause();
            if (pausePanel != null)
            {
                pausePanel.SetActive(GameManager.Instance.IsPaused);
            }
        }

        /// <summary>
        /// Returns to the MainMenu scene.
        /// </summary>
        public void ReturnToMenu()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("MainMenu");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        public void OpenCampaignMap()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("CampaignMap");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("CampaignMap");
        }

        private void UpdateHealth(int current, int max)
        {
            if (healthSlider != null && max > 0)
            {
                healthSlider.value = (float)current / max;
            }
        }

        private void UpdateDharma(float value)
        {
            if (dharmaSlider != null)
            {
                dharmaSlider.value = value / 100f;
            }
        }

        private void UpdateWave(int current, int total)
        {
            if (waveCounterText != null)
            {
                waveCounterText.text = $"Wave {current} / {total}";
            }
        }

        public void ShowVictory()
        {
            if (victoryPanel != null) victoryPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ShowDefeat()
        {
            if (defeatPanel != null) defeatPanel.SetActive(true);
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
