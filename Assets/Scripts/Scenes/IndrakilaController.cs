using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Chapter 4 Indrakila Forest duel: resolved by holding back and showing respect (Hold Block/Heavy) to earn Pashupatastra.
    /// </summary>
    public class IndrakilaController : MonoBehaviour
    {
        [SerializeField] private float respectHoldRequired = 2.5f;
        [SerializeField] private Text instructionText;
        [SerializeField] private GameObject nextButtonObj;

        private float respectTimer;
        private bool resolved;

        private void Start()
        {
            if (nextButtonObj != null) nextButtonObj.SetActive(false);
            if (instructionText != null)
            {
                instructionText.text = "The Kirata hunter stands unyielding. Lower your bow (hold Right Mouse / North Button) to show reverence.";
            }
        }

        private void Update()
        {
            if (resolved) return;

            bool holdingRespect = InputManager.Instance != null && InputManager.Instance.IsHeavyHeld;
            if (holdingRespect)
            {
                respectTimer += Time.deltaTime;
                if (instructionText != null)
                {
                    instructionText.text = $"Showing reverence... {respectTimer:F1} / {respectHoldRequired:F1}s";
                }

                if (respectTimer >= respectHoldRequired)
                {
                    CompleteIndrakila();
                }
            }
            else
            {
                respectTimer = Mathf.Max(0f, respectTimer - Time.deltaTime * 0.5f);
            }
        }

        private void CompleteIndrakila()
        {
            resolved = true;
            if (DharmaManager.Instance != null) DharmaManager.Instance.Change(10f);
            if (SaveSystem.Instance != null && !SaveSystem.Instance.CurrentData.unlockedAstras.Contains("Pashupatastra"))
            {
                SaveSystem.Instance.CurrentData.unlockedAstras.Add("Pashupatastra");
                SaveSystem.Instance.Save();
            }

            if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(4);
            if (instructionText != null)
            {
                instructionText.text = "Mahadeva reveals his form and bestows the Pashupatastra!";
            }
            if (nextButtonObj != null) nextButtonObj.SetActive(true);
        }

        public void ProceedToCampaignMap()
        {
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("CampaignMap");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("CampaignMap");
        }
    }
}
