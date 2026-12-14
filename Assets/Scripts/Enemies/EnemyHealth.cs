using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Enemies
{
    /// <summary>
    /// Enemy health component implementing IDamageable, awarding Dharma on defeat, and notifying stagger/death events.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 80;
        [SerializeField] private float dharmaRewardOnDefeat = 5f;
        [SerializeField] private bool hasShield = false;
        [SerializeField] private Renderer bodyRenderer;

        private int currentHealth;
        private bool shieldBroken;
        private Renderer[] bodyRenderers;
        private MaterialPropertyBlock propBlock;
        private float flashTimer;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDead => currentHealth <= 0;

        public event Action<int, int> OnHealthChanged;
        public event Action<DamageInfo> OnStaggered;
        public event Action<EnemyHealth> OnDefeated;

        private void Awake()
        {
            currentHealth = maxHealth;
            bodyRenderers = bodyRenderer != null ? new[] { bodyRenderer } : GetComponentsInChildren<Renderer>(true);
            propBlock = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f)
                {
                    SetFlash(false);
                }
            }
        }

        private void SetFlash(bool active)
        {
            if (bodyRenderers == null || propBlock == null) return;
            for (int i = 0; i < bodyRenderers.Length; i++)
            {
                if (bodyRenderers[i] == null) continue;
                bodyRenderers[i].GetPropertyBlock(propBlock);
                propBlock.SetColor("_EmissionColor", active ? new Color(0.9f, 0.35f, 0.15f) : Color.black);
                bodyRenderers[i].SetPropertyBlock(propBlock);
            }
        }

        /// <summary>
        /// Applies damage, handles shield reduction/break, triggers stagger, and awards Dharma on defeat.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (IsDead)
            {
                return;
            }

            if (hasShield && !shieldBroken)
            {
                if (info.breaksShield || info.isHeavy)
                {
                    shieldBroken = true;
                }
                else
                {
                    info.amount = Mathf.RoundToInt(info.amount * 0.4f);
                }
            }

            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, info.amount));
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            SetFlash(true);
            flashTimer = 0.12f;
            if (info.knockback.sqrMagnitude > 0.01f && currentHealth > 0)
            {
                Vector3 kb = info.knockback;
                kb.y = 0f;
                transform.position += kb.normalized * Mathf.Min(0.45f, kb.magnitude * 0.06f);
            }

            if (info.isHeavy || info.breaksShield)
            {
                OnStaggered?.Invoke(info);
            }

            if (currentHealth == 0)
            {
                if (DharmaManager.Instance != null && dharmaRewardOnDefeat > 0f)
                {
                    DharmaManager.Instance.Change(dharmaRewardOnDefeat);
                }

                OnDefeated?.Invoke(this);
                Destroy(gameObject, 0.15f);
            }
        }
    }
}
