using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Scrolls the Credits text upward and returns to MainMenu on completion or user skip.
    /// </summary>
    public class CreditsUI : MonoBehaviour
    {
        [SerializeField] private RectTransform scrollingBlock;
        [SerializeField] private float scrollSpeed = 48f;
        [SerializeField] private float endY = 950f;

        private void Start()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnPausePressed += ReturnToMainMenu;
            }
        }

        private void OnDestroy()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnPausePressed -= ReturnToMainMenu;
            }
        }

        private void Update()
        {
            if (scrollingBlock == null) return;
            scrollingBlock.anchoredPosition += Vector2.up * (scrollSpeed * Time.deltaTime);
            if (scrollingBlock.anchoredPosition.y >= endY)
            {
                ReturnToMainMenu();
            }
        }

        /// <summary>
        /// Returns immediately to MainMenu.
        /// </summary>
        public void ReturnToMainMenu()
        {
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("MainMenu");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }
    }
}
