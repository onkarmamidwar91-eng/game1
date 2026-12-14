using Kurukshetra.Core;
using Kurukshetra.Story;
using Kurukshetra.UI;
using UnityEngine;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Chapter 7 Gita Interlude: slows time, orbits the chariot camera, and grants permanent upgrade buffs via dialogue.
    /// </summary>
    public class GitaInterludeController : MonoBehaviour
    {
        [SerializeField] private Transform chariotCenter;
        [SerializeField] private Camera orbitCamera;
        [SerializeField] private float orbitRadius = 7.5f;
        [SerializeField] private float orbitSpeed = 6f;
        [SerializeField] private DialogueUI dialogueUI;
        [SerializeField] private DialogueData gitaDialogue;

        private float angle;

        private void Start()
        {
            if (orbitCamera == null) orbitCamera = Camera.main;
            if (dialogueUI != null)
            {
                dialogueUI.OnConversationCompleted += FinishInterlude;
                if (gitaDialogue != null)
                {
                    dialogueUI.StartConversation(gitaDialogue);
                }
            }
        }

        private void OnDestroy()
        {
            if (dialogueUI != null)
            {
                dialogueUI.OnConversationCompleted -= FinishInterlude;
            }
        }

        private void Update()
        {
            if (orbitCamera != null && chariotCenter != null)
            {
                angle += orbitSpeed * Time.unscaledDeltaTime;
                float rad = angle * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Cos(rad) * orbitRadius, 2.8f, Mathf.Sin(rad) * orbitRadius);
                orbitCamera.transform.position = chariotCenter.position + offset;
                orbitCamera.transform.LookAt(chariotCenter.position + Vector3.up * 1.4f);
            }
        }

        /// <summary>
        /// Skips directly to the Battlefield while granting a baseline Gita insight buff.
        /// </summary>
        public void SkipInterlude()
        {
            GrantPermanentBuff("Gita_SteadfastMind");
            FinishInterlude(gitaDialogue);
        }

        /// <summary>
        /// Grants a named permanent upgrade point stored in SaveSystem.
        /// </summary>
        public void GrantPermanentBuff(string buffId)
        {
            if (SaveSystem.Instance != null && !string.IsNullOrEmpty(buffId) &&
                !SaveSystem.Instance.CurrentData.unlockedGitaBuffs.Contains(buffId))
            {
                SaveSystem.Instance.CurrentData.unlockedGitaBuffs.Add(buffId);
                SaveSystem.Instance.Save();
            }
        }

        private void FinishInterlude(DialogueData data)
        {
            if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(7);
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("Battlefield");
        }
    }
}
