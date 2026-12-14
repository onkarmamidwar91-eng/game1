using System;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Persistent root singleton orchestrating core game services across scenes.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private bool pauseState;

        /// <summary>
        /// True while gameplay is paused.
        /// </summary>
        public bool IsPaused => pauseState;

        /// <summary>
        /// Raised whenever the pause state toggles.
        /// </summary>
        public event Action<bool> OnPauseChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Sets the global pause state and updates Time.timeScale.
        /// </summary>
        public void SetPaused(bool paused)
        {
            pauseState = paused;
            Time.timeScale = pauseState ? 0f : 1f;
            OnPauseChanged?.Invoke(pauseState);
        }

        /// <summary>
        /// Toggles between paused and active gameplay.
        /// </summary>
        public void TogglePause()
        {
            SetPaused(!pauseState);
        }
    }
}
