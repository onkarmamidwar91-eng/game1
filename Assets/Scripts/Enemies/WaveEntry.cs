using System;
using UnityEngine;

namespace Kurukshetra.Enemies
{
    /// <summary>
    /// Single wave composition inside a WaveData ScriptableObject.
    /// </summary>
    [Serializable]
    public class WaveEntry
    {
        public string waveTitle = "Wave";
        public GameObject enemyPrefab;
        public int count = 5;
        public float spawnInterval = 0.6f;
    }
}
