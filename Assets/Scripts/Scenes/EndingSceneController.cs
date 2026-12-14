using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Act III Aftermath and Coronation controller: evaluates the player's ending and unlocks the Kaurava Path.
    /// </summary>
    public class EndingSceneController : MonoBehaviour
    {
        [SerializeField] private Text endingTitleText;
        [SerializeField] private Text endingSummaryText;
        [SerializeField] private GameObject himalayaWalkGroup;

        private void Start()
        {
            EndingType ending = StoryManager.Instance != null ? StoryManager.Instance.EvaluateEnding() : EndingType.CostOfVictory;
            if (StoryManager.Instance != null)
            {
                StoryManager.Instance.UnlockKauravaPath();
            }

            ApplyEndingPresentation(ending);
        }

        /// <summary>
        /// Returns to the Main Menu after viewing the ending.
        /// </summary>
        public void ReturnToMainMenu()
        {
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("MainMenu");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private void ApplyEndingPresentation(EndingType ending)
        {
            if (himalayaWalkGroup != null)
            {
                himalayaWalkGroup.SetActive(ending == EndingType.Dharmaraja);
            }

            if (endingTitleText == null || endingSummaryText == null) return;

            switch (ending)
            {
                case EndingType.Dharmaraja:
                    endingTitleText.text = "Ending A — The Dharmaraja";
                    endingSummaryText.text = "Yudhishthira rules with humility and justice. When their duty is complete, the brothers turn toward the quiet snows of the Himalayas. (Kaurava Path unlocked.)";
                    break;
                case EndingType.CostOfVictory:
                    endingTitleText.text = "Ending B — The Cost of Victory";
                    endingSummaryText.text = "A steady kingdom rises from the ashes of Kurukshetra, forever shaped by sorrow and remembrance. (Kaurava Path unlocked.)";
                    break;
                default:
                    endingTitleText.text = "Ending C — The Hollow Throne";
                    endingSummaryText.text = "The silent court honors a victory won at too steep a moral price. (Kaurava Path unlocked.)";
                    break;
            }
        }
    }
}
