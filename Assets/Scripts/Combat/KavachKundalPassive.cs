using System;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Karna's Kavach-Kundal passive: 50% damage reduction until broken by three heavy hits.
    /// </summary>
    public class KavachKundalPassive : MonoBehaviour
    {
        [SerializeField] private int heavyHitsToBreak = 3;
        [SerializeField] private GameObject goldenAuraVisual;

        private int heavyHitsTaken;
        private bool isBroken;

        public bool IsActive => !isBroken;
        public int RemainingHeavyHits => Mathf.Max(0, heavyHitsToBreak - heavyHitsTaken);

        public event Action<int, int> OnHeavyHitAbsorbed;
        public event Action OnKavachBroken;

        private void Start()
        {
            if (goldenAuraVisual != null)
            {
                goldenAuraVisual.SetActive(true);
            }
        }

        /// <summary>
        /// Filters incoming damage, halving it while active and tracking heavy hits toward breaking.
        /// </summary>
        public int FilterDamage(DamageInfo info)
        {
            if (isBroken)
            {
                return info.amount;
            }

            int reduced = Mathf.RoundToInt(info.amount * 0.5f);
            if (info.isHeavy)
            {
                heavyHitsTaken++;
                OnHeavyHitAbsorbed?.Invoke(heavyHitsTaken, heavyHitsToBreak);
                if (heavyHitsTaken >= heavyHitsToBreak)
                {
                    isBroken = true;
                    if (goldenAuraVisual != null)
                    {
                        goldenAuraVisual.SetActive(false);
                    }

                    OnKavachBroken?.Invoke();
                }
            }

            return reduced;
        }
    }
}
