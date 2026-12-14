using System;
using System.Collections;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Bhima's Gada mechanics: 3-hit combo, 3m overhead slam, 360-degree Whirlwind spin, and Rage meter (+30% dmg for 10s).
    /// </summary>
    public class GadaWeaponBehavior : MonoBehaviour
    {
        [SerializeField] private HitDetector hitDetector;
        [SerializeField] private HitFeedback hitFeedback;
        [SerializeField] private int comboDamage = 25;
        [SerializeField] private int slamDamage = 80;
        [SerializeField] private float slamRadius = 3f;
        [SerializeField] private float slamStaminaCost = 30f;
        [SerializeField] private float slamHitStop = 0.08f;
        [SerializeField] private int whirlwindDamagePerHit = 15;
        [SerializeField] private float whirlwindDuration = 1.5f;
        [SerializeField] private float whirlwindTickInterval = 0.35f;
        [SerializeField] private float whirlwindRadius = 2.6f;
        [SerializeField] private float whirlwindCooldown = 12f;
        [SerializeField] private float rageDuration = 10f;

        private WeaponController weaponController;
        private int comboIndex;
        private float lastComboTime;
        private float rageValue;
        private bool rageActive;
        private float nextWhirlwindTime;
        private bool isSpinning;

        public float RageNormalized => Mathf.Clamp01(rageValue / 100f);
        public bool IsRageActive => rageActive;

        public event Action<float, bool> OnRageChanged;

        private void Awake()
        {
            weaponController = GetComponent<WeaponController>();
            if (hitDetector == null) hitDetector = GetComponentInChildren<HitDetector>();
            if (hitFeedback == null) hitFeedback = GetComponent<HitFeedback>();
        }

        /// <summary>
        /// Executes the 3-hit Gada combo where the third strike applies heavy knockback.
        /// </summary>
        public void ExecuteComboHit()
        {
            if (Time.time - lastComboTime > 1.4f)
            {
                comboIndex = 0;
            }

            comboIndex = (comboIndex % 3) + 1;
            lastComboTime = Time.time;

            float knockback = comboIndex == 3 ? 10f : 3f;
            int dmg = ApplyRageMultiplier(comboDamage);

            Vector3 swingCenter = transform.position + transform.forward * 1.3f + Vector3.up * 0.9f;
            if (hitDetector != null)
            {
                hitDetector.OverlapBurst(swingCenter, 1.55f, gameObject, dmg, WeaponType.Mace, knockback, comboIndex == 3);
            }
            else
            {
                HitDetector.StaticOverlapBurst(swingCenter, 1.55f, gameObject, dmg, WeaponType.Mace, knockback, comboIndex == 3);
            }

            AddRage(12f);
        }

        /// <summary>
        /// Executes the overhead ground slam dealing 80 damage in a 3m area with a 0.08s hit stop.
        /// </summary>
        public void ExecuteOverheadSlam()
        {
            if (weaponController != null && !weaponController.TryConsumeStamina(slamStaminaCost))
            {
                return;
            }

            int dmg = ApplyRageMultiplier(slamDamage);
            Vector3 slamCenter = transform.position + transform.forward * 1.5f + Vector3.up * 0.5f;
            int hits = hitDetector != null
                ? hitDetector.OverlapBurst(slamCenter, slamRadius, gameObject, dmg, WeaponType.Mace, 9f, true, true)
                : HitDetector.StaticOverlapBurst(slamCenter, slamRadius, gameObject, dmg, WeaponType.Mace, 9f, true, true);

            if (hits > 0 && hitFeedback != null)
            {
                hitFeedback.TriggerHitStop(slamHitStop);
                AddRage(20f);
            }
        }

        /// <summary>
        /// Triggers Whirlwind 360-degree spin for 1.5 seconds breaking enemy shields and armor.
        /// </summary>
        public void TriggerWhirlwind()
        {
            if (isSpinning || Time.time < nextWhirlwindTime)
            {
                return;
            }

            nextWhirlwindTime = Time.time + whirlwindCooldown;
            StartCoroutine(WhirlwindRoutine());
        }

        /// <summary>
        /// Builds rage when dealing or taking damage; activates +30% damage buff at 100.
        /// </summary>
        public void AddRage(float amount)
        {
            if (rageActive || amount <= 0f)
            {
                return;
            }

            rageValue = Mathf.Clamp(rageValue + amount, 0f, 100f);
            OnRageChanged?.Invoke(RageNormalized, rageActive);

            if (rageValue >= 100f)
            {
                StartCoroutine(RageBuffRoutine());
            }
        }

        private int ApplyRageMultiplier(int baseDamage)
        {
            return rageActive ? Mathf.RoundToInt(baseDamage * 1.3f) : baseDamage;
        }

        private IEnumerator WhirlwindRoutine()
        {
            isSpinning = true;
            float elapsed = 0f;
            while (elapsed < whirlwindDuration)
            {
                int dmg = ApplyRageMultiplier(whirlwindDamagePerHit);
                if (hitDetector != null)
                {
                    hitDetector.OverlapBurst(transform.position + Vector3.up * 0.8f, whirlwindRadius, gameObject, dmg, WeaponType.Mace, 5f, false, true);
                }
                else
                {
                    HitDetector.StaticOverlapBurst(transform.position + Vector3.up * 0.8f, whirlwindRadius, gameObject, dmg, WeaponType.Mace, 5f, false, true);
                }

                yield return new WaitForSeconds(whirlwindTickInterval);
                elapsed += whirlwindTickInterval;
            }

            isSpinning = false;
        }

        private IEnumerator RageBuffRoutine()
        {
            rageActive = true;
            OnRageChanged?.Invoke(1f, true);
            yield return new WaitForSeconds(rageDuration);
            rageActive = false;
            rageValue = 0f;
            OnRageChanged?.Invoke(0f, false);
        }
    }
}
