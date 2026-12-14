using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Rotates a ring of HeroData slots on the Hero Dais and stores the confirmed hero in GameSession.
    /// </summary>
    public class HeroSelectUI : MonoBehaviour
    {
        [SerializeField] private List<HeroData> heroes = new List<HeroData>();
        [SerializeField] private Transform daisRingPivot;
        [SerializeField] private Text heroNameText;
        [SerializeField] private Text statsText;
        [SerializeField] private Text lockStatusText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Image heroPortraitImage;
        [SerializeField] private string nextSceneName = "Battlefield";

        private int currentIndex;
        private float targetYaw;

        private void Start()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnAstraPressed += PreviousHero;
                InputManager.Instance.OnSpecialPressed += NextHero;
            }

            RefreshSelection();
        }

        private void OnDestroy()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnAstraPressed -= PreviousHero;
                InputManager.Instance.OnSpecialPressed -= NextHero;
            }
        }

        private void Update()
        {
            if (daisRingPivot != null)
            {
                Quaternion goal = Quaternion.Euler(0f, targetYaw, 0f);
                daisRingPivot.rotation = Quaternion.Slerp(daisRingPivot.rotation, goal, 7f * Time.deltaTime);
            }
        }

        /// <summary>
        /// Cycles to the next hero on the dais.
        /// </summary>
        public void NextHero()
        {
            if (heroes.Count == 0) return;
            currentIndex = (currentIndex + 1) % heroes.Count;
            RefreshSelection();
        }

        /// <summary>
        /// Cycles to the previous hero on the dais.
        /// </summary>
        public void PreviousHero()
        {
            if (heroes.Count == 0) return;
            currentIndex = (currentIndex - 1 + heroes.Count) % heroes.Count;
            RefreshSelection();
        }

        /// <summary>
        /// Confirms the selected hero in GameSession and loads the target combat scene.
        /// </summary>
        public void ConfirmHero()
        {
            if (heroes.Count == 0) return;
            HeroData chosen = heroes[currentIndex];
            if (chosen == null) return;

            GameSession.SelectedHero = chosen;
            GameSession.SelectedHeroId = chosen.HeroId;

            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(nextSceneName);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
            }
        }

        private void RefreshSelection()
        {
            if (heroes.Count == 0) return;
            HeroData hero = heroes[currentIndex];
            if (hero == null) return;

            targetYaw = -(360f / heroes.Count) * currentIndex;
            bool unlocked = SaveSystem.Instance == null || SaveSystem.Instance.IsHeroUnlocked(hero.HeroId);

            if (heroPortraitImage != null)
            {
                heroPortraitImage.sprite = hero.Portrait;
                heroPortraitImage.enabled = hero.Portrait != null;
            }

            if (heroNameText != null)
            {
                heroNameText.text = $"{hero.HeroName} — {hero.Role}";
            }

            if (statsText != null)
            {
                statsText.text = $"HP: {hero.MaxHealth}   Speed: {hero.MoveSpeed:F1}\nWeapon: {hero.SignatureWeaponName}   Astra: {hero.SignatureAstraName}";
            }

            if (lockStatusText != null)
            {
                lockStatusText.text = unlocked ? "Unlocked" : "Locked (Progress in Campaign)";
            }

            if (confirmButton != null)
            {
                confirmButton.interactable = unlocked;
            }
        }
    }
}
