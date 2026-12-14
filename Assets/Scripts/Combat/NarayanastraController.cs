using System;
using System.Collections;
using System.Collections.Generic;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Ashwatthama's Narayanastra mechanic: 40 homing light arrows survived only by standing still and holding Block.
    /// </summary>
    public class NarayanastraController : MonoBehaviour
    {
        [SerializeField] private GameObject projectileVisualPrefab;
        [SerializeField] private int projectileCount = 40;
        [SerializeField] private float survivalDuration = 6f;
        [SerializeField] private float dharmaReward = 15f;
        [SerializeField] private int violationDamage = 18;

        private readonly List<Transform> activeProjectiles = new List<Transform>();
        private Vector3 lastPlayerPos;
        private bool isRunning;

        public event Action OnTutorialCue;
        public event Action OnNarayanastraSurvived;
        public event Action OnCounterViolated;

        /// <summary>
        /// Triggers the Narayanastra phase against the target player.
        /// </summary>
        public void BeginNarayanastra(Transform playerTarget, Func<bool> isPlayerBlocking, Func<bool> isPlayerAttacking)
        {
            if (isRunning || playerTarget == null)
            {
                return;
            }

            StartCoroutine(NarayanastraRoutine(playerTarget, isPlayerBlocking, isPlayerAttacking));
        }

        private IEnumerator NarayanastraRoutine(Transform player, Func<bool> isBlocking, Func<bool> isAttacking)
        {
            isRunning = true;
            OnTutorialCue?.Invoke();
            SpawnRing(player.position);

            lastPlayerPos = player.position;
            float elapsed = 0f;
            float hitCooldown = 0f;
            bool violated = false;

            while (elapsed < survivalDuration && player != null)
            {
                float moveDist = Vector3.Distance(player.position, lastPlayerPos);
                lastPlayerPos = player.position;

                bool blocking = isBlocking != null && isBlocking();
                bool attacking = isAttacking != null && isAttacking();
                bool calm = moveDist < 0.03f && blocking && !attacking;

                float homeSpeed = calm ? 2.5f : 14f;
                for (int i = 0; i < activeProjectiles.Count; i++)
                {
                    Transform p = activeProjectiles[i];
                    if (p == null) continue;

                    Vector3 targetPos = player.position + Vector3.up * 1.2f;
                    if (calm)
                    {
                        // Orbit harmlessly around the calm player
                        float ang = Time.time * 1.8f + i * (Mathf.PI * 2f / projectileCount);
                        Vector3 orbit = targetPos + new Vector3(Mathf.Cos(ang) * 4.5f, 1.2f, Mathf.Sin(ang) * 4.5f);
                        p.position = Vector3.MoveTowards(p.position, orbit, homeSpeed * Time.deltaTime);
                    }
                    else
                    {
                        p.position = Vector3.MoveTowards(p.position, targetPos, homeSpeed * Time.deltaTime);
                        p.LookAt(targetPos);
                        if (hitCooldown <= 0f && Vector3.Distance(p.position, targetPos) < 0.9f)
                        {
                            violated = true;
                            hitCooldown = 0.45f;
                            IDamageable dmg = player.GetComponent<IDamageable>();
                            if (dmg != null)
                            {
                                dmg.TakeDamage(new DamageInfo
                                {
                                    amount = violationDamage,
                                    weaponType = WeaponType.Bow,
                                    source = gameObject,
                                    hitPoint = targetPos,
                                    isHeavy = true
                                });
                            }

                            OnCounterViolated?.Invoke();
                        }
                    }
                }

                hitCooldown -= Time.deltaTime;
                elapsed += Time.deltaTime;
                yield return null;
            }

            ClearRing();
            isRunning = false;

            if (!violated)
            {
                if (DharmaManager.Instance != null)
                {
                    DharmaManager.Instance.Change(dharmaReward);
                }

                OnNarayanastraSurvived?.Invoke();
            }
        }

        private void SpawnRing(Vector3 center)
        {
            ClearRing();
            for (int i = 0; i < projectileCount; i++)
            {
                float ang = (Mathf.PI * 2f * i) / projectileCount;
                Vector3 pos = center + new Vector3(Mathf.Cos(ang) * 8f, 3.2f, Mathf.Sin(ang) * 8f);
                GameObject obj = projectileVisualPrefab != null
                    ? Instantiate(projectileVisualPrefab, pos, Quaternion.identity)
                    : GameObject.CreatePrimitive(PrimitiveType.Sphere);
                if (projectileVisualPrefab == null)
                {
                    obj.transform.position = pos;
                    obj.transform.localScale = Vector3.one * 0.25f;
                }

                activeProjectiles.Add(obj.transform);
            }
        }

        private void ClearRing()
        {
            for (int i = 0; i < activeProjectiles.Count; i++)
            {
                if (activeProjectiles[i] != null)
                {
                    Destroy(activeProjectiles[i].gameObject);
                }
            }

            activeProjectiles.Clear();
        }
    }
}
