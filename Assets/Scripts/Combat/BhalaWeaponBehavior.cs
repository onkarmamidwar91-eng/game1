using System;
using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Yudhishthira's Bhala spear: 2.5m thrust combo, piercing charged lunge (up to 3 enemies, 55 dmg), Dharma Ward, and Dharmaraja passive.
    /// </summary>
    public class BhalaWeaponBehavior : MonoBehaviour
    {
        [SerializeField] private int thrustDamage = 20;
        [SerializeField] private int lungeDamage = 55;
        [SerializeField] private float reach = 2.5f;
        [SerializeField] private int lungeMaxPierce = 3;
        [SerializeField] private float wardDharmaCost = 20f;
        [SerializeField] private float wardMinDharma = 30f;
        [SerializeField] private float wardCooldown = 15f;
        [SerializeField] private int wardHealAmount = 30;
        [SerializeField] private float wardShieldDuration = 6f;

        private float nextWardTime;
        private bool shieldActive;

        public bool IsShieldActive => shieldActive;

        public event Action<int, float> OnDharmaWardCast;

        private void OnEnable()
        {
            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.GainMultiplier = 1.25f;
                DharmaManager.Instance.LossMultiplier = 0.75f;
            }
        }

        private void OnDisable()
        {
            if (DharmaManager.Instance != null)
            {
                DharmaManager.Instance.GainMultiplier = 1f;
                DharmaManager.Instance.LossMultiplier = 1f;
            }
        }

        /// <summary>
        /// Performs a long-reach spear thrust dealing 20 damage.
        /// </summary>
        public void ExecuteThrust()
        {
            PerformLinePierce(thrustDamage, 1, false);
        }

        /// <summary>
        /// Performs a charged spear lunge piercing up to 3 enemies for 55 damage.
        /// </summary>
        public void ExecuteChargedLunge()
        {
            PerformLinePierce(lungeDamage, lungeMaxPierce, true);
        }

        /// <summary>
        /// Activates Dharma Ward if Dharma is above 30, spending 20 Dharma to heal and grant a brief damage shield.
        /// </summary>
        public bool TryCastDharmaWard()
        {
            if (Time.time < nextWardTime || DharmaManager.Instance == null)
            {
                return false;
            }

            if (DharmaManager.Instance.Value <= wardMinDharma)
            {
                return false;
            }

            if (!DharmaManager.Instance.TrySpend(wardDharmaCost))
            {
                return false;
            }

            nextWardTime = Time.time + wardCooldown;
            shieldActive = true;
            Kurukshetra.Player.HeroHealth heroHealth = GetComponent<Kurukshetra.Player.HeroHealth>();
            if (heroHealth != null)
            {
                heroHealth.Heal(wardHealAmount);
            }
            Invoke(nameof(ExpireShield), wardShieldDuration);
            OnDharmaWardCast?.Invoke(wardHealAmount, wardShieldDuration);
            return true;
        }

        private void ExpireShield()
        {
            shieldActive = false;
        }

        private void PerformLinePierce(int damage, int maxTargets, bool heavy)
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f;
            RaycastHit[] hits = Physics.SphereCastAll(origin, 0.45f, transform.forward, reach);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            var tracker = new HashSet<int>();
            int count = 0;

            for (int i = 0; i < hits.Length && count < maxTargets; i++)
            {
                Collider col = hits[i].collider;
                if (col.transform.IsChildOf(transform)) continue;

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target != null && tracker.Add(col.transform.root.GetInstanceID()))
                {
                    target.TakeDamage(new DamageInfo
                    {
                        amount = damage,
                        weaponType = WeaponType.Spear,
                        source = gameObject,
                        knockback = transform.forward * (heavy ? 7f : 3f),
                        hitPoint = hits[i].point,
                        isHeavy = heavy
                    });
                    count++;
                }
            }
        }
    }
}
