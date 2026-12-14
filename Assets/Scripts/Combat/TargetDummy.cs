using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Simple damageable training dummy for Weapon and Astra test scenes.
    /// </summary>
    public class TargetDummy : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 500;
        [SerializeField] private bool resetOnZero = true;
        [SerializeField] private Renderer visualRenderer;

        private int currentHealth;
        private Color baseColor = Color.white;
        private float flashTimer;

        public int LastDamageTaken { get; private set; }
        public int CurrentHealth => currentHealth;

        private void Awake()
        {
            currentHealth = maxHealth;
            if (visualRenderer == null)
            {
                visualRenderer = GetComponentInChildren<Renderer>();
            }

            if (visualRenderer != null && visualRenderer.material != null)
            {
                baseColor = visualRenderer.material.color;
            }
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && visualRenderer != null)
                {
                    visualRenderer.material.color = baseColor;
                }
            }
        }

        /// <summary>
        /// Records incoming damage, flashes red briefly, and resets health if configured.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            LastDamageTaken = info.amount;
            currentHealth = Mathf.Max(0, currentHealth - info.amount);
            Debug.Log($"[TargetDummy:{name}] Hit for {info.amount} ({info.weaponType}, heavy={info.isHeavy}). HP: {currentHealth}/{maxHealth}");

            if (visualRenderer != null)
            {
                visualRenderer.material.color = Color.red;
                flashTimer = 0.12f;
            }

            if (currentHealth == 0 && resetOnZero)
            {
                currentHealth = maxHealth;
            }
        }
    }
}
