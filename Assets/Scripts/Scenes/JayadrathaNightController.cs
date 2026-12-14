using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Day 14 controller: timed sunset vow against Jayadratha followed by Karna's Night Battle Vasavi Shakti sequence.
    /// </summary>
    public class JayadrathaNightController : MonoBehaviour
    {
        [SerializeField] private float sunsetTimeLimit = 90f;
        [SerializeField] private Text clockText;
        [SerializeField] private VasaviShaktiBehavior karnaVasavi;
        [SerializeField] private Transform ghatotkachaTarget;

        private float remainingTime;
        private bool krishnaShieldTriggered;
        private bool nightPhaseStarted;

        public event Action OnSunsetVowCompleted;
        public event Action OnNightBattleStarted;

        private void Start()
        {
            remainingTime = sunsetTimeLimit;
        }

        private void Update()
        {
            if (nightPhaseStarted) return;

            remainingTime -= Time.deltaTime;
            if (!krishnaShieldTriggered && remainingTime <= 15f)
            {
                krishnaShieldTriggered = true;
                remainingTime += 12f; // Krishna's sun-obscuring intervention grants a brief reprieve
            }

            if (clockText != null)
            {
                clockText.text = $"Before Sunset: {Mathf.Max(0f, remainingTime):F0}s";
            }

            if (remainingTime <= 0f)
            {
                BeginNightBattle();
            }
        }

        /// <summary>
        /// Completes the daylight Jayadratha objective and shifts into the Night Battle phase.
        /// </summary>
        public void CompleteJayadrathaVow()
        {
            OnSunsetVowCompleted?.Invoke();
            BeginNightBattle();
        }

        /// <summary>
        /// Fires Karna's forced Vasavi Shakti choice during the Night Battle.
        /// </summary>
        public void TriggerNightVasaviChoice(bool targetGhatotkachaBoss)
        {
            if (karnaVasavi != null && ghatotkachaTarget != null)
            {
                karnaVasavi.ThrowAtLockedTarget(ghatotkachaTarget, targetGhatotkachaBoss);
            }
        }

        private void BeginNightBattle()
        {
            if (nightPhaseStarted) return;
            nightPhaseStarted = true;
            RenderSettings.fogColor = new Color(0.10f, 0.10f, 0.18f);
            RenderSettings.fogDensity = 0.016f;
            if (clockText != null) clockText.text = "Night Battle — Karna faces Ghatotkacha";
            if (SaveSystem.Instance != null) SaveSystem.Instance.SetFurthestWarDay(15);
            OnNightBattleStarted?.Invoke();
        }
    }
}
