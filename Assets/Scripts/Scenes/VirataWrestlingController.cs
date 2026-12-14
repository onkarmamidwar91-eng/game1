using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Chapter 5 Virata court controller: Bhima's brawling duel against the champion wrestler before the Cattle Raid.
    /// </summary>
    public class VirataWrestlingController : MonoBehaviour, IDamageable
    {
        [SerializeField] private int championHealth = 180;
        [SerializeField] private Text statusText;

        private bool defeated;

        private void Start()
        {
            if (statusText != null)
            {
                statusText.text = "Virata Court: Defeat the champion wrestler, then defend the borders as Arjuna.";
            }
        }

        /// <summary>
        /// Receives Bhima's mace/brawling hits and transitions to the Chapter 5 Cattle Raid battlefield.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (defeated) return;
            championHealth = Mathf.Max(0, championHealth - Mathf.Max(1, info.amount));
            if (championHealth == 0)
            {
                defeated = true;
                if (DharmaManager.Instance != null) DharmaManager.Instance.Change(5f);
                if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(5);
                if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("Battlefield");
            }
        }
    }
}
