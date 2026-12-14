using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Handles asynchronous scene loading with a smooth black screen fade transition.
    /// </summary>
    public class SceneLoader : MonoBehaviour
    {
        public static SceneLoader Instance { get; private set; }

        [SerializeField] private float fadeDuration = 0.5f;
        [SerializeField] private CanvasGroup fadeCanvasGroup;

        private bool isLoading;

        /// <summary>
        /// Raised when a scene transition begins with the target scene name.
        /// </summary>
        public event Action<string> OnSceneLoadStarted;

        /// <summary>
        /// Raised when a scene transition finishes with the loaded scene name.
        /// </summary>
        public event Action<string> OnSceneLoadCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            EnsureFadeOverlay();
        }

        /// <summary>
        /// Fades out, loads the target scene asynchronously, and fades back in.
        /// </summary>
        public void LoadScene(string sceneName)
        {
            if (isLoading || string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            isLoading = true;
            Time.timeScale = 1f;
            OnSceneLoadStarted?.Invoke(sceneName);

            yield return FadeRoutine(0f, 1f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            if (operation != null)
            {
                while (!operation.isDone)
                {
                    yield return null;
                }
            }

            yield return FadeRoutine(1f, 0f);

            isLoading = false;
            OnSceneLoadCompleted?.Invoke(sceneName);
        }

        private IEnumerator FadeRoutine(float fromAlpha, float toAlpha)
        {
            EnsureFadeOverlay();
            fadeCanvasGroup.blocksRaycasts = true;

            float elapsed = 0f;
            float duration = Mathf.Max(0.01f, fadeDuration);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                fadeCanvasGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, elapsed / duration);
                yield return null;
            }

            fadeCanvasGroup.alpha = toAlpha;
            fadeCanvasGroup.blocksRaycasts = toAlpha > 0.01f;
        }

        private void EnsureFadeOverlay()
        {
            if (fadeCanvasGroup != null)
            {
                return;
            }

            var canvasObject = new GameObject("FadeOverlayCanvas");
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            canvasObject.AddComponent<CanvasScaler>();
            fadeCanvasGroup = canvasObject.AddComponent<CanvasGroup>();
            fadeCanvasGroup.alpha = 0f;
            fadeCanvasGroup.blocksRaycasts = false;

            var imageObject = new GameObject("FadePanel");
            imageObject.transform.SetParent(canvasObject.transform, false);
            var image = imageObject.AddComponent<Image>();
            image.color = Color.black;

            var rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
