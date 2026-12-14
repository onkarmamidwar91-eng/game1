using System;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Tracks the player's Dharma alignment (0 to 100) and broadcasts updates.
    /// </summary>
    public class DharmaManager : MonoBehaviour
    {
        public static DharmaManager Instance { get; private set; }

        [SerializeField] private float startingDharma = 50f;

        /// <summary>
        /// Current Dharma value clamped between 0 and 100.
        /// </summary>
        public float Value { get; private set; }

        /// <summary>
        /// Optional modifier applied to gains (e.g., Yudhishthira's Dharmaraja passive).
        /// </summary>
        public float GainMultiplier { get; set; } = 1f;

        /// <summary>
        /// Optional modifier applied to losses (e.g., Yudhishthira's Dharmaraja passive).
        /// </summary>
        public float LossMultiplier { get; set; } = 1f;

        /// <summary>
        /// Raised whenever the Dharma value is updated via Change or SetValue.
        /// </summary>
        public event Action<float> OnChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            Value = Mathf.Clamp(startingDharma, 0f, 100f);
        }

        private void Start()
        {
            OnChanged?.Invoke(Value);
        }

        /// <summary>
        /// Adjusts Dharma by the given amount, clamping between 0 and 100, and raises OnChanged once.
        /// </summary>
        public void Change(float amount)
        {
            float scaled = amount >= 0f ? amount * GainMultiplier : amount * LossMultiplier;
            Value = Mathf.Clamp(Value + scaled, 0f, 100f);
            OnChanged?.Invoke(Value);
        }

        /// <summary>
        /// Attempts to spend Dharma if enough is available; returns true on success.
        /// </summary>
        public bool TrySpend(float amount)
        {
            if (amount < 0f || Value < amount)
            {
                return false;
            }

            Value = Mathf.Clamp(Value - amount, 0f, 100f);
            OnChanged?.Invoke(Value);
            return true;
        }

        /// <summary>
        /// Sets Dharma directly (used when loading from save data) and notifies listeners.
        /// </summary>
        public void SetValue(float value)
        {
            Value = Mathf.Clamp(value, 0f, 100f);
            OnChanged?.Invoke(Value);
        }
    }
}
