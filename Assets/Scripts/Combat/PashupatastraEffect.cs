using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Pashupatastra effect (Arjuna only): deals 500 damage to all enemies in view and stuns the caster for 2 seconds.
    /// </summary>
    public class PashupatastraEffect : AstraEffectBase
    {
        [SerializeField] private float purgeRadius = 35f;
        [SerializeField] private int purgeDamage = 500;
        [SerializeField] private float selfStunDuration = 2f;

        /// <summary>
        /// Purges enemies within camera/arena view and stuns the caster afterwards.
        /// </summary>
        public override void Execute(AstraData data, GameObject caster, Vector3 casterOrigin, Vector3 aimDirection)
        {
            Camera cam = Camera.main;
            Collider[] cols = Physics.OverlapSphere(casterOrigin, purgeRadius);
            var tracker = new HashSet<int>();

            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (caster != null && col.transform.IsChildOf(caster.transform))
                {
                    continue;
                }

                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(col.transform.position);
                    if (vp.z <= 0f || vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f)
                    {
                        continue;
                    }
                }

                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target != null && tracker.Add(col.transform.root.GetInstanceID()))
                {
                    target.TakeDamage(new DamageInfo
                    {
                        amount = purgeDamage,
                        weaponType = WeaponType.Bow,
                        source = caster,
                        knockback = (col.transform.position - casterOrigin).normalized * 14f,
                        hitPoint = col.transform.position,
                        isHeavy = true,
                        breaksShield = true
                    });
                }
            }

            if (caster != null)
            {
                StartCoroutine(StunCasterRoutine(caster));
            }
            else
            {
                Destroy(gameObject, 3f);
            }
        }

        private IEnumerator StunCasterRoutine(GameObject caster)
        {
            MonoBehaviour[] scripts = caster.GetComponents<MonoBehaviour>();
            var disabled = new List<MonoBehaviour>();
            for (int i = 0; i < scripts.Length; i++)
            {
                if (scripts[i] != null && scripts[i].enabled && scripts[i].GetType().Name.Contains("Controller"))
                {
                    scripts[i].enabled = false;
                    disabled.Add(scripts[i]);
                }
            }

            yield return new WaitForSeconds(selfStunDuration);

            for (int i = 0; i < disabled.Count; i++)
            {
                if (disabled[i] != null)
                {
                    disabled[i].enabled = true;
                }
            }

            Destroy(gameObject, 1f);
        }
    }
}
