using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Chapter 2 Swayamvara minigame: rotates the overhead target above the oil pool and checks steady-aim hits.
    /// </summary>
    public class SwayamvaraController : MonoBehaviour
    {
        [SerializeField] private Transform rotatingTarget;
        [SerializeField] private float rotationSpeed = 75f;
        [SerializeField] private float sweetSpotAngle = 15f;
        [SerializeField] private Text promptText;
        [SerializeField] private GameObject nextButtonObj;

        private bool completed;

        private void Start()
        {
            if (nextButtonObj != null) nextButtonObj.SetActive(false);
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnLightAttackPressed += AttemptShot;
            }

            if (promptText != null)
            {
                promptText.text = "Watch the oil pool reflection. Click Left Mouse / West Button when the emblem aligns!";
            }
        }

        private void OnDestroy()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnLightAttackPressed -= AttemptShot;
            }
        }

        private void Update()
        {
            if (rotatingTarget != null && !completed)
            {
                rotatingTarget.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.World);
            }
        }

        /// <summary>
        /// Evaluates whether the rotating overhead emblem aligns within the steady-aim window.
        /// </summary>
        public void AttemptShot()
        {
            if (completed || rotatingTarget == null) return;

            float angle = Mathf.DeltaAngle(rotatingTarget.eulerAngles.y, 0f);
            if (Mathf.Abs(angle) <= sweetSpotAngle)
            {
                completed = true;
                if (StoryManager.Instance != null) StoryManager.Instance.CompleteChapter(2);
                if (DharmaManager.Instance != null) DharmaManager.Instance.Change(5f);
                if (promptText != null) promptText.text = "Bullseye! The rotating emblem is struck true.";
                if (nextButtonObj != null) nextButtonObj.SetActive(true);
            }
            else if (promptText != null)
            {
                promptText.text = $"Missed alignment ({Mathf.Abs(angle):F0}° off). Steady your aim!";
            }
        }

        public void ProceedToCourt()
        {
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("HastinapuraCourt");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("HastinapuraCourt");
        }
    }
}
