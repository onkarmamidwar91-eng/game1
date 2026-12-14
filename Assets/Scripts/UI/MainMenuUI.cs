using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Controls MainMenu navigation (Play, Continue, Settings, Chapter Select, Quit) with keyboard/gamepad focus.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private Button firstSelectedButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float cameraDriftSpeed = 0.2f;

        private Vector3 camStartPos;

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (cameraTransform != null)
            {
                camStartPos = cameraTransform.position;
            }

            if (firstSelectedButton != null && EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(firstSelectedButton.gameObject);
            }
        }

        private void Update()
        {
            if (cameraTransform != null)
            {
                float drift = Mathf.Sin(Time.time * cameraDriftSpeed) * 1.4f;
                cameraTransform.position = camStartPos + new Vector3(drift, 0f, 0f);
            }
        }

        /// <summary>
        /// Opens HeroSelect for a fresh run.
        /// </summary>
        public void Play()
        {
            LoadTargetScene("HeroSelect");
        }

        /// <summary>
        /// Continues into the CampaignMap using saved progress.
        /// </summary>
        public void ContinueGame()
        {
            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.Load();
            }

            LoadTargetScene("CampaignMap");
        }

        /// <summary>
        /// Opens the CampaignMap / Chapter Select screen.
        /// </summary>
        public void OpenChapterSelect()
        {
            LoadTargetScene("CampaignMap");
        }

        /// <summary>
        /// Toggles the Settings panel overlay.
        /// </summary>
        public void ToggleSettings(bool show)
        {
            if (settingsPanel != null)
            {
                settingsPanel.SetActive(show);
            }
        }

        /// <summary>
        /// Exits the application.
        /// </summary>
        public void QuitGame()
        {
            Application.Quit();
        }

        private void LoadTargetScene(string sceneName)
        {
            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(sceneName);
            }
            else
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
            }
        }
    }
}
