using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Brahmastra effect: 40m piercing beam dealing 300 damage once per enemy, leaving a scorch decal, with lone-weak penalty.
    /// </summary>
    public class BrahmastraEffect : AstraEffectBase
    {
        [SerializeField] private float beamLength = 40f;
        [SerializeField] private float beamRadius = 1.6f;
        [SerializeField] private int beamDamage = 300;
        [SerializeField] private float loneWeakPenalty = -20f;

        /// <summary>
        /// Fires the 40m Brahmastra line beam and applies the lone-weak-enemy Dharma rule.
        /// </summary>
        public override void Execute(AstraData data, GameObject caster, Vector3 casterOrigin, Vector3 aimDirection)
        {
            Vector3 dir = aimDirection.sqrMagnitude > 0.001f ? aimDirection.normalized : Vector3.forward;
            RaycastHit[] hits = Physics.SphereCastAll(casterOrigin, beamRadius, dir, beamLength);

            var hitRoots = new HashSet<int>();
            bool hitBossOrElite = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i].collider;
                if (caster != null && col.transform.IsChildOf(caster.transform))
                {
                    continue;
                }

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target != null && hitRoots.Add(col.transform.root.GetInstanceID()))
                {
                    if (col.transform.root.CompareTag("Boss") || col.transform.root.name.Contains("Boss") || col.transform.root.name.Contains("Elite"))
                    {
                        hitBossOrElite = true;
                    }

                    target.TakeDamage(new DamageInfo
                    {
                        amount = beamDamage,
                        weaponType = WeaponType.Bow,
                        source = caster,
                        knockback = dir * 12f,
                        hitPoint = hits[i].point,
                        isHeavy = true,
                        breaksShield = true
                    });
                }
            }

            if (data != null && data.ScorchDecalPrefab != null)
            {
                Vector3 decalPos = casterOrigin + dir * (beamLength * 0.4f);
                decalPos.y = 0.02f;
                Destroy(Instantiate(data.ScorchDecalPrefab, decalPos, Quaternion.LookRotation(dir)), 20f);
            }

            if (hitRoots.Count == 1 && !hitBossOrElite && DharmaManager.Instance != null)
            {
                DharmaManager.Instance.Change(loneWeakPenalty);
            }

            Destroy(gameObject, 3f);
        }
    }
}
