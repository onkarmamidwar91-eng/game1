using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Day 17 Karna vs Arjuna duel controller: 3 phases, Kavach-Kundal break, and sunken chariot wheel Dharma choice.
    /// </summary>
    public class KarnaDuelBoss : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 600;
        [SerializeField] private Slider bossHealthBar;
        [SerializeField] private GameObject wheelChoicePanel;
        [SerializeField] private Text outcomeText;
        [SerializeField] private ProjectileBase sunArrowPrefab;
        [SerializeField] private GameObject continueButtonObj;

        private int currentHealth;
        private int currentPhase = 1;
        private KavachKundalPassive kavachPassive;
        private bool wheelChoiceShown;
        private bool defeated;
        private Transform playerTarget;
        private float nextFireTime;
        private int strafeSign = 1;

        public int CurrentPhase => currentPhase;
        public event Action<int> OnPhaseChanged;

        private void Awake()
        {
            currentHealth = maxHealth;
            kavachPassive = GetComponent<KavachKundalPassive>();
            if (kavachPassive == null) kavachPassive = gameObject.AddComponent<KavachKundalPassive>();
        }

        private void Start()
        {
            UpdateHealthUI();
            if (wheelChoicePanel != null) wheelChoicePanel.SetActive(false);
            if (continueButtonObj != null) continueButtonObj.SetActive(false);
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) playerTarget = playerObj.transform;
            nextFireTime = Time.time + 1.5f;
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
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), 7f * Time.deltaTime);
            }

            float moveSpeed = currentPhase == 1 ? 3.2f : (currentPhase == 2 ? 4.2f : 4.8f);
            Vector3 desiredMove = Vector3.Cross(Vector3.up, toPlayer.normalized) * (strafeSign * moveSpeed);
            if (dist > 16f) desiredMove += toPlayer.normalized * moveSpeed;
            else if (dist < 8f) desiredMove -= toPlayer.normalized * (moveSpeed * 0.7f);
            Vector3 nextPos = transform.position + desiredMove * Time.deltaTime;
            nextPos.x = Mathf.Clamp(nextPos.x, -17f, 17f);
            nextPos.z = Mathf.Clamp(nextPos.z, -17f, 17f);
            transform.position = nextPos;

            if (Time.time >= nextFireTime)
            {
                strafeSign = -strafeSign;
                float cd = currentPhase == 1 ? 2.2f : (currentPhase == 2 ? 1.7f : 1.35f);
                nextFireTime = Time.time + cd;
                FireVolley();
            }
        }

        private void FireVolley()
        {
            if (sunArrowPrefab == null || playerTarget == null) return;
            Vector3 origin = transform.position + Vector3.up * 1.35f + transform.forward * 0.7f;
            Vector3 dir = (playerTarget.position + Vector3.up * 1.0f - origin).normalized;
            int shots = currentPhase == 2 ? 3 : (currentPhase == 3 ? 2 : 1);
            int dmg = currentPhase == 1 ? 14 : (currentPhase == 2 ? 16 : 18);

            for (int i = 0; i < shots; i++)
            {
                float spread = shots == 1 ? 0f : (i - (shots - 1) * 0.5f) * 10f;
                Vector3 shotDir = Quaternion.Euler(0f, spread, 0f) * dir;
                ProjectileBase arrow = Instantiate(sunArrowPrefab, origin, Quaternion.LookRotation(shotDir));
                arrow.Launch(shotDir, gameObject, dmg, 26f, 1, currentPhase >= 2);
            }
        }

        /// <summary>
        /// Applies damage through Kavach-Kundal and advances through all 3 duel phases.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (defeated) return;

            int finalDamage = kavachPassive != null ? kavachPassive.FilterDamage(info) : info.amount;
            currentHealth = Mathf.Max(0, currentHealth - Mathf.Max(1, finalDamage));
            UpdateHealthUI();

            float hpNorm = (float)currentHealth / maxHealth;
            if (currentPhase == 1 && hpNorm <= 0.66f)
            {
                currentPhase = 2;
                OnPhaseChanged?.Invoke(currentPhase);
            }
            else if (currentPhase == 2 && hpNorm <= 0.33f)
            {
                currentPhase = 3;
                OnPhaseChanged?.Invoke(currentPhase);
                if (!wheelChoiceShown && wheelChoicePanel != null)
                {
                    wheelChoiceShown = true;
                    wheelChoicePanel.SetActive(true);
                    if (GameManager.Instance != null) GameManager.Instance.SetPaused(true);
                }
            }

            if (currentHealth == 0)
            {
                CompleteDuel();
            }
        }

        /// <summary>
        /// Resolves the Phase 3 wheel choice: waiting gains Dharma; striking immediately is faster but costs Dharma.
        /// </summary>
        public void ResolveWheelChoice(bool attackImmediately)
        {
            if (wheelChoicePanel != null) wheelChoicePanel.SetActive(false);
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);

            if (StoryManager.Instance != null) StoryManager.Instance.SetFlag(StoryFlagIds.WheelChoice, attackImmediately);
            if (DharmaManager.Instance != null) DharmaManager.Instance.Change(attackImmediately ? -15f : 15f);

            if (attackImmediately)
            {
                currentHealth = 0;
                UpdateHealthUI();
                CompleteDuel();
            }
        }

        private void UpdateHealthUI()
        {
            if (bossHealthBar != null) bossHealthBar.value = (float)currentHealth / maxHealth;
        }

        private void CompleteDuel()
        {
            defeated = true;
            bool struckEarly = StoryManager.Instance != null && StoryManager.Instance.GetFlag(StoryFlagIds.WheelChoice);
            if (outcomeText != null)
            {
                outcomeText.text = struckEarly
                    ? "Karna falls beside his sunken wheel — swift victory, heavy on the soul."
                    : "You waited in honor before the final exchange. Karna is remembered for his loyalty and generosity.";
            }

            if (SaveSystem.Instance != null) SaveSystem.Instance.SetFurthestWarDay(17);
            if (continueButtonObj != null) continueButtonObj.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ContinueToNext()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("LakeShoreArena");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("LakeShoreArena");
        }
    }
}
