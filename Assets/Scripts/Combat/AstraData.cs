using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// ScriptableObject configuring a divine Astra's cost, cooldown, VFX, and restrictions.
    /// </summary>
    [CreateAssetMenu(fileName = "AstraData", menuName = "Kurukshetra/Astra Data")]
    public class AstraData : ScriptableObject
    {
        [SerializeField] private string astraName;
        [SerializeField] [TextArea(2, 4)] private string description;
        [SerializeField] private float dharmaCost = 60f;
        [SerializeField] private float cooldown = 15f;
        [SerializeField] private float chargeTime = 2f;
        [SerializeField] private float minimumDharmaRequired = 0f;
        [SerializeField] private int usesPerBattle = 1;
        [SerializeField] private GameObject vfxPrefab;
        [SerializeField] private AudioClip castSfx;
        [SerializeField] private List<string> allowedHeroIds = new List<string>();
        [SerializeField] private string effectTypeName;
        [SerializeField] private GameObject scorchDecalPrefab;

        public string AstraName => astraName;
        public string Description => description;
        public float DharmaCost => dharmaCost;
        public float Cooldown => cooldown;
        public float ChargeTime => chargeTime;
        public float MinimumDharmaRequired => minimumDharmaRequired;
        public int UsesPerBattle => usesPerBattle;
        public GameObject VfxPrefab => vfxPrefab;
        public AudioClip CastSfx => castSfx;
        public IReadOnlyList<string> AllowedHeroIds => allowedHeroIds;
        public string EffectTypeName => effectTypeName;
        public GameObject ScorchDecalPrefab => scorchDecalPrefab;

        /// <summary>
        /// Returns true if the given hero identifier is permitted to invoke this Astra.
        /// </summary>
        public bool IsHeroAllowed(string heroId)
        {
            if (allowedHeroIds == null || allowedHeroIds.Count == 0)
            {
                return true;
            }

            return !string.IsNullOrEmpty(heroId) && allowedHeroIds.Contains(heroId);
        }
    }
}
