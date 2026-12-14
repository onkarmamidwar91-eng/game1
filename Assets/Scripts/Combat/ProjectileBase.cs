using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Base projectile handling velocity, gravity, lifetime, and per-target pierce limits.
    /// </summary>
    public class ProjectileBase : MonoBehaviour
    {
        [SerializeField] protected float speed = 28f;
        [SerializeField] protected float gravity = 1.5f;
        [SerializeField] protected float lifetime = 4f;
        [SerializeField] protected int pierceCount = 1;
        [SerializeField] protected int damage = 20;
        [SerializeField] protected WeaponType weaponType = WeaponType.Bow;
        [SerializeField] protected GameObject hitVfxPrefab;

        private readonly HashSet<int> hitTargets = new HashSet<int>();
        private Vector3 velocity;
        private GameObject ownerObject;
        private bool isHeavyShot;
        private int remainingPierces;
        private float lifeTimer;

        /// <summary>
        /// Initializes and launches the projectile along the given world direction.
        /// </summary>
        public virtual void Launch(Vector3 direction, GameObject owner, int overrideDamage = -1, float overrideSpeed = -1f, int overridePierce = -1, bool heavy = false)
        {
            hitTargets.Clear();
            ownerObject = owner;
            isHeavyShot = heavy;
            lifeTimer = 0f;
            if (overrideDamage >= 0) damage = overrideDamage;
            if (overrideSpeed > 0f) speed = overrideSpeed;
            remainingPierces = overridePierce > 0 ? overridePierce : Mathf.Max(1, pierceCount);

            Vector3 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            velocity = dir * speed;
            transform.rotation = Quaternion.LookRotation(dir);
        }

        protected virtual void Update()
        {
            lifeTimer += Time.deltaTime;
            if (lifeTimer >= lifetime)
            {
                DespawnSelf();
                return;
            }

            velocity.y -= gravity * Time.deltaTime;
            Vector3 step = velocity * Time.deltaTime;
            if (step.sqrMagnitude > 0.0001f)
            {
                if (Physics.Raycast(transform.position, step.normalized, out RaycastHit hit, step.magnitude))
                {
                    if (HandleHit(hit.collider, hit.point))
                    {
                        return;
                    }
                }

                transform.position += step;
                if (velocity.sqrMagnitude > 0.01f)
                {
                    transform.rotation = Quaternion.LookRotation(velocity.normalized);
                }
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            HandleHit(other, other.ClosestPoint(transform.position));
        }

        protected virtual bool HandleHit(Collider other, Vector3 hitPoint)
        {
            if (other == null || (ownerObject != null && other.transform.IsChildOf(ownerObject.transform)))
            {
                return false;
            }

            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null)
            {
                int id = other.transform.root.GetInstanceID();
                if (!hitTargets.Add(id))
                {
                    return false;
                }

                target.TakeDamage(new DamageInfo
                {
                    amount = damage,
                    weaponType = weaponType,
                    source = ownerObject,
                    knockback = velocity.normalized * 4f,
                    hitPoint = hitPoint,
                    isHeavy = isHeavyShot
                });

                SpawnImpactVfx(hitPoint);
                remainingPierces--;
                if (remainingPierces <= 0)
                {
                    DespawnSelf();
                    return true;
                }

                return false;
            }

            if (!other.isTrigger)
            {
                SpawnImpactVfx(hitPoint);
                DespawnSelf();
                return true;
            }

            return false;
        }

        private void DespawnSelf()
        {
            if (Kurukshetra.Core.ProjectilePool.Instance != null)
            {
                Kurukshetra.Core.ProjectilePool.Instance.Despawn(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void SpawnImpactVfx(Vector3 point)
        {
            if (hitVfxPrefab != null)
            {
                Destroy(Instantiate(hitVfxPrefab, point, Quaternion.identity), 2f);
            }
        }
    }
}
