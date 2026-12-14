using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Performs melee overlap checks along configured weapon hit points and prevents multi-hitting the same target in one swing.
    /// </summary>
    public class HitDetector : MonoBehaviour
    {
        [SerializeField] private Transform[] hitPoints;
        [SerializeField] private float hitRadius = 0.45f;
        [SerializeField] private LayerMask targetLayers = ~0;

        private readonly HashSet<int> hitTargetsThisSwing = new HashSet<int>();
        private bool isWindowActive;
        private int activeDamage;
        private WeaponType activeWeaponType;
        private GameObject ownerObject;
        private float activeKnockback;
        private bool activeIsHeavy;
        private bool activeBreaksShield;

        /// <summary>
        /// Raised whenever this detector lands a valid hit.
        /// </summary>
        public event Action<DamageInfo> OnHitLanded;

        /// <summary>
        /// Opens a melee hit window and clears the per-swing target set.
        /// </summary>
        public void BeginSwing(GameObject owner, int damage, WeaponType type, float knockback, bool isHeavy = false, bool breaksShield = false)
        {
            hitTargetsThisSwing.Clear();
            ownerObject = owner;
            activeDamage = damage;
            activeWeaponType = type;
            activeKnockback = knockback;
            activeIsHeavy = isHeavy;
            activeBreaksShield = breaksShield;
            isWindowActive = true;
        }

        /// <summary>
        /// Closes the current melee hit window.
        /// </summary>
        public void EndSwing()
        {
            isWindowActive = false;
            hitTargetsThisSwing.Clear();
        }

        /// <summary>
        /// Runs an immediate spherical area hit check once (used by slams or bursts).
        /// </summary>
        public int OverlapBurst(Vector3 center, float radius, GameObject owner, int damage, WeaponType type, float knockback, bool isHeavy = true, bool breaksShield = false)
        {
            return StaticOverlapBurst(center, radius, owner, damage, type, knockback, isHeavy, breaksShield, targetLayers, info => OnHitLanded?.Invoke(info));
        }

        /// <summary>
        /// Runs a spherical melee overlap hit check without requiring a scene HitDetector instance.
        /// </summary>
        public static int StaticOverlapBurst(
            Vector3 center,
            float radius,
            GameObject owner,
            int damage,
            WeaponType type,
            float knockback,
            bool isHeavy = true,
            bool breaksShield = false,
            int layerMask = ~0,
            Action<DamageInfo> onHit = null)
        {
            var burstHits = new HashSet<int>();
            Collider[] colliders = Physics.OverlapSphere(center, radius, layerMask, QueryTriggerInteraction.Collide);
            int count = 0;

            for (int i = 0; i < colliders.Length; i++)
            {
                if (TryApplyHitCore(colliders[i], center, owner, damage, type, knockback, isHeavy, breaksShield, burstHits, onHit))
                {
                    count++;
                }
            }

            return count;
        }

        private void FixedUpdate()
        {
            if (!isWindowActive || hitPoints == null || hitPoints.Length == 0)
            {
                return;
            }

            for (int i = 0; i < hitPoints.Length; i++)
            {
                Transform pt = hitPoints[i];
                if (pt == null)
                {
                    continue;
                }

                Collider[] colliders = Physics.OverlapSphere(pt.position, hitRadius, targetLayers, QueryTriggerInteraction.Collide);
                for (int c = 0; c < colliders.Length; c++)
                {
                    TryApplyHit(colliders[c], pt.position, ownerObject, activeDamage, activeWeaponType, activeKnockback, activeIsHeavy, activeBreaksShield, hitTargetsThisSwing);
                }
            }
        }

        private bool TryApplyHit(Collider col, Vector3 origin, GameObject owner, int damage, WeaponType type, float knockback, bool isHeavy, bool breaksShield, HashSet<int> tracker)
        {
            return TryApplyHitCore(col, origin, owner, damage, type, knockback, isHeavy, breaksShield, tracker, info => OnHitLanded?.Invoke(info));
        }

        private static bool TryApplyHitCore(Collider col, Vector3 origin, GameObject owner, int damage, WeaponType type, float knockback, bool isHeavy, bool breaksShield, HashSet<int> tracker, Action<DamageInfo> onHit)
        {
            if (col == null || (owner != null && col.transform.IsChildOf(owner.transform)))
            {
                return false;
            }

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null)
            {
                return false;
            }

            int rootId = col.transform.root.GetInstanceID();
            if (!tracker.Add(rootId))
            {
                return false;
            }

            Vector3 dir = col.transform.position - origin;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = owner != null ? owner.transform.forward : Vector3.forward;
            }

            var info = new DamageInfo
            {
                amount = damage,
                weaponType = type,
                source = owner,
                knockback = dir.normalized * knockback,
                hitPoint = col.ClosestPoint(origin),
                isHeavy = isHeavy,
                breaksShield = breaksShield
            };

            target.TakeDamage(info);
            onHit?.Invoke(info);
            return true;
        }
    }
}
