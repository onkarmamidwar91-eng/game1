using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Day 15 controller: manages Yudhishthira's droneChoice flag and triggers Ashwatthama's Narayanastra survival sequence.
    /// </summary>
    public class DronaAshwatthamaController : MonoBehaviour
    {
        [SerializeField] private GameObject choicePanel;
        [SerializeField] private NarayanastraController narayanastra;
        [SerializeField] private Transform playerTarget;

        public event Action OnDronaDisarmed;

        private void Start()
        {
            if (playerTarget == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null) playerTarget = p.transform;
            }
        }

        /// <summary>
        /// Records Yudhishthira's half-truth choice (flag droneChoice) and begins Ashwatthama's Narayanastra phase.
        /// </summary>
        public void ResolveDronaChoice(bool repeatedHalfTruth)
        {
            if (choicePanel != null) choicePanel.SetActive(false);

            if (StoryManager.Instance != null)
            {
                StoryManager.Instance.SetFlag(StoryFlagIds.DroneChoice, repeatedHalfTruth);
            }

            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.Change(repeatedHalfTruth ? -12f : 12f);
            }

            OnDronaDisarmed?.Invoke();

            if (narayanastra != null && playerTarget != null)
            {
                narayanastra.BeginNarayanastra(
                    playerTarget,
                    () => InputManager.Instance != null && InputManager.Instance.IsHeavyHeld,
                    () => false
                );
            }
        }
    }
}
