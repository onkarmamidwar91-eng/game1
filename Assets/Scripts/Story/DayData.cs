using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Story
{
    /// <summary>
    /// ScriptableObject defining one of the 18 Kurukshetra war days: commander, waves, boss, lighting, and Dharma target.
    /// </summary>
    [CreateAssetMenu(fileName = "DayData", menuName = "Kurukshetra/Day Data")]
    public class DayData : ScriptableObject
    {
        [SerializeField] private int dayNumber = 1;
        [SerializeField] private string commanderName = "Bhishma";
        [SerializeField] private string dayTitle;
        [SerializeField] private string formationName = "Krauncha";
        [SerializeField] private bool isNightBattle;
        [SerializeField] private int waveCount = 3;
        [SerializeField] private int enemiesPerWave = 6;
        [SerializeField] private float dharmaTarget = 50f;
        [SerializeField] private string bossName;
        [SerializeField] private string unlockHeroId;
        [SerializeField] private List<GameObject> enemyPrefabs = new List<GameObject>();
        [SerializeField] private GameObject bossPrefab;

        public int DayNumber => dayNumber;
        public string CommanderName => commanderName;
        public string DayTitle => dayTitle;
        public string FormationName => formationName;
        public bool IsNightBattle => isNightBattle;
        public int WaveCount => waveCount;
        public int EnemiesPerWave => enemiesPerWave;
        public float DharmaTarget => dharmaTarget;
        public string BossName => bossName;
        public string UnlockHeroId => unlockHeroId;
        public IReadOnlyList<GameObject> EnemyPrefabs => enemyPrefabs;
        public GameObject BossPrefab => bossPrefab;
    }
}
