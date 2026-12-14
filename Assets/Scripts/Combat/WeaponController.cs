using System;
using System.Collections;
using Kurukshetra.Core;
using Kurukshetra.Player;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Equips WeaponData assets on hero sockets and dispatches light, heavy, and special attacks.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private WeaponData startingWeapon;
        [SerializeField] private Transform rightHandSocket;
        [SerializeField] private Transform leftHandSocket;
        [SerializeField] private Transform backSocket;
        [SerializeField] private Transform fireOrigin;
        [SerializeField] private HitFeedback hitFeedback;
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float staminaRegenPerSec = 18f;

        private WeaponData currentWeapon;
        private GameObject equippedInstance;
        private Quaternion equippedRestLocalRot = Quaternion.identity;
        private HitDetector activeHitDetector;
        private Animator animator;
        private CharacterAnimator characterAnimator;
        private GandivaBowBehavior gandivaBehavior;
        private VijayaBowBehavior vijayaBehavior;
        private GadaWeaponBehavior gadaBehavior;
        private ChariotWheelBehavior wheelBehavior;
        private KhadgaWeaponBehavior khadgaBehavior;
        private BhalaWeaponBehavior bhalaBehavior;

        private float currentStamina;
        private float nextAttackTime;
        private float nextSpecialTime;
        private bool pendingHeavyAttack;
        private bool isDrawingBow;
        private float bowDrawTimer;
        private int comboStep;
        private ProjectileBase queuedAstraOverride;

        /// <summary>
        /// Currently equipped WeaponData asset.
        /// </summary>
        public WeaponData CurrentWeapon => currentWeapon;

        /// <summary>
        /// Current stamina value (0 to maxStamina).
        /// </summary>
        public float Stamina => currentStamina;

        /// <summary>
        /// Remaining cooldown seconds on the active weapon's special attack.
        /// </summary>
        public float SpecialCooldownRemaining => Mathf.Max(0f, nextSpecialTime - Time.time);

        /// <summary>
        /// Current light-attack combo index (0..3).
        /// </summary>
        public int CurrentComboStep => comboStep;

        /// <summary>
        /// Configured muzzle/release transform for ranged shots.
        /// </summary>
        public Transform FireOrigin => fireOrigin;

        public event Action<WeaponData> OnWeaponEquipped;
        public event Action<WeaponData> OnWeaponUnequipped;
        public event Action<float, float> OnStaminaChanged;
        public event Action<WeaponData, bool> OnAttackTriggered;

        private void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            characterAnimator = GetComponent<CharacterAnimator>();
            gandivaBehavior = GetComponent<GandivaBowBehavior>();
            vijayaBehavior = GetComponent<VijayaBowBehavior>();
            gadaBehavior = GetComponent<GadaWeaponBehavior>();
            wheelBehavior = GetComponent<ChariotWheelBehavior>();
            khadgaBehavior = GetComponent<KhadgaWeaponBehavior>();
            bhalaBehavior = GetComponent<BhalaWeaponBehavior>();
            if (hitFeedback == null)
            {
                hitFeedback = GetComponent<HitFeedback>();
            }

            // Prefer articulated hand sockets inside Arm_R / Arm_L when present so weapons move with limbs
            Transform handR = FindChildRecursive(transform, "HandSocket_R");
            Transform handL = FindChildRecursive(transform, "HandSocket_L");
            if (handR != null) rightHandSocket = handR;
            if (handL != null) leftHandSocket = handL;

            currentStamina = maxStamina;
        }

        private void Start()
        {
            if (startingWeapon != null)
            {
                Equip(startingWeapon);
            }

            BindInputEvents(true);
        }

        private void OnDestroy()
        {
            BindInputEvents(false);
        }

        private void Update()
        {
            if (currentStamina < maxStamina)
            {
                currentStamina = Mathf.Min(maxStamina, currentStamina + staminaRegenPerSec * Time.deltaTime);
                OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            }

            if (isDrawingBow)
            {
                bowDrawTimer += Time.deltaTime;
                if (characterAnimator != null && gandivaBehavior == null && vijayaBehavior == null)
                {
                    characterAnimator.SetDrawingBow(true, Mathf.Clamp01(bowDrawTimer / 1.0f));
                }
            }
        }

        /// <summary>
        /// Equips the supplied WeaponData onto its configured socket, replacing any prior weapon.
        /// </summary>
        public void Equip(WeaponData weapon)
        {
            Unequip();
            if (weapon == null)
            {
                return;
            }

            currentWeapon = weapon;
            Transform socket = ResolveSocket(weapon.Socket);
            if (weapon.WeaponPrefab != null && socket != null)
            {
                equippedInstance = Instantiate(weapon.WeaponPrefab, socket, false);
                float gripPitch = weapon.WeaponType == WeaponType.Bow ? 78f : (weapon.WeaponType == WeaponType.Wheel ? 15f : 42f);
                equippedInstance.transform.rotation = transform.rotation * Quaternion.Euler(gripPitch, 0f, 0f);
                equippedRestLocalRot = equippedInstance.transform.localRotation;
                activeHitDetector = equippedInstance.GetComponentInChildren<HitDetector>();
                if (activeHitDetector != null)
                {
                    activeHitDetector.OnHitLanded += HandleMeleeHit;
                }
            }

            if (animator != null && weapon.AnimationSet != null)
            {
                animator.runtimeAnimatorController = weapon.AnimationSet;
            }

            comboStep = 0;
            OnWeaponEquipped?.Invoke(currentWeapon);
        }

        /// <summary>
        /// Removes the currently equipped weapon instance and clears references.
        /// </summary>
        public void Unequip()
        {
            if (activeHitDetector != null)
            {
                activeHitDetector.OnHitLanded -= HandleMeleeHit;
                activeHitDetector.EndSwing();
                activeHitDetector = null;
            }

            if (equippedInstance != null)
            {
                Destroy(equippedInstance);
                equippedInstance = null;
            }

            if (currentWeapon != null)
            {
                WeaponData previous = currentWeapon;
                currentWeapon = null;
                OnWeaponUnequipped?.Invoke(previous);
            }
        }

        /// <summary>
        /// Executes a light attack with the equipped weapon.
        /// </summary>
        public virtual void LightAttack()
        {
            if (currentWeapon == null || Time.time < nextAttackTime)
            {
                return;
            }

            nextAttackTime = Time.time + (0.42f / Mathf.Max(0.1f, currentWeapon.AttackSpeed));
            pendingHeavyAttack = false;
            comboStep = (comboStep + 1) % 4;
            FaceAimHorizontal();
            OnAttackTriggered?.Invoke(currentWeapon, false);

            if (currentWeapon.WeaponType == WeaponType.Bow)
            {
                FireBowProjectile(currentWeapon.LightDamage, 30f, 1, false);
                return;
            }

            if (gadaBehavior != null && currentWeapon.WeaponType == WeaponType.Mace)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(false));
                PlayWeaponAudio(0.55f);
                gadaBehavior.ExecuteComboHit();
                return;
            }

            if (khadgaBehavior != null && currentWeapon.WeaponType == WeaponType.Sword)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(false));
                PlayWeaponAudio(0.55f);
                khadgaBehavior.ExecuteComboHit();
                return;
            }

            if (bhalaBehavior != null && currentWeapon.WeaponType == WeaponType.Spear)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(false));
                PlayWeaponAudio(0.55f);
                bhalaBehavior.ExecuteThrust();
                return;
            }

            if (wheelBehavior != null && currentWeapon.WeaponType == WeaponType.Wheel)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(false));
                PlayWeaponAudio(0.55f);
                wheelBehavior.SpinningSlash();
                return;
            }

            PerformMeleeSwing(currentWeapon.LightDamage, currentWeapon.KnockbackForce, false, false);
        }

        /// <summary>
        /// Executes a heavy attack if enough stamina is available.
        /// </summary>
        public virtual void HeavyAttack(float chargeNormalized = 1f)
        {
            if (currentWeapon == null || Time.time < nextAttackTime)
            {
                return;
            }

            if (!TryConsumeStamina(currentWeapon.StaminaCost))
            {
                return;
            }

            nextAttackTime = Time.time + (0.72f / Mathf.Max(0.1f, currentWeapon.AttackSpeed));
            pendingHeavyAttack = true;
            FaceAimHorizontal();
            OnAttackTriggered?.Invoke(currentWeapon, true);

            float t = Mathf.Clamp01(chargeNormalized);
            int scaledDamage = Mathf.RoundToInt(Mathf.Lerp(currentWeapon.LightDamage, currentWeapon.HeavyDamage, t));
            if (currentWeapon.WeaponType == WeaponType.Bow)
            {
                float speed = Mathf.Lerp(26f, 44f, t);
                FireBowProjectile(scaledDamage, speed, 1, t >= 0.8f);
                return;
            }

            if (gadaBehavior != null && currentWeapon.WeaponType == WeaponType.Mace)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(true));
                PlayWeaponAudio(0.75f);
                gadaBehavior.ExecuteOverheadSlam();
                return;
            }

            if (bhalaBehavior != null && currentWeapon.WeaponType == WeaponType.Spear)
            {
                StartCoroutine(PlayWeaponSwingVisualRoutine(true));
                PlayWeaponAudio(0.75f);
                bhalaBehavior.ExecuteChargedLunge();
                return;
            }

            PerformMeleeSwing(scaledDamage, currentWeapon.KnockbackForce * 1.5f, true, currentWeapon.WeaponType == WeaponType.Mace);
        }

        /// <summary>
        /// Triggers the equipped weapon's signature special move if off cooldown and stamina allows.
        /// </summary>
        public virtual void SpecialAttack()
        {
            if (currentWeapon == null)
            {
                return;
            }

            FaceAimHorizontal();
            if (gandivaBehavior != null && currentWeapon.WeaponType == WeaponType.Bow)
            {
                OnAttackTriggered?.Invoke(currentWeapon, true);
                gandivaBehavior.TriggerRapidVolley();
                return;
            }

            if (vijayaBehavior != null && currentWeapon.WeaponType == WeaponType.Bow)
            {
                OnAttackTriggered?.Invoke(currentWeapon, true);
                vijayaBehavior.TriggerSuryaShot();
                return;
            }

            if (gadaBehavior != null && currentWeapon.WeaponType == WeaponType.Mace)
            {
                OnAttackTriggered?.Invoke(currentWeapon, true);
                gadaBehavior.TriggerWhirlwind();
                return;
            }

            if (wheelBehavior != null && currentWeapon.WeaponType == WeaponType.Wheel)
            {
                OnAttackTriggered?.Invoke(currentWeapon, true);
                wheelBehavior.ThrowWheel();
                return;
            }

            if (khadgaBehavior != null && currentWeapon.WeaponType == WeaponType.Sword)
            {
                OnAttackTriggered?.Invoke(currentWeapon, true);
                khadgaBehavior.TriggerHorseRushDash();
                return;
            }

            if (bhalaBehavior != null && currentWeapon.WeaponType == WeaponType.Spear)
            {
                if (bhalaBehavior.TryCastDharmaWard())
                {
                    OnAttackTriggered?.Invoke(currentWeapon, true);
                    return;
                }
            }

            if (Time.time < nextSpecialTime || !TryConsumeStamina(currentWeapon.SpecialStaminaCost))
            {
                return;
            }

            nextSpecialTime = Time.time + currentWeapon.SpecialCooldown;
            OnAttackTriggered?.Invoke(currentWeapon, true);

            if (currentWeapon.WeaponType == WeaponType.Bow)
            {
                FireBowProjectile(currentWeapon.HeavyDamage, 38f, 4, true);
            }
            else
            {
                PerformMeleeSwing(currentWeapon.HeavyDamage, currentWeapon.KnockbackForce * 2f, true, true);
            }
        }

        /// <summary>
        /// Queues a projectile prefab override (used when an Astra replaces the next bow shot).
        /// </summary>
        public void QueueAstraProjectileOverride(ProjectileBase overridePrefab)
        {
            queuedAstraOverride = overridePrefab;
        }

        /// <summary>
        /// Animation Event hook opening the melee hit window at the exact strike frame.
        /// </summary>
        public void AnimEvent_BeginHitWindow()
        {
            if (activeHitDetector == null || currentWeapon == null)
            {
                return;
            }

            int dmg = pendingHeavyAttack ? currentWeapon.HeavyDamage : currentWeapon.LightDamage;
            activeHitDetector.BeginSwing(gameObject, dmg, currentWeapon.WeaponType, currentWeapon.KnockbackForce, pendingHeavyAttack);
        }

        /// <summary>
        /// Animation Event hook closing the melee hit window at the end of a swing.
        /// </summary>
        public void AnimEvent_EndHitWindow()
        {
            if (activeHitDetector != null)
            {
                activeHitDetector.EndSwing();
            }
        }

        /// <summary>
        /// Attempts to spend stamina; returns false if insufficient.
        /// </summary>
        public bool TryConsumeStamina(float amount)
        {
            if (currentStamina < amount)
            {
                return false;
            }

            currentStamina -= amount;
            OnStaminaChanged?.Invoke(currentStamina, maxStamina);
            return true;
        }

        private void PerformMeleeSwing(int damage, float knockback, bool isHeavy, bool breaksShield)
        {
            StartCoroutine(PlayWeaponSwingVisualRoutine(isHeavy));
            PlayWeaponAudio(0.55f);

            if (activeHitDetector != null)
            {
                StartCoroutine(AutoMeleeWindowRoutine(damage, knockback, isHeavy, breaksShield));
            }

            // Always run a reliable forward arc strike check so close enemies are never missed by socket angles
            Vector3 center = transform.position + transform.forward * Mathf.Max(1.0f, currentWeapon.Range * 0.58f) + Vector3.up * 0.9f;
            float arcRadius = Mathf.Max(1.35f, currentWeapon.Range * 0.65f);
            HitDetector.StaticOverlapBurst(center, arcRadius, gameObject, damage, currentWeapon.WeaponType, knockback, isHeavy, breaksShield, ~0, HandleMeleeHit);
        }

        private void PlayWeaponAudio(float volume)
        {
            if (currentWeapon != null && currentWeapon.HitSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(currentWeapon.HitSfx, volume);
            }
        }

        private void FaceAimHorizontal()
        {
            Vector3 dir = ResolveAimDirection(transform.position + Vector3.up * 1.35f);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir.normalized);
            }
        }

        private IEnumerator AutoMeleeWindowRoutine(int damage, float knockback, bool isHeavy, bool breaksShield)
        {
            activeHitDetector.BeginSwing(gameObject, damage, currentWeapon.WeaponType, knockback, isHeavy, breaksShield);
            yield return new WaitForSeconds(0.22f);
            if (activeHitDetector != null)
            {
                activeHitDetector.EndSwing();
            }
        }

        private void FireBowProjectile(int damage, float speed, int pierce, bool isHeavy)
        {
            Vector3 spawnPos = fireOrigin != null
                ? fireOrigin.position
                : transform.position + Vector3.up * 1.35f + transform.forward * 0.6f;

            Vector3 aimDir = ResolveAimDirection(spawnPos);
            Vector3 flatAim = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flatAim.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatAim.normalized);
            }

            if (currentWeapon.HitSfx != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX(currentWeapon.HitSfx, 0.75f);
            }
            StartCoroutine(PlayWeaponSwingVisualRoutine(isHeavy));

            if (queuedAstraOverride != null)
            {
                ProjectileBase astraProj = Instantiate(queuedAstraOverride, spawnPos, Quaternion.LookRotation(aimDir));
                astraProj.Launch(aimDir, gameObject, damage, speed, pierce, true);
                queuedAstraOverride = null;
                return;
            }

            if (currentWeapon.ProjectilePrefab != null)
            {
                GameObject go = ProjectilePool.Instance != null
                    ? ProjectilePool.Instance.Spawn(currentWeapon.ProjectilePrefab, spawnPos, Quaternion.LookRotation(aimDir))
                    : Instantiate(currentWeapon.ProjectilePrefab, spawnPos, Quaternion.LookRotation(aimDir));
                ProjectileBase proj = go.GetComponent<ProjectileBase>();
                if (proj != null)
                {
                    proj.Launch(aimDir, gameObject, damage, speed, pierce, isHeavy);
                }
            }
        }

        public Vector3 ResolveAimDirection(Vector3 spawnPos)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                var rig = cam.GetComponent<ThirdPersonCameraRig>();
                if (rig != null && rig.LockOnTarget != null)
                {
                    Vector3 targetCenter = rig.LockOnTarget.position + Vector3.up * 1.1f;
                    return (targetCenter - spawnPos).normalized;
                }

                Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.52f, 0f));
                Vector3 aimPoint = ray.origin + ray.direction * 45f;
                if (Physics.Raycast(ray, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (!hit.transform.IsChildOf(transform) && hit.distance > 2f)
                    {
                        aimPoint = hit.point;
                    }
                }

                Vector3 dir = aimPoint - spawnPos;
                if (dir.sqrMagnitude > 0.01f)
                {
                    return dir.normalized;
                }
            }

            return transform.forward;
        }

        private IEnumerator PlayWeaponSwingVisualRoutine(bool isHeavy)
        {
            if (equippedInstance == null) yield break;
            Transform t = equippedInstance.transform;
            Quaternion baseRot = equippedRestLocalRot;
            Vector3 basePos = Vector3.zero;
            float duration = isHeavy ? 0.24f : 0.16f;
            float elapsed = 0f;
            bool isBow = currentWeapon != null && currentWeapon.WeaponType == WeaponType.Bow;

            while (elapsed < duration && t != null)
            {
                float p = elapsed / duration;
                if (isBow)
                {
                    float kick = Mathf.Sin(p * Mathf.PI) * (isHeavy ? -0.14f : -0.08f);
                    t.localPosition = basePos + new Vector3(0f, 0f, kick);
                }
                else
                {
                    float swing = Mathf.Sin(p * Mathf.PI) * (isHeavy ? 85f : 65f);
                    t.localRotation = baseRot * Quaternion.Euler(swing, -swing * 0.4f, 0f);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (t != null)
            {
                t.localRotation = baseRot;
                t.localPosition = basePos;
            }
        }

        private void HandleMeleeHit(DamageInfo info)
        {
            if (hitFeedback != null && currentWeapon != null)
            {
                hitFeedback.PlayHit(info, currentWeapon.HitVfxPrefab, currentWeapon.HitSfx);
            }
        }

        private Transform ResolveSocket(WeaponSocket socket)
        {
            switch (socket)
            {
                case WeaponSocket.LeftHand:
                    return leftHandSocket != null ? leftHandSocket : transform;
                case WeaponSocket.Back:
                    return backSocket != null ? backSocket : transform;
                default:
                    return rightHandSocket != null ? rightHandSocket : transform;
            }
        }

        private void BindInputEvents(bool subscribe)
        {
            if (InputManager.Instance == null)
            {
                return;
            }

            if (subscribe)
            {
                InputManager.Instance.OnLightAttackPressed += HandleLightInput;
                InputManager.Instance.OnHeavyAttackPressed += HandleHeavyPressed;
                InputManager.Instance.OnHeavyAttackReleased += HandleHeavyInput;
                InputManager.Instance.OnSpecialPressed += HandleSpecialInput;
            }
            else
            {
                InputManager.Instance.OnLightAttackPressed -= HandleLightInput;
                InputManager.Instance.OnHeavyAttackPressed -= HandleHeavyPressed;
                InputManager.Instance.OnHeavyAttackReleased -= HandleHeavyInput;
                InputManager.Instance.OnSpecialPressed -= HandleSpecialInput;
            }
        }

        private void HandleLightInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            LightAttack();
        }

        private void HandleHeavyPressed()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            if (currentWeapon == null || currentWeapon.WeaponType != WeaponType.Bow) return;

            isDrawingBow = true;
            bowDrawTimer = 0f;
            if (gandivaBehavior != null) gandivaBehavior.BeginDraw();
            else if (vijayaBehavior != null) vijayaBehavior.BeginDraw();
            else if (characterAnimator != null) characterAnimator.SetDrawingBow(true, 0f);
        }

        private void HandleHeavyInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                isDrawingBow = false;
                gandivaBehavior?.CancelDraw();
                vijayaBehavior?.CancelDraw();
                characterAnimator?.SetDrawingBow(false, 0f);
                return;
            }

            if (currentWeapon != null && currentWeapon.WeaponType == WeaponType.Bow && isDrawingBow)
            {
                isDrawingBow = false;
                float charge = Mathf.Clamp01(bowDrawTimer / 1.0f);
                if (characterAnimator != null) characterAnimator.SetDrawingBow(false, 0f);

                if (queuedAstraOverride != null)
                {
                    gandivaBehavior?.CancelDraw();
                    vijayaBehavior?.CancelDraw();
                    HeavyAttack(Mathf.Max(0.4f, charge));
                    return;
                }

                if (gandivaBehavior != null)
                {
                    gandivaBehavior.ReleaseDraw();
                    PlayWeaponAudio(0.75f);
                    return;
                }

                if (vijayaBehavior != null)
                {
                    vijayaBehavior.ReleaseDraw();
                    PlayWeaponAudio(0.75f);
                    return;
                }

                HeavyAttack(charge);
                return;
            }

            HeavyAttack(1f);
        }

        private void HandleSpecialInput()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            SpecialAttack();
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindChildRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
