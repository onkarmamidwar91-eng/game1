using System;
using System.Collections.Generic;
using Kurukshetra.Core;
using Kurukshetra.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.Scenes
{
    /// <summary>
    /// Controls the 7-ring Chakravyuha formation: activates one ring at a time, opens gates on clear, and saves best ring.
    /// </summary>
    public class ChakravyuhaManager : MonoBehaviour
    {
        [SerializeField] private Transform[] ringGates = new Transform[7];
        [SerializeField] private Transform[] ringSpawnCenters = new Transform[7];
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private Text ringStatusText;
        [SerializeField] private bool enableClosingWallsFromRing4 = true;
        [SerializeField] private GameObject victoryButtonObj;

        private readonly List<EnemyHealth> currentRingEnemies = new List<EnemyHealth>();
        private int activeRing = 1;
        private bool challengeEnded;

        public int ActiveRing => activeRing;

        public event Action<int> OnRingStarted;
        public event Action<int> OnRingCleared;

        private void Start()
        {
            if (victoryButtonObj != null) victoryButtonObj.SetActive(false);
            StartRing(1);
        }

        private void Update()
        {
            if (challengeEnded || !enableClosingWallsFromRing4 || activeRing < 4)
            {
                return;
            }

            // Optional twist: subtle inward pressure on later rings
            int gateIdx = activeRing - 1;
            if (gateIdx >= 0 && gateIdx < ringGates.Length && ringGates[gateIdx] != null)
            {
                ringGates[gateIdx].localScale = Vector3.MoveTowards(ringGates[gateIdx].localScale, Vector3.one * 0.85f, 0.01f * Time.deltaTime);
            }
        }

        /// <summary>
        /// Spawns the enemy composition for ringIndex (1 to 7) and updates UI and SaveSystem best ring.
        /// </summary>
        public void StartRing(int ringIndex)
        {
            activeRing = Mathf.Clamp(ringIndex, 1, 7);
            currentRingEnemies.Clear();

            if (SaveSystem.Instance != null)
            {
                SaveSystem.Instance.SetBestChakravyuhaRing(activeRing);
            }

            if (ringStatusText != null)
            {
                int best = SaveSystem.Instance != null ? SaveSystem.Instance.CurrentData.bestChakravyuhaRing : activeRing;
                ringStatusText.text = $"Ring {activeRing} / 7   (Best: {best})";
            }

            SpawnRingComposition(activeRing);
            OnRingStarted?.Invoke(activeRing);
        }

        private void SpawnRingComposition(int ring)
        {
            Vector3 center = (ring - 1 < ringSpawnCenters.Length && ringSpawnCenters[ring - 1] != null)
                ? ringSpawnCenters[ring - 1].position
                : new Vector3(0f, ring * 0.3f, 26f - (ring - 1) * 3.8f);

            int count = ring switch
            {
                1 => 3,
                2 => 4,
                3 => 4, // Archers
                4 => 5,
                5 => 5, // Elite guards
                6 => 2, // Boss duo (Kritavarma & Kripacharya stand-ins)
                _ => 1  // Ring 7 final boss
            };

            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3((i - count * 0.5f) * 2.2f, 0.5f, 0f);
                GameObject go = enemyPrefab != null
                    ? Instantiate(enemyPrefab, center + offset, Quaternion.identity)
                    : CreateRingEnemy(center + offset, ring, i);

                EnemyHealth eh = go.GetComponent<EnemyHealth>();
                if (eh == null) eh = go.AddComponent<EnemyHealth>();
                eh.OnDefeated += HandleRingEnemyDefeated;
                currentRingEnemies.Add(eh);
            }
        }

        private void HandleRingEnemyDefeated(EnemyHealth enemy)
        {
            currentRingEnemies.Remove(enemy);
            currentRingEnemies.RemoveAll(e => e == null || e.IsDead);

            if (currentRingEnemies.Count == 0 && !challengeEnded)
            {
                OpenGate(activeRing - 1);
                OnRingCleared?.Invoke(activeRing);

                if (activeRing < 7)
                {
                    StartRing(activeRing + 1);
                }
                else
                {
                    challengeEnded = true;
                    if (ringStatusText != null)
                    {
                        ringStatusText.text = "Chakravyuha Cleared! Ring 7 Complete";
                    }
                    if (victoryButtonObj != null) victoryButtonObj.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        private void OpenGate(int gateIdx)
        {
            if (gateIdx >= 0 && gateIdx < ringGates.Length && ringGates[gateIdx] != null)
            {
                ringGates[gateIdx].position += Vector3.up * 3.5f;
            }
        }

        private GameObject CreateRingEnemy(Vector3 pos, int ring, int idx)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.tag = ring >= 6 ? "Boss" : "Enemy";
            go.name = ring == 6
                ? (idx == 0 ? "Kritavarma_StandIn" : "Kripacharya_StandIn")
                : (ring == 7 ? "Chakravyuha_Commander" : $"Ring{ring}_Defender_{idx + 1}");
            go.transform.position = pos;
            if (ring >= 6) go.transform.localScale = Vector3.one * 1.35f;

            var rend = go.GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = ring == 3 ? new Color(0.85f, 0.55f, 0.15f)
                    : (ring >= 6 ? new Color(0.55f, 0.12f, 0.55f) : new Color(0.75f, 0.18f, 0.14f));
            }

            go.AddComponent<EnemyHealth>();
            go.AddComponent<EnemyAI>();
            return go;
        }

        public void ReturnToCampaignMap()
        {
            if (GameManager.Instance != null) GameManager.Instance.SetPaused(false);
            if (SceneLoader.Instance != null) SceneLoader.Instance.LoadScene("CampaignMap");
            else UnityEngine.SceneManagement.SceneManager.LoadScene("CampaignMap");
        }
    }
}
