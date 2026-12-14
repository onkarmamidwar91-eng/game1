using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Abhimanyu's Chariot Wheel: spinning slash, returning throw (50 out / 30 back), frontal block + 0.2s parry stun, and Last Stand.
    /// </summary>
    public class ChariotWheelBehavior : MonoBehaviour
    {
        [SerializeField] private HitDetector hitDetector;
        [SerializeField] private int slashDamage = 22;
        [SerializeField] private int throwOutDamage = 50;
        [SerializeField] private int throwReturnDamage = 30;
        [SerializeField] private float throwRange = 12f;
        [SerializeField] private float throwSpeed = 20f;
        [SerializeField] private float throwCooldown = 6f;
        [SerializeField] private float perfectBlockWindow = 0.2f;
        [SerializeField] private float blockDamageReduction = 0.7f;

        private bool isBlocking;
        private float blockStartTime;
        private float nextThrowTime;
        private bool isThrowing;
        private bool lastStandActivated;
        private bool lastStandActive;

        public bool IsBlocking => isBlocking;
        public bool IsLastStandActive => lastStandActive;
        public float AttackSpeedMultiplier => lastStandActive ? 1.35f : 1f;
        public float IncomingDamageMultiplier => lastStandActive ? 1.20f : 1f;

        public event Action OnPerfectBlock;
        public event Action<bool> OnLastStandChanged;

        private void Awake()
        {
            if (hitDetector == null) hitDetector = GetComponentInChildren<HitDetector>();
        }

        /// <summary>
        /// Performs a close-quarters spinning wheel slash for 22 damage.
        /// </summary>
        public void SpinningSlash()
        {
            if (isThrowing)
            {
                return;
            }

            Vector3 center = transform.position + transform.forward * 1.1f + Vector3.up * 0.9f;
            if (hitDetector != null)
            {
                hitDetector.OverlapBurst(center, 1.45f, gameObject, slashDamage, WeaponType.Wheel, 4f, false);
            }
            else
            {
                HitDetector.StaticOverlapBurst(center, 1.45f, gameObject, slashDamage, WeaponType.Wheel, 4f, false);
            }
        }

        /// <summary>
        /// Throws the wheel forward and guarantees return to hand even if targets die.
        /// </summary>
        public void ThrowWheel()
        {
            if (isThrowing || Time.time < nextThrowTime)
            {
                return;
            }

            nextThrowTime = Time.time + throwCooldown;
            StartCoroutine(ThrowAndReturnRoutine());
        }

        /// <summary>
        /// Starts or stops holding the wheel as a frontal shield.
        /// </summary>
        public void SetBlocking(bool blocking)
        {
            if (blocking && !isBlocking)
            {
                blockStartTime = Time.time;
            }

            isBlocking = blocking;
        }

        /// <summary>
        /// Filters incoming frontal damage during Block, triggering a stun event on a 0.2s perfect block.
        /// </summary>
        public int FilterIncomingDamage(int rawDamage, Vector3 attackerPosition, out bool attackerStunned)
        {
            attackerStunned = false;
            float scaled = rawDamage * IncomingDamageMultiplier;

            if (!isBlocking)
            {
                return Mathf.RoundToInt(scaled);
            }

            Vector3 toAttacker = (attackerPosition - transform.position).normalized;
            bool isFrontal = Vector3.Dot(transform.forward, toAttacker) > 0.2f;
            if (!isFrontal)
            {
                return Mathf.RoundToInt(scaled);
            }

            if (Time.time - blockStartTime <= perfectBlockWindow)
            {
                attackerStunned = true;
                OnPerfectBlock?.Invoke();
                return 0;
            }

            return Mathf.RoundToInt(scaled * (1f - blockDamageReduction));
        }

        /// <summary>
        /// Updates Last Stand hysteresis: activates once below 25% HP and ends if healed above 40% HP.
        /// </summary>
        public void EvaluateLastStand(float healthNormalized)
        {
            if (!lastStandActivated && healthNormalized < 0.25f)
            {
                lastStandActivated = true;
                lastStandActive = true;
                OnLastStandChanged?.Invoke(true);
            }
            else if (lastStandActive && healthNormalized > 0.40f)
            {
                lastStandActive = false;
                OnLastStandChanged?.Invoke(false);
            }
        }

        private IEnumerator ThrowAndReturnRoutine()
        {
            isThrowing = true;
            Vector3 startPos = transform.position + Vector3.up * 1.1f;
            Vector3 dir = transform.forward;
            Vector3 wheelPos = startPos;
            float traveled = 0f;

            var hitOut = new HashSet<int>();
            while (traveled < throwRange)
            {
                float step = throwSpeed * Time.deltaTime;
                wheelPos += dir * step;
                traveled += step;
                SweepWheelHits(wheelPos, throwOutDamage, hitOut);
                yield return null;
            }

            var hitBack = new HashSet<int>();
            while (Vector3.Distance(wheelPos, transform.position + Vector3.up * 1.1f) > 0.8f)
            {
                Vector3 handPos = transform.position + Vector3.up * 1.1f;
                Vector3 backDir = (handPos - wheelPos).normalized;
                wheelPos += backDir * (throwSpeed * Time.deltaTime);
                SweepWheelHits(wheelPos, throwReturnDamage, hitBack);
                yield return null;
            }

            isThrowing = false;
        }

        private void SweepWheelHits(Vector3 pos, int dmg, HashSet<int> tracker)
        {
            Collider[] cols = Physics.OverlapSphere(pos, 0.75f);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i].transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = cols[i].GetComponentInParent<IDamageable>();
                if (target != null && tracker.Add(cols[i].transform.root.GetInstanceID()))
                {
                    target.TakeDamage(new DamageInfo
                    {
                        amount = dmg,
                        weaponType = WeaponType.Wheel,
                        source = gameObject,
                        knockback = transform.forward * 4f,
                        hitPoint = pos,
                        isHeavy = true
                    });
                }
            }
        }
    }
}
