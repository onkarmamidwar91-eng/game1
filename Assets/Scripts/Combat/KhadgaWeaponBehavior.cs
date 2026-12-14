using System;
using System.Collections;
using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Nakula's Khadga sword: fast 4-hit combo (14 dmg), dodge-cancelable swings, Horse Rush Dash (35 dmg), and perfect-dodge counter.
    /// </summary>
    public class KhadgaWeaponBehavior : MonoBehaviour
    {
        [SerializeField] private HitDetector hitDetector;
        [SerializeField] private int comboDamage = 14;
        [SerializeField] private int dashDamage = 35;
        [SerializeField] private float dashDistance = 7f;
        [SerializeField] private float dashDuration = 0.25f;
        [SerializeField] private float dashCooldown = 7f;
        [SerializeField] private int counterSlashDamage = 28;
        [SerializeField] private float counterSlowMoDuration = 0.25f;

        private int comboStep;
        private float lastSwingTime;
        private float nextDashTime;
        private bool isAttacking;
        public bool IsAttacking => isAttacking;
        private bool isDashing;
        private bool counterWindowActive;
        private Coroutine activeAttackRoutine;

        public event Action OnDodgeCancel;
        public event Action OnCounterSlashTriggered;

        private void Awake()
        {
            if (hitDetector == null) hitDetector = GetComponentInChildren<HitDetector>();
        }

        /// <summary>
        /// Performs the next step in Nakula's 4-hit Khadga combo (14 damage per hit).
        /// </summary>
        public void ExecuteComboHit()
        {
            if (isDashing)
            {
                return;
            }

            if (Time.time - lastSwingTime > 1.1f)
            {
                comboStep = 0;
            }

            comboStep = (comboStep % 4) + 1;
            lastSwingTime = Time.time;

            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
            }

            activeAttackRoutine = StartCoroutine(QuickSlashRoutine(comboStep == 4));
        }

        /// <summary>
        /// Cancels any active combo swing immediately when the player dodges.
        /// </summary>
        public void CancelForDodge(bool wasPerfectDodge = false)
        {
            if (activeAttackRoutine != null)
            {
                StopCoroutine(activeAttackRoutine);
                activeAttackRoutine = null;
            }

            isAttacking = false;
            if (hitDetector != null)
            {
                hitDetector.EndSwing();
            }

            OnDodgeCancel?.Invoke();

            if (wasPerfectDodge)
            {
                StartCoroutine(PerfectDodgeWindowRoutine());
            }
        }

        /// <summary>
        /// Executes a counter-slash if the perfect-dodge window is active.
        /// </summary>
        public bool TryCounterSlash()
        {
            if (!counterWindowActive)
            {
                return false;
            }

            counterWindowActive = false;
            Vector3 center = transform.position + transform.forward * 1.4f + Vector3.up * 0.9f;
            if (hitDetector != null)
            {
                hitDetector.OverlapBurst(center, 1.8f, gameObject, counterSlashDamage, WeaponType.Sword, 6f, true);
            }
            else
            {
                HitDetector.StaticOverlapBurst(center, 1.8f, gameObject, counterSlashDamage, WeaponType.Sword, 6f, true);
            }
            OnCounterSlashTriggered?.Invoke();
            return true;
        }

        /// <summary>
        /// Triggers Horse Rush Dash forward, hitting each enemy along the path once for 35 damage (Special E).
        /// </summary>
        public void TriggerHorseRushDash()
        {
            if (isDashing || Time.time < nextDashTime)
            {
                return;
            }

            nextDashTime = Time.time + dashCooldown;
            StartCoroutine(HorseRushRoutine());
        }

        private IEnumerator QuickSlashRoutine(bool isRisingFinisher)
        {
            isAttacking = true;
            Vector3 center = transform.position + transform.forward * 1.2f + Vector3.up * 0.9f;
            if (hitDetector != null)
            {
                hitDetector.OverlapBurst(center, 1.35f, gameObject, comboDamage, WeaponType.Sword, isRisingFinisher ? 5f : 1.5f, isRisingFinisher);
            }
            else
            {
                HitDetector.StaticOverlapBurst(center, 1.35f, gameObject, comboDamage, WeaponType.Sword, isRisingFinisher ? 5f : 1.5f, isRisingFinisher);
            }

            yield return new WaitForSeconds(0.18f);
            isAttacking = false;
            activeAttackRoutine = null;
        }

        private IEnumerator HorseRushRoutine()
        {
            isDashing = true;
            var hitTargets = new HashSet<int>();
            float elapsed = 0f;
            float speed = dashDistance / Mathf.Max(0.05f, dashDuration);

            while (elapsed < dashDuration)
            {
                float step = speed * Time.deltaTime;
                transform.position += transform.forward * step;
                Collider[] cols = Physics.OverlapSphere(transform.position + Vector3.up, 1.2f);
                for (int i = 0; i < cols.Length; i++)
                {
                    if (cols[i].transform.IsChildOf(transform)) continue;
                    IDamageable target = cols[i].GetComponentInParent<IDamageable>();
                    if (target != null && hitTargets.Add(cols[i].transform.root.GetInstanceID()))
                    {
                        target.TakeDamage(new DamageInfo
                        {
                            amount = dashDamage,
                            weaponType = WeaponType.Sword,
                            source = gameObject,
                            knockback = transform.forward * 5f,
                            hitPoint = cols[i].ClosestPoint(transform.position),
                            isHeavy = true
                        });
                    }
                }

                elapsed += Time.deltaTime;
                yield return null;
            }

            isDashing = false;
        }

        private IEnumerator PerfectDodgeWindowRoutine()
        {
            counterWindowActive = true;
            Time.timeScale = 0.4f;
            yield return new WaitForSecondsRealtime(counterSlowMoDuration);
            if (GameManager.Instance == null || !GameManager.Instance.IsPaused)
            {
                Time.timeScale = 1f;
            }

            yield return new WaitForSeconds(0.6f);
            counterWindowActive = false;
        }
    }
}
