using System;
using Kurukshetra.Combat;
using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Day 10 Bhishma boss fight: Iccha Mrityu prevents defeat until Shikhandi is protected for the final volley.
    /// </summary>
    public class BhishmaBoss : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHealth = 600;
        [SerializeField] private float protectShikhandiSeconds = 20f;
        [SerializeField] private Transform shikhandiTransform;
        [SerializeField] private float guardRadius = 6f;
        [SerializeField] private Text statusText;
        [SerializeField] private GameObject bedOfArrowsProp;

        private int currentHealth;
        private float protectionTimer;
        private bool finalVolleyUnlocked;
        private bool defeated;
        private Transform playerTransform;

        public bool IsFinalVolleyUnlocked => finalVolleyUnlocked;
        public event Action OnFinalVolleyUnlocked;
        public event Action OnBhishmaFallen;

        private void Awake()
        {
            currentHealth = maxHealth;
            if (bedOfArrowsProp != null) bedOfArrowsProp.SetActive(false);
        }

        private void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null) playerTransform = p.transform;
        }

        private void Update()
        {
            if (defeated || finalVolleyUnlocked || shikhandiTransform == null || playerTransform == null)
            {
                return;
            }

            if (Vector3.Distance(playerTransform.position, shikhandiTransform.position) <= guardRadius)
            {
                protectionTimer += Time.deltaTime;
                if (statusText != null)
                {
                    statusText.text = $"Protect Shikhandi: {protectionTimer:F0} / {protectShikhandiSeconds:F0}s";
                }

                if (protectionTimer >= protectShikhandiSeconds)
                {
                    finalVolleyUnlocked = true;
                    OnFinalVolleyUnlocked?.Invoke();
                    if (statusText != null) statusText.text = "Shikhandi stands firm — deliver the final volley!";
                }
            }
        }

        /// <summary>
        /// Iccha Mrityu clamps HP at 1 until Shikhandi's protection condition is met.
        /// </summary>
        public void TakeDamage(DamageInfo info)
        {
            if (defeated) return;

            int minFloor = finalVolleyUnlocked ? 0 : 1;
            currentHealth = Mathf.Max(minFloor, currentHealth - Mathf.Max(1, info.amount));
            if (currentHealth == 0 && finalVolleyUnlocked)
            {
                defeated = true;
                if (bedOfArrowsProp != null) bedOfArrowsProp.SetActive(true);
                if (SaveSystem.Instance != null)
                {
                    SaveSystem.Instance.UnlockHero("Karna");
                    SaveSystem.Instance.SetFurthestWarDay(11);
                }

                OnBhishmaFallen?.Invoke();
                if (statusText != null) statusText.text = "Grandsire Bhishma rests upon the bed of arrows and counsels Yudhishthira.";
            }
        }
    }
}
