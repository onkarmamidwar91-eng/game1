using System;
using System.Collections;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Karna's single-use Vasavi Shakti spear: 2s charge, guaranteed hit on locked target for 400 damage, and Dharma rule.
    /// </summary>
    public class VasaviShaktiBehavior : MonoBehaviour
    {
        [SerializeField] private float chargeTime = 2f;
        [SerializeField] private int damage = 400;
        [SerializeField] private float slowMoDuration = 0.5f;
        [SerializeField] private float dharmaGainOnBoss = 10f;
        [SerializeField] private float dharmaLossOnRegular = -10f;

        private bool usedThisBattle;
        private bool isCharging;

        public bool IsAvailable => !usedThisBattle;

        public event Action<bool> OnAvailabilityChanged;
        public event Action<Transform> OnVasaviImpact;

        /// <summary>
        /// Resets single-use state when a new battle starts.
        /// </summary>
        public void ResetForNewBattle()
        {
            usedThisBattle = false;
            OnAvailabilityChanged?.Invoke(true);
        }

        /// <summary>
        /// Charges for 2s and strikes the locked target without missing.
        /// </summary>
        public void ThrowAtLockedTarget(Transform target, bool isBossOrElite)
        {
            if (usedThisBattle || isCharging || target == null)
            {
                return;
            }

            StartCoroutine(ChargeAndStrikeRoutine(target, isBossOrElite));
        }

        private IEnumerator ChargeAndStrikeRoutine(Transform target, bool isBossOrElite)
        {
            isCharging = true;
            yield return new WaitForSeconds(chargeTime);
            isCharging = false;

            if (target == null)
            {
                yield break;
            }

            usedThisBattle = true;
            OnAvailabilityChanged?.Invoke(false);

            Time.timeScale = 0.35f;
            IDamageable dmgTarget = target.GetComponentInParent<IDamageable>();
            if (dmgTarget != null)
            {
                dmgTarget.TakeDamage(new DamageInfo
                {
                    amount = damage,
                    weaponType = WeaponType.Thrown,
                    source = gameObject,
                    knockback = (target.position - transform.position).normalized * 12f,
                    hitPoint = target.position,
                    isHeavy = true,
                    breaksShield = true
                });
            }

            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.Change(isBossOrElite ? dharmaGainOnBoss : dharmaLossOnRegular);
            }

            OnVasaviImpact?.Invoke(target);
            yield return new WaitForSecondsRealtime(slowMoDuration);
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
