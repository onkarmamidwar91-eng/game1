using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Enemies
{
    /// <summary>
    /// ScriptableObject defining a sequence of enemy waves for the Battlefield arena.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "Kurukshetra/Wave Data")]
    public class WaveData : ScriptableObject
    {
        [SerializeField] private float delayBetweenWaves = 4f;
        [SerializeField] private List<WaveEntry> waves = new List<WaveEntry>();

        public float DelayBetweenWaves => delayBetweenWaves;
        public IReadOnlyList<WaveEntry> Waves => waves;
    }
}
