using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Day 18 Bhima vs Duryodhana mace duel: 3 health-driven phases (60% / 25%) and the low-strike moral rule choice.
    /// </summary>
    public class DuryodhanaDuelBoss : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 550;
        [SerializeField] private Slider bossHealthBar;
        [SerializeField] private GameObject lowStrikeChoicePanel;
        [SerializeField] private Text endingText;
        [SerializeField] private GameObject continueButtonObj;

        private int currentHealth;
        private int currentPhase = 1;
        private bool choiceOffered;
        private bool defeated;
        private Transform playerTarget;
        private float nextStrikeTime;

        public int CurrentPhase => currentPhase;
        public event Action<int> OnPhaseChanged;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        private void Start()
        {
            UpdateHealthUI();
            if (lowStrikeChoicePanel != null) lowStrikeChoicePanel.SetActive(false);
            if (continueButtonObj != null) continueButtonObj.SetActive(false);
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTarget = playerObj.transform;
            nextStrikeTime = Time.time + 1.4f;
        }

        private void Update()
        {
            if (defeated || (GameManager.Instance != null && GameManager.Instance.IsPaused))
            {
                return;
            }

            if (playerTarget == null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) playerTarget = playerObj.transform;
                else return;
            }

            Vector3 toPlayer = playerTarget.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 8f * Time.deltaTime);
            }

            float chaseSpeed = currentPhase == 1 ? 3.8f : (currentPhase == 2 ? 4.6f : 5.4f);
            if (dist > 2.6f)
            {
                Vector3 nextPos = transform.position + toPlayer.normalized * (chaseSpeed * Time.deltaTime);
                nextPos.x = Mathf.Clamp(nextPos.x, -16f, 16f);
                nextPos.z = Mathf.Clamp(nextPos.z, -16f, 16f);
                transform.position = nextPos;
            }
            else if (Time.time >= nextStrikeTime)
            {
                float cd = currentPhase == 1 ? 1.8f : (currentPhase == 2 ? 1.4f : 1.1f);
                nextStrikeTime = Time.time + cd;
                PerformMaceStrike();
            }
        }

        private void PerformMaceStrike()
        {
            if (playerTarget == null) return;
            float hitRadius = currentPhase >= 2 ? 3.4f : 2.8f;
            if (Vector3.Distance(transform.position, playerTarget.position) <= hitRadius)
            {
                IDamageable target = playerTarget.GetComponent<IDamageable>();
                if (target != null)
                {
                    int dmg = currentPhase == 1 ? 20 : (currentPhase == 2 ? 26 : 32);
                    target.TakeDamage(new DamageInfo
                    {
                        amount = dmg,
                        weaponType = WeaponType.Mace,
                        source = gameObject,
                        knockback = transform.forward * 6f,
                        hitPoint = playerTarget.position + Vector3.up,
                        isHeavy = currentPhase >= 2,
                        breaksShield = currentPhase >= 2
                    });
                }
            }
        }

        /// <summary>
        /// Applies melee mace damage, updates phase transitions (60% and 25%), and triggers the low-strike rule prompt.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (defeated) return;
            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, info.amount));
            UpdateHealthUI();

            float hpNorm = (float)currentHealth / maxHealth;
            if (currentPhase == 1 && hpNorm <= 0.60f)
            {
                currentPhase = 2; // Aggressive
                OnPhaseChanged?.Invoke(currentPhase);
            }
            else if (currentPhase == 2 && hpNorm <= 0.25f)
            {
                currentPhase = 3; // Desperate
                OnPhaseChanged?.Invoke(currentPhase);
                if (!choiceOffered && lowStrikeChoicePanel != null)
                {
                    choiceOffered = true;
                    lowStrikeChoicePanel.SetActive(true);
                    if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
                }
            }

            if (currentHealth == 0)
            {
                FinishDuel(false);
            }
        }

        /// <summary>
        /// Resolves the Day 18 rule choice: fair strike vs low strike (large Dharma loss, instant finish).
        /// </summary>
        public void ChooseLowStrike(bool takeLowStrike)
        {
            if (lowStrikeChoicePanel != null) lowStrikeChoicePanel.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);

            if (StoryManager.Instance != null) StoryManager.Instance.SetFlag(StoryFlagIds.LowStrike, takeLowStrike);
            if (DharmaManager.Instance != null && takeLowStrike)
            {
                DharmaManager.Instance.Change(-25f);
            }

            if (takeLowStrike)
            {
                currentHealth = 0;
                UpdateHealthUI();
                FinishDuel(true);
            }
        }

        private void UpdateHealthUI()
        {
            if (bossHealthBar != null) bossHealthBar.value = (float)currentHealth / maxHealth;
        }

        private void FinishDuel(bool lowStrikeUsed)
        {
            defeated = true;
            if (endingText != null)
            {
                endingText.text = lowStrikeUsed
                    ? "The low strike ends the eighteen-day war, leaving a shadow over the victory."
                    : "A fair clash of maces closes the final day by the lake shore.";
            }

            if (SaveSystem.Instance != null) SaveSystem.Instance.SetFurthestWarDay(18);
            if (continueButtonObj != null) continueButtonObj.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ContinueToAftermath()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("AftermathEndings");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("AftermathEndings");
        }
    }
}
