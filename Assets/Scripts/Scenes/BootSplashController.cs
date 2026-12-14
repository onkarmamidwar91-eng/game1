using System.Collections;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Displays the Boot studio splash briefly and transitions into the MainMenu scene.
    /// </summary>
    public class BootSplashController : MonoBehaviour
    {
        [SerializeField] private float splashDuration = 1.5f;
        [SerializeField] private string nextSceneName = "MainMenu";

        private IEnumerator Start()
        {
            yield return new WaitForSeconds(splashDuration);

            if (SceneLoader.Instance != null)
            {
                SceneLoader.Instance.LoadScene(nextSceneName);
            }
        }
    }
}
