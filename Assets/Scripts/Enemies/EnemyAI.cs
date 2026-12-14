using Kurukshetra.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Kurukshetra.Enemies
{
    /// <summary>
    /// NavMesh-driven enemy AI supporting chase, circling, melee/ranged attacks, and stagger recovery.
    /// </summary>
    public class EnemyAI : MonoBehaviour
    {
        [SerializeField] private EnemyType enemyType = EnemyType.Infantry;
        [SerializeField] private float moveSpeed = 3.6f;
        [SerializeField] private float attackRange = 2.0f;
        [SerializeField] private float preferredStrafeRange = 3.2f;
        [SerializeField] private int attackDamage = 12;
        [SerializeField] private float attackCooldown = 1.4f;
        [SerializeField] private float staggerDuration = 0.7f;
        [SerializeField] private ProjectileBase projectilePrefab;

        private NavMeshAgent agent;
        private EnemyHealth health;
        private CharacterAnimator characterAnimator;
        private Transform playerTarget;
        private float nextAttackTime;
        private float staggerTimer;
        private int strafeSign = 1;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            health = GetComponent<EnemyHealth>();
            characterAnimator = GetComponent<CharacterAnimator>();
            strafeSign = Random.value > 0.5f ? 1 : -1;
            if (agent != null)
            {
                agent.speed = moveSpeed;
            }
        }

        private void Start()
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null)
            {
                playerTarget = playerObj.transform;
            }

            if (health != null)
            {
                health.OnStaggered += HandleStagger;
            }
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.OnStaggered -= HandleStagger;
            }
        }

        /// <summary>
        /// Assigns a runtime player target so Update avoids tag searches.
        /// </summary>
        public void SetTarget(Transform target)
        {
            playerTarget = target;
        }

        private void Update()
        {
            if (health != null && health.IsDead)
            {
                return;
            }

            if (staggerTimer > 0f)
            {
                staggerTimer -= Time.deltaTime;
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }

                return;
            }

            if (playerTarget == null)
            {
                return;
            }

            Vector3 flatDelta = playerTarget.position - transform.position;
            flatDelta.y = 0f;
            float dist = flatDelta.magnitude;
            FaceTarget();

            if (dist > attackRange)
            {
                MoveTowardOrCircle(dist);
            }
            else
            {
                if (agent != null && agent.isOnNavMesh)
                {
                    agent.isStopped = true;
                }

                if (Time.time >= nextAttackTime)
                {
                    nextAttackTime = Time.time + attackCooldown;
                    PerformAttack();
                }
            }
        }

        private void MoveTowardOrCircle(float dist)
        {
            Vector3 destination = playerTarget.position;
            if (enemyType == EnemyType.Infantry && dist <= preferredStrafeRange)
            {
                Vector3 toPlayer = (playerTarget.position - transform.position).normalized;
                Vector3 tangent = Vector3.Cross(Vector3.up, toPlayer) * strafeSign;
                destination = transform.position + (tangent * 2f + toPlayer * 0.5f);
            }

            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = false;
                agent.SetDestination(destination);
            }
            else
            {
                Vector3 stepDir = (destination - transform.position);
                stepDir.y = 0f;
                if (stepDir.sqrMagnitude > 0.01f)
                {
                    transform.position += stepDir.normalized * (moveSpeed * Time.deltaTime);
                }
            }
        }

        private void PerformAttack()
        {
            if (characterAnimator != null)
            {
                WeaponType wType = enemyType == EnemyType.Archer ? WeaponType.Bow : WeaponType.Sword;
                characterAnimator.PlayAttack(wType, enemyType == EnemyType.CharioteerElite);
            }

            if (enemyType == EnemyType.Archer && projectilePrefab != null)
            {
                Vector3 pos = transform.position + Vector3.up * 1.2f + transform.forward * 0.6f;
                Vector3 dir = (playerTarget.position + Vector3.up - pos).normalized;
                ProjectileBase arrow = Instantiate(projectilePrefab, pos, Quaternion.LookRotation(dir));
                arrow.Launch(dir, gameObject, attackDamage, 22f, 1, false);
                return;
            }

            IDamageable target = playerTarget.GetComponent<IDamageable>();
            if (target != null)
            {
                target.TakeDamage(new DamageInfo
                {
                    amount = attackDamage,
                    weaponType = WeaponType.Sword,
                    source = gameObject,
                    knockback = transform.forward * 3f,
                    hitPoint = playerTarget.position,
                    isHeavy = enemyType == EnemyType.CharioteerElite
                });
            }
        }

        private void FaceTarget()
        {
            Vector3 look = playerTarget.position - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
            }
        }

        private void HandleStagger(DamageInfo info)
        {
            staggerTimer = staggerDuration;
        }
    }
}
