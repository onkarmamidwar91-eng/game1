using Kurukshetra.Core;
using Kurukshetra.Story;
using Kurukshetra.UI;
using UnityEngine;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Reveals a continuation button once a story scene's DialogueUI completes.
    /// </summary>
    public class StoryDialogueProgression : MonoBehaviour
    {
        [SerializeField] private DialogueUI dialogueUI;
        [SerializeField] private int chapterNumber = 3;
        [SerializeField] private string nextSceneName = "IndrakilaForest";
        [SerializeField] private GameObject continueButtonObj;

        private void Start()
        {
            if (continueButtonObj != null) continueButtonObj.SetActive(false);
            if (dialogueUI != null)
            {
                dialogueUI.OnConversationCompleted += HandleDone;
            }
        }

        private void OnDestroy()
        {
            if (dialogueUI != null)
            {
                dialogueUI.OnConversationCompleted -= HandleDone;
            }
        }

        private void HandleDone(DialogueData data)
        {
            if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(chapterNumber);
            if (continueButtonObj != null) continueButtonObj.SetActive(true);
        }

        public void ProceedNext()
        {
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene(nextSceneName);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(nextSceneName);
        }
    }
}
