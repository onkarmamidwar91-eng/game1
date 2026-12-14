using System;
using System.Collections;
using System.Collections.Generic;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;

namespace Kurukshetra.Enemies
{
    /// <summary>
    /// Spawns ScriptableObject-driven or DayData-driven enemy waves at Kaurava edge spawn points and unlocks war-day rewards.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private WaveData waveData;
        [SerializeField] private List<DayData> warDays = new List<DayData>();
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private GameObject fallbackEnemyPrefab;
        [SerializeField] private int fallbackWaveCount = 3;
        [SerializeField] private int fallbackEnemiesPerWave = 4;

        private readonly List<EnemyHealth> aliveEnemies = new List<EnemyHealth>();
        private DayData activeDay;

        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; }

        public event Action<int, int> OnWaveStarted;
        public event Action OnAllWavesCleared;

        private IEnumerator Start()
        {
            activeDay = ResolveSelectedDay();
            if (activeDay != null)
            {
                fallbackWaveCount = activeDay.WaveCount;
                fallbackEnemiesPerWave = activeDay.EnemiesPerWave;
                if (activeDay.IsNightBattle)
                {
                    RenderSettings.fogColor = new Color(0.14f, 0.14f, 0.22f);
                    RenderSettings.fogDensity = 0.015f;
                }
            }

            TotalWaves = waveData != null && waveData.Waves.Count > 0 ? waveData.Waves.Count : fallbackWaveCount;
            yield return new WaitForSeconds(1f);

            for (int w = 0; w < TotalWaves; w++)
            {
                CurrentWave = w + 1;
                OnWaveStarted?.Invoke(CurrentWave, TotalWaves);

                WaveEntry entry = waveData != null && w < waveData.Waves.Count ? waveData.Waves[w] : null;
                int count = entry != null ? entry.count : fallbackEnemiesPerWave + w * 2;
                float interval = entry != null ? entry.spawnInterval : 0.6f;
                GameObject prefab = ResolveEnemyPrefab(entry, w);

                for (int i = 0; i < count; i++)
                {
                    SpawnOne(prefab);
                    yield return new WaitForSeconds(interval);
                }

                if (w == TotalWaves - 1 && activeDay != null && activeDay.BossPrefab != null)
                {
                    SpawnOne(activeDay.BossPrefab);
                }

                while (aliveEnemies.Count > 0)
                {
                    aliveEnemies.RemoveAll(e => e == null || e.IsDead);
                    yield return null;
                }

                if (w < TotalWaves - 1)
                {
                    float pause = waveData != null ? waveData.DelayBetweenWaves : 3.5f;
                    yield return new WaitForSeconds(pause);
                }
            }

            ApplyDayCompletionRewards();
            OnAllWavesCleared?.Invoke();
        }

        private DayData ResolveSelectedDay()
        {
            int targetDay = GameSession.SelectedWarDay;
            for (int i = 0; i < warDays.Count; i++)
            {
                if (warDays[i] != null && warDays[i].DayNumber == targetDay)
                {
                    return warDays[i];
                }
            }

            return null;
        }

        private GameObject ResolveEnemyPrefab(WaveEntry entry, int waveIdx)
        {
            if (entry != null && entry.enemyPrefab != null) return entry.enemyPrefab;
            if (activeDay != null && activeDay.EnemyPrefabs != null && activeDay.EnemyPrefabs.Count > 0)
            {
                return activeDay.EnemyPrefabs[waveIdx % activeDay.EnemyPrefabs.Count];
            }

            return fallbackEnemyPrefab;
        }

        private void ApplyDayCompletionRewards()
        {
            if (activeDay == null || SaveSystem.Instance == null) return;
            SaveSystem.Instance.SetFurthestWarDay(activeDay.DayNumber + 1);
            if (!string.IsNullOrEmpty(activeDay.UnlockHeroId))
            {
                SaveSystem.Instance.UnlockHero(activeDay.UnlockHeroId);
            }
        }

        private void SpawnOne(GameObject prefab)
        {
            Vector3 pos = transform.position;
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform pt = spawnPoints[UnityEngine.Random.Range(0, spawnPoints.Length)];
                if (pt != null) pos = pt.position;
            }

            GameObject enemyObj = prefab != null
                ? Instantiate(prefab, pos, Quaternion.identity)
                : CreatePlaceholderEnemy(pos);

            EnemyHealth eh = enemyObj.GetComponent<EnemyHealth>();
            if (eh == null) eh = enemyObj.AddComponent<EnemyHealth>();
            eh.OnDefeated += HandleEnemyDefeated;
            aliveEnemies.Add(eh);

            EnemyAI ai = enemyObj.GetComponent<EnemyAI>();
            if (ai != null)
            {
                GameObject playerObj = GameObject.FindWithTag("Player");
                if (playerObj != null) ai.SetTarget(playerObj.transform);
            }
        }

        private void HandleEnemyDefeated(EnemyHealth eh)
        {
            aliveEnemies.Remove(eh);
        }

        private GameObject CreatePlaceholderEnemy(Vector3 pos)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "KauravaSoldier";
            go.tag = "Enemy";
            go.transform.position = pos + Vector3.up;
            var rend = go.GetComponent<Renderer>();
            if (rend != null) rend.material.color = new Color(0.75f, 0.2f, 0.16f);
            go.AddComponent<EnemyHealth>();
            go.AddComponent<EnemyAI>();
            return go;
        }
    }
}
