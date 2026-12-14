using System;
using System.Collections;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Plays hit stop, spawns impact VFX/SFX, and emits camera shake impulses on combat hits.
    /// </summary>
    public class HitFeedback : MonoBehaviour
    {
        [SerializeField] private float defaultHitStopDuration = 0.05f;
        [SerializeField] private float defaultShakeIntensity = 0.25f;

        private Coroutine hitStopRoutine;

        /// <summary>
        /// Raised so camera controllers or Cinemachine impulse sources can trigger screen shake.
        /// </summary>
        public event Action<float> OnCameraShakeRequested;

        /// <summary>
        /// Triggers hit feedback for a delivered DamageInfo with optional weapon VFX and SFX.
        /// </summary>
        public void PlayHit(DamageInfo info, GameObject vfxPrefab = null, AudioClip sfxClip = null, float customHitStop = -1f)
        {
            if (vfxPrefab != null)
            {
                Destroy(Instantiate(vfxPrefab, info.hitPoint, Quaternion.identity), 2f);
            }

            if (sfxClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(sfxClip);
            }

            float shake = info.isHeavy ? defaultShakeIntensity * 1.6f : defaultShakeIntensity;
            OnCameraShakeRequested?.Invoke(shake);

            float stopTime = customHitStop >= 0f ? customHitStop : (info.isHeavy ? defaultHitStopDuration : 0f);
            if (stopTime > 0f)
            {
                TriggerHitStop(stopTime);
            }
        }

        /// <summary>
        /// Briefly pauses Time.timeScale using unscaled time for heavy impact weight.
        /// </summary>
        public void TriggerHitStop(float duration)
        {
            if (hitStopRoutine != null)
            {
                StopCoroutine(hitStopRoutine);
            }

            hitStopRoutine = StartCoroutine(HitStopCoroutine(duration));
        }

        private IEnumerator HitStopCoroutine(float duration)
        {
            float previousScale = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused)
            {
                Time.timeScale = previousScale > 0.1f ? previousScale : 1f;
            }

            hitStopRoutine = null;
        }
    }
}
