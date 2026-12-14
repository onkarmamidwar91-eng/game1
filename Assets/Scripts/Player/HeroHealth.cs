using System;
using Kurukshetra.Combat;
using UnityEngine;

namespace Kurukshetra.Player
{
    /// <summary>
    /// Tracks a playable hero's health, integrates defensive passives (Kavach-Kundal, Wheel Block, Dharma Ward), and broadcasts death.
    /// </summary>
    public class HeroHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 100;

        private int currentHealth;
        private KavachKundalPassive kavachPassive;
        private ChariotWheelBehavior wheelBehavior;
        private BhalaWeaponBehavior bhalaBehavior;
        private GadaWeaponBehavior gadaBehavior;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public float Normalized => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

        public event Action<int, int> OnHealthChanged;
        public event Action OnDeath;

        private void Awake()
        {
            currentHealth = maxHealth;
            kavachPassive = GetComponent<KavachKundalPassive>();
            wheelBehavior = GetComponent<ChariotWheelBehavior>();
            bhalaBehavior = GetComponent<BhalaWeaponBehavior>();
            gadaBehavior = GetComponent<GadaWeaponBehavior>();
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>
        /// Sets maximum health (e.g. from HeroData or Gita permanent buffs) and optionally refills HP.
        /// </summary>
        public void ConfigureMaxHealth(int newMaxHealth, bool refill = true)
        {
            maxHealth = Mathf.Max(1, newMaxHealth);
            if (refill)
            {
                currentHealth = maxHealth;
            }
            else
            {
                currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>
        /// Restores health up to maxHealth and updates Last Stand state if applicable.
        /// </summary>
        public void Heal(int amount)
        {
            if (amount <= 0 || currentHealth <= 0)
            {
                return;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            if (wheelBehavior != null)
            {
                wheelBehavior.EvaluateLastStand(Normalized);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>
        /// Applies damage after evaluating active weapon/hero defensive passives.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (currentHealth <= 0)
            {
                return;
            }

            int finalDamage = info.amount;
            if (bhalaBehavior != null && bhalaBehavior.IsShieldActive)
            {
                finalDamage = Mathf.RoundToInt(finalDamage * 0.4f);
            }

            if (kavachPassive != null)
            {
                DamageInfo filteredInfo = info;
                filteredInfo.amount = finalDamage;
                finalDamage = kavachPassive.FilterDamage(filteredInfo);
            }

            if (wheelBehavior != null)
            {
                Vector3 attackerPos = info.source != null ? info.source.transform.position : info.hitPoint;
                finalDamage = wheelBehavior.FilterIncomingDamage(finalDamage, attackerPos, out _);
            }

            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(0, finalDamage));
            if (gadaBehavior != null && finalDamage > 0)
            {
                gadaBehavior.AddRage(15f);
            }

            if (wheelBehavior != null)
            {
                wheelBehavior.EvaluateLastStand(Normalized);
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            if (currentHealth == 0)
            {
                OnDeath?.Invoke();
            }
        }
    }
}
