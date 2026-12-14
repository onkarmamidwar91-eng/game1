using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using Kurukshetra.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Chapter 1 Tournament controller: manages the stoodForKarna moral choice and sunset duel timer.
    /// </summary>
    public class TournamentController : MonoBehaviour
    {
        [SerializeField] private DialogueUI dialogueUI;
        [SerializeField] private DialogueData tournamentDialogue;
        [SerializeField] private Text statusText;
        [SerializeField] private float sunsetDuelDuration = 30f;
        [SerializeField] private TargetDummy karnaTarget;
        [SerializeField] private GameObject nextChapterButtonObj;
        [SerializeField] private GameObject playerRoot;

        private bool duelRunning;
        private float duelTimer;
        private int lastKarnaHp;
        private int hitsLanded;

        private void Start()
        {
            if (nextChapterButtonObj != null) nextChapterButtonObj.SetActive(false);
            if (playerRoot != null) playerRoot.SetActive(false);
            if (karnaTarget != null) lastKarnaHp = karnaTarget.CurrentHealth;
            if (dialogueUI != null && tournamentDialogue != null)
            {
                dialogueUI.OnConversationCompleted += HandleDialogueDone;
                dialogueUI.StartConversation(tournamentDialogue);
            }
            else if (statusText != null)
            {
                statusText.text = "Tournament Grounds: Practice with Gandiva, then face Karna until sunset.";
            }
        }

        private void OnDestroy()
        {
            if (dialogueUI != null)
            {
                dialogueUI.OnConversationCompleted -= HandleDialogueDone;
            }
        }

        private void Update()
        {
            if (!duelRunning) return;
            if (karnaTarget != null && karnaTarget.CurrentHealth != lastKarnaHp)
            {
                if (karnaTarget.CurrentHealth < lastKarnaHp) hitsLanded++;
                lastKarnaHp = karnaTarget.CurrentHealth;
            }

            duelTimer -= Time.deltaTime;
            if (statusText != null)
            {
                statusText.text = $"Sunset Duel with Karna — {Mathf.Max(0f, duelTimer):F0}s | Hits Landed: {hitsLanded} (LMB to shoot Gandiva)";
            }

            if (duelTimer <= 0f)
            {
                duelRunning = false;
                if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(1);
                if (statusText != null) statusText.text = $"The sun sets over Hastinapura. Duel ends in a draw ({hitsLanded} hits).";
                if (nextChapterButtonObj != null) nextChapterButtonObj.SetActive(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void HandleDialogueDone(DialogueData data)
        {
            if (dialogueUI != null) dialogueUI.gameObject.SetActive(false);
            if (playerRoot != null) playerRoot.SetActive(true);
            duelRunning = true;
            duelTimer = sunsetDuelDuration;
        }

        public void ProceedToSwayamvara()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("SwayamvaraHall");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("SwayamvaraHall");
        }
    }
}
