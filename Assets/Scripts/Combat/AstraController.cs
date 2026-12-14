using System;
using System.Collections;
using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Manages Astra equipping, charging, restriction checks, Dharma spending, and bow-socket injection.
    /// </summary>
    public class AstraController : MonoBehaviour
    {
        [SerializeField] private AstraData equippedAstra;
        [SerializeField] private Transform castOrigin;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private HitFeedback hitFeedback;
        [SerializeField] private string heroId = "Arjuna";

        private readonly Dictionary<AstraData, int> usesRemaining = new Dictionary<AstraData, int>();
        private float nextCastTime;
        private bool isCharging;
        private Coroutine chargeRoutine;

        public AstraData EquippedAstra => equippedAstra;
        public float CooldownRemaining => Mathf.Max(0f, nextCastTime - Time.time);
        public bool IsCharging => isCharging;

        public event Action<AstraData> OnAstraEquipped;
        public event Action<AstraData, float> OnChargeProgress;
        public event Action<AstraData> OnAstraCast;
        public event Action<string> OnAstraBlocked;

        private void Awake()
        {
            if (weaponController == null) weaponController = GetComponent<WeaponController>();
            if (hitFeedback == null) hitFeedback = GetComponent<HitFeedback>();
        }

        private void Start()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnAstraPressed += TryBeginCast;
            }
        }

        private void OnDestroy()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnAstraPressed -= TryBeginCast;
            }
        }

        /// <summary>
        /// Equips an AstraData asset and initializes its battle usage count.
        /// </summary>
        public void EquipAstra(AstraData astra, string activeHeroId = null)
        {
            CancelCast();
            equippedAstra = astra;
            if (!string.IsNullOrEmpty(activeHeroId))
            {
                heroId = activeHeroId;
            }

            if (astra != null && !usesRemaining.ContainsKey(astra))
            {
                usesRemaining[astra] = Mathf.Max(1, astra.UsesPerBattle);
            }

            OnAstraEquipped?.Invoke(astra);
        }

        /// <summary>
        /// Validates hero, Dharma minimum, Dharma cost, cooldown, and uses; then starts charging the Astra.
        /// </summary>
        public void TryBeginCast()
        {
            if (isCharging || equippedAstra == null)
            {
                return;
            }

            if (!CanCast(out string reason))
            {
                OnAstraBlocked?.Invoke(reason);
                return;
            }

            chargeRoutine = StartCoroutine(ChargeAndReleaseRoutine(equippedAstra));
        }

        /// <summary>
        /// Cancels an active Astra charge without spending Dharma or uses.
        /// </summary>
        public void CancelCast()
        {
            if (chargeRoutine != null)
            {
                StopCoroutine(chargeRoutine);
                chargeRoutine = null;
            }

            isCharging = false;
            OnChargeProgress?.Invoke(equippedAstra, 0f);
        }

        /// <summary>
        /// Returns true if the equipped Astra meets cooldown, use limit, hero, and Dharma requirements.
        /// </summary>
        public bool CanCast(out string blockedReason)
        {
            blockedReason = string.Empty;
            if (equippedAstra == null)
            {
                blockedReason = "No Astra equipped.";
                return false;
            }

            if (Time.time < nextCastTime)
            {
                blockedReason = $"Astra cooling down ({CooldownRemaining:F1}s).";
                return false;
            }

            if (!equippedAstra.IsHeroAllowed(heroId))
            {
                blockedReason = $"{equippedAstra.AstraName} cannot be invoked by {heroId}.";
                return false;
            }

            if (usesRemaining.TryGetValue(equippedAstra, out int left) && left <= 0)
            {
                blockedReason = $"{equippedAstra.AstraName} has no remaining uses this battle.";
                return false;
            }

            float currentDharma = DharmaManager.Instance != null ? DharmaManager.Instance.Value : 0f;
            if (currentDharma < equippedAstra.MinimumDharmaRequired)
            {
                blockedReason = $"{equippedAstra.AstraName} requires at least {equippedAstra.MinimumDharmaRequired:F0} Dharma.";
                return false;
            }

            if (currentDharma < equippedAstra.DharmaCost)
            {
                blockedReason = $"Not enough Dharma ({equippedAstra.DharmaCost:F0} required).";
                return false;
            }

            return true;
        }

        private IEnumerator ChargeAndReleaseRoutine(AstraData astra)
        {
            isCharging = true;
            float elapsed = 0f;
            float chargeTime = Mathf.Max(0.05f, astra.ChargeTime);

            while (elapsed < chargeTime)
            {
                elapsed += Time.deltaTime;
                OnChargeProgress?.Invoke(astra, Mathf.Clamp01(elapsed / chargeTime));
                yield return null;
            }

            isCharging = false;
            chargeRoutine = null;

            if (DharmaManager.Instance != null && !DharmaManager.Instance.TrySpend(astra.DharmaCost))
            {
                OnAstraBlocked?.Invoke("Insufficient Dharma at release.");
                yield break;
            }

            if (!usesRemaining.ContainsKey(astra))
            {
                usesRemaining[astra] = Mathf.Max(1, astra.UsesPerBattle);
            }

            usesRemaining[astra] = Mathf.Max(0, usesRemaining[astra] - 1);
            nextCastTime = Time.time + astra.Cooldown;

            if (astra.CastSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(astra.CastSfx);
            }

            ReleaseAstraEffect(astra);
            OnAstraCast?.Invoke(astra);
        }

        private void ReleaseAstraEffect(AstraData astra)
        {
            Transform origin = castOrigin != null ? castOrigin : transform;
            Vector3 spawnPos = origin.position + Vector3.up * 1.2f + origin.forward * 0.8f;

            // Bow socket integration: if using a bow and VfxPrefab carries a ProjectileBase, replace next shot or fire immediately
            bool usingBow = weaponController != null && weaponController.CurrentWeapon != null &&
                            weaponController.CurrentWeapon.WeaponType == WeaponType.Bow;

            if (astra.VfxPrefab != null)
            {
                ProjectileBase proj = astra.VfxPrefab.GetComponent<ProjectileBase>();
                if (usingBow && proj != null)
                {
                    weaponController.QueueAstraProjectileOverride(proj);
                    return;
                }

                GameObject instance = Instantiate(astra.VfxPrefab, spawnPos, Quaternion.LookRotation(origin.forward));
                AstraEffectBase effect = instance.GetComponent<AstraEffectBase>();
                if (effect != null)
                {
                    effect.Execute(astra, gameObject, spawnPos, origin.forward);
                }
                else
                {
                    Destroy(instance, 4f);
                }
            }

            if (hitFeedback != null)
            {
                hitFeedback.TriggerHitStop(0.06f);
            }
        }
    }
}
