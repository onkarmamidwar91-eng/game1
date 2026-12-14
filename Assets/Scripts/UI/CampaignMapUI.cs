using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Navigates campaign nodes (Court, Gita, 18 War Days, Chakravyuha, Duels, Kaurava Path) using SaveSystem progress.
    /// </summary>
    public class CampaignMapUI : MonoBehaviour
    {
        /// <summary>
        /// Opens a scene node directly if unlocked, recording optional war day or Kaurava mode in GameSession.
        /// </summary>
        public void LaunchNode(string sceneName, int warDay = 1, bool kauravaPath = false)
        {
            if (kauravaPath && SaveSystem.Instance != null && !SaveSystem.Instance.CurrentData.kauravaPathUnlocked)
            {
                Debug.Log("[CampaignMap] Kaurava Path unlocks after completing your first ending.");
                return;
            }

            GameSession.SelectedWarDay = warDay;
            GameSession.IsKauravaPath = kauravaPath;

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
