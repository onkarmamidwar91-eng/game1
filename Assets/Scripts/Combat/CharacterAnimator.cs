using Kurukshetra.Core;
using Kurukshetra.Enemies;
using Kurukshetra.Player;
using UnityEngine;
using UnityEngine.AI;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Procedural full-body character animator for articulated hero, enemy, and boss FBX rigs
    /// (Pelvis, Leg_L, Leg_R, Torso, Head, Arm_L, Arm_R). Drives idle, walk/run, jump/dodge,
    /// bow draw, melee swings, Astra casts, enemy strikes, hit staggers, and death collapses.
    /// Automatically converts character-space (Right, Up, Forward) deltas into each limb's
    /// FBX local axis space so Blender Z-up roots (-90 X) and Y-up roots animate identically.
    /// </summary>
    public class CharacterAnimator : MonoBehaviour
    {
        private struct LimbRig
        {
            public Transform transform;
            public Quaternion restLocalRot;
            public Vector3 restLocalPos;
            public Vector3 axisRight;
            public Vector3 axisUp;
            public Vector3 axisForward;
        }

        [Header("Pose Tuning")]
        [SerializeField] private float blendSpeed = 16f;
        [SerializeField] private float strideFrequency = 7.2f;
        [SerializeField] private float walkLegAngle = 32f;
        [SerializeField] private float runLegAngle = 50f;
        [SerializeField] private float armSwingAngle = 28f;

        private LimbRig pelvis;
        private LimbRig legL;
        private LimbRig legR;
        private LimbRig torso;
        private LimbRig head;
        private LimbRig armL;
        private LimbRig armR;

        private CharacterController characterController;
        private ThirdPersonPlayerController playerController;
        private NavMeshAgent navAgent;
        private WeaponController weaponController;
        private AstraController astraController;
        private HeroHealth heroHealth;
        private EnemyHealth enemyHealth;

        private Vector3 lastWorldPos;
        private float smoothedSpeed;
        private float stridePhase;

        private bool isDrawingBow;
        private float bowDrawNormalized;
        private bool isAttacking;
        private float attackTimer;
        private float attackDuration = 0.36f;
        private WeaponType activeWeaponType = WeaponType.Sword;
        private bool attackIsHeavy;
        private int attackComboIndex;

        private bool isCastingAstra;
        private float astraCastTimer;
        private float hitFlashTimer;
        private bool isDead;
        private float deathProgress;

        private Vector3 pelvisTargetEuler;
        private Vector3 legLTargetEuler;
        private Vector3 legRTargetEuler;
        private Vector3 torsoTargetEuler;
        private Vector3 headTargetEuler;
        private Vector3 armLTargetEuler;
        private Vector3 armRTargetEuler;
        private Vector3 pelvisCharOffset;

        private void Awake()
        {
            ResolveHierarchy();
            characterController = GetComponent<CharacterController>();
            playerController = GetComponent<ThirdPersonPlayerController>();
            navAgent = GetComponent<NavMeshAgent>();
            weaponController = GetComponent<WeaponController>();
            astraController = GetComponent<AstraController>();
            heroHealth = GetComponent<HeroHealth>();
            enemyHealth = GetComponent<EnemyHealth>();
            lastWorldPos = transform.position;
        }

        private void Start()
        {
            if (weaponController != null)
            {
                weaponController.OnAttackTriggered += HandleWeaponAttackTriggered;
                if (weaponController.CurrentWeapon != null)
                {
                    activeWeaponType = weaponController.CurrentWeapon.WeaponType;
                }
            }

            if (astraController != null)
            {
                astraController.OnAstraCast += HandleAstraCast;
            }

            if (heroHealth != null)
            {
                heroHealth.OnDeath += PlayDeath;
            }

            if (enemyHealth != null)
            {
                enemyHealth.OnStaggered += HandleEnemyStaggered;
                enemyHealth.OnDefeated += HandleEnemyDefeated;
            }
        }

        private void OnDestroy()
        {
            if (weaponController != null)
            {
                weaponController.OnAttackTriggered -= HandleWeaponAttackTriggered;
            }

            if (astraController != null)
            {
                astraController.OnAstraCast -= HandleAstraCast;
            }

            if (heroHealth != null)
            {
                heroHealth.OnDeath -= PlayDeath;
            }

            if (enemyHealth != null)
            {
                enemyHealth.OnStaggered -= HandleEnemyStaggered;
                enemyHealth.OnDefeated -= HandleEnemyDefeated;
            }
        }

        /// <summary>
        /// Refreshes limb Transform references and local character-space rest axes.
        /// </summary>
        public void ResolveHierarchy()
        {
            pelvis = CaptureLimb(FindRecursive(transform, "Pelvis"));
            legL = CaptureLimb(FindRecursive(transform, "Leg_L"));
            legR = CaptureLimb(FindRecursive(transform, "Leg_R"));
            torso = CaptureLimb(FindRecursive(transform, "Torso"));
            head = CaptureLimb(FindRecursive(transform, "Head"));
            armL = CaptureLimb(FindRecursive(transform, "Arm_L"));
            armR = CaptureLimb(FindRecursive(transform, "Arm_R"));
        }

        private LimbRig CaptureLimb(Transform limb)
        {
            if (limb == null)
            {
                return default;
            }

            Transform p = limb.parent != null ? limb.parent : transform;
            return new LimbRig
            {
                transform = limb,
                restLocalRot = limb.localRotation,
                restLocalPos = limb.localPosition,
                axisRight = p.InverseTransformDirection(transform.right).normalized,
                axisUp = p.InverseTransformDirection(transform.up).normalized,
                axisForward = p.InverseTransformDirection(transform.forward).normalized,
            };
        }

        /// <summary>
        /// Starts a procedural weapon attack animation.
        /// </summary>
        public void PlayAttack(WeaponType type, bool isHeavy, int comboIndex = 0)
        {
            if (isDead) return;
            activeWeaponType = type;
            attackIsHeavy = isHeavy;
            attackComboIndex = comboIndex;
            isAttacking = true;
            attackTimer = 0f;
            attackDuration = type == WeaponType.Mace
                ? (isHeavy ? 0.56f : 0.42f)
                : (type == WeaponType.Bow ? 0.28f : (isHeavy ? 0.48f : 0.34f));
        }

        /// <summary>
        /// Updates continuous bow draw pose while aiming/holding heavy bow input.
        /// </summary>
        public void SetDrawingBow(bool drawing, float normalizedDraw)
        {
            isDrawingBow = drawing && !isDead;
            bowDrawNormalized = Mathf.Clamp01(normalizedDraw);
        }

        /// <summary>
        /// Triggers dramatic skyward Astra invocation animation.
        /// </summary>
        public void PlayAstraCast()
        {
            if (isDead) return;
            isCastingAstra = true;
            astraCastTimer = 0f;
        }

        /// <summary>
        /// Triggers brief stagger flinch on taking damage.
        /// </summary>
        public void PlayHit()
        {
            if (isDead) return;
            hitFlashTimer = 0.22f;
        }

        /// <summary>
        /// Collapses the rig smoothly to the ground upon death.
        /// </summary>
        public void PlayDeath()
        {
            isDead = true;
            isDrawingBow = false;
            isAttacking = false;
            isCastingAstra = false;
        }

        private void LateUpdate()
        {
            if (pelvis.transform == null && torso.transform == null)
            {
                ResolveHierarchy();
                if (pelvis.transform == null && torso.transform == null)
                {
                    lastWorldPos = transform.position;
                    return;
                }
            }

            float dt = Time.deltaTime;
            if (dt <= 0.0001f)
            {
                return;
            }

            UpdateTimers(dt);
            float speed = MeasureHorizontalSpeed(dt);
            smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, dt * 12f);

            if (weaponController != null && weaponController.CurrentWeapon != null)
            {
                activeWeaponType = weaponController.CurrentWeapon.WeaponType;
            }

            if (isDead)
            {
                EvaluateDeathPose(dt);
            }
            else
            {
                EvaluateLocomotionPose(dt);
                OverlayUpperBodyCombat();
                OverlayHitReaction();
            }

            ApplyTargets(dt);
            lastWorldPos = transform.position;
        }

        private void UpdateTimers(float dt)
        {
            if (isAttacking)
            {
                attackTimer += dt;
                if (attackTimer >= attackDuration)
                {
                    isAttacking = false;
                }
            }

            if (isCastingAstra)
            {
                astraCastTimer += dt;
                if (astraCastTimer >= 0.72f)
                {
                    isCastingAstra = false;
                }
            }

            if (hitFlashTimer > 0f)
            {
                hitFlashTimer = Mathf.Max(0f, hitFlashTimer - dt);
            }
        }

        private float MeasureHorizontalSpeed(float dt)
        {
            Vector3 v = Vector3.zero;
            if (characterController != null)
            {
                v = characterController.velocity;
            }
            else if (navAgent != null && navAgent.enabled)
            {
                v = navAgent.velocity;
            }
            else
            {
                v = (transform.position - lastWorldPos) / dt;
            }

            v.y = 0f;
            float mag = v.magnitude;
            if (mag < 0.08f)
            {
                Vector3 delta = (transform.position - lastWorldPos) / dt;
                delta.y = 0f;
                mag = delta.magnitude;
            }
            return mag;
        }

        private void EvaluateLocomotionPose(float dt)
        {
            float idleBreath = Mathf.Sin(Time.time * 2.2f);
            float moveNorm = Mathf.Clamp01(smoothedSpeed / 7.5f);
            bool airborne = characterController != null && !characterController.isGrounded;
            bool dodging = playerController != null && playerController.IsDodging;

            pelvisTargetEuler = Vector3.zero;
            pelvisCharOffset = new Vector3(0f, idleBreath * 0.014f, 0f);
            torsoTargetEuler = new Vector3(2f + idleBreath * 1.8f, 0f, 0f);
            headTargetEuler = new Vector3(-2f - idleBreath * 1.2f, 0f, 0f);

            if (activeWeaponType == WeaponType.Bow)
            {
                armLTargetEuler = new Vector3(-28f, 12f, 14f);
                armRTargetEuler = new Vector3(-16f, -8f, -10f);
            }
            else
            {
                armLTargetEuler = new Vector3(-10f, 0f, 8f);
                armRTargetEuler = new Vector3(-24f, 0f, -10f);
            }

            if (dodging)
            {
                pelvisTargetEuler = new Vector3(26f, 0f, 0f);
                torsoTargetEuler = new Vector3(28f, 0f, 0f);
                legLTargetEuler = new Vector3(-28f, 0f, 0f);
                legRTargetEuler = new Vector3(36f, 0f, 0f);
                armLTargetEuler = new Vector3(30f, 0f, 20f);
                armRTargetEuler = new Vector3(30f, 0f, -20f);
                return;
            }

            if (airborne)
            {
                legLTargetEuler = new Vector3(-34f, 0f, 0f);
                legRTargetEuler = new Vector3(24f, 0f, 0f);
                torsoTargetEuler = new Vector3(10f, 0f, 0f);
                armLTargetEuler = new Vector3(-55f, 0f, 24f);
                armRTargetEuler = new Vector3(-45f, 0f, -24f);
                return;
            }

            if (moveNorm > 0.04f)
            {
                float freq = strideFrequency * Mathf.Lerp(0.75f, 1.35f, moveNorm);
                stridePhase += dt * freq;
                float swing = Mathf.Sin(stridePhase);
                float legAmp = Mathf.Lerp(walkLegAngle, runLegAngle, Mathf.Clamp01((smoothedSpeed - 3.5f) / 5f)) * moveNorm;
                float armAmp = armSwingAngle * moveNorm;

                legLTargetEuler = new Vector3(-swing * legAmp, 0f, 0f);
                legRTargetEuler = new Vector3(swing * legAmp, 0f, 0f);

                armLTargetEuler = new Vector3(swing * armAmp - 12f, 0f, 8f);
                armRTargetEuler = new Vector3(-swing * armAmp - 16f, 0f, -8f);

                pelvisCharOffset = new Vector3(0f, Mathf.Abs(Mathf.Cos(stridePhase)) * 0.045f * moveNorm, 0f);
                pelvisTargetEuler = new Vector3(6f * moveNorm, -swing * 5f * moveNorm, 0f);
                torsoTargetEuler = new Vector3(10f * moveNorm, swing * 8f * moveNorm, 0f);
                headTargetEuler = new Vector3(-6f * moveNorm, -swing * 4f * moveNorm, 0f);
            }
            else
            {
                legLTargetEuler = Vector3.zero;
                legRTargetEuler = Vector3.zero;
            }
        }

        private void OverlayUpperBodyCombat()
        {
            if (isCastingAstra)
            {
                float p = Mathf.Clamp01(astraCastTimer / 0.72f);
                float raise = p < 0.65f ? Mathf.SmoothStep(0f, 1f, p / 0.65f) : Mathf.Lerp(1f, 0.2f, (p - 0.65f) / 0.35f);
                torsoTargetEuler = new Vector3(Mathf.Lerp(0f, -14f, raise), 0f, 0f);
                headTargetEuler = new Vector3(Mathf.Lerp(0f, -18f, raise), 0f, 0f);
                armLTargetEuler = Vector3.Lerp(armLTargetEuler, new Vector3(-135f, 0f, 28f), raise);
                armRTargetEuler = Vector3.Lerp(armRTargetEuler, new Vector3(-135f, 0f, -28f), raise);
                return;
            }

            if (isDrawingBow)
            {
                float pull = Mathf.Clamp01(bowDrawNormalized);
                float tremble = pull > 0.9f ? Mathf.Sin(Time.time * 42f) * 1.5f : 0f;
                torsoTargetEuler += new Vector3(0f, -34f, 0f);
                headTargetEuler += new Vector3(0f, 34f, 0f);
                armLTargetEuler = new Vector3(-88f + tremble, 18f, 4f);
                armRTargetEuler = new Vector3(-86f + tremble, -18f, Mathf.Lerp(10f, 38f, pull));
                return;
            }

            if (!isAttacking)
            {
                return;
            }

            float t = Mathf.Clamp01(attackTimer / Mathf.Max(0.05f, attackDuration));

            if (activeWeaponType == WeaponType.Bow)
            {
                float snap = Mathf.Sin(t * Mathf.PI);
                torsoTargetEuler += new Vector3(-4f * snap, -26f * snap, 0f);
                headTargetEuler += new Vector3(0f, 24f * snap, 0f);
                armLTargetEuler = new Vector3(-88f, 16f, 4f);
                armRTargetEuler = Vector3.Lerp(new Vector3(-86f, -18f, 36f), new Vector3(-42f, -20f, -24f), t);
                return;
            }

            if (activeWeaponType == WeaponType.Mace || attackIsHeavy)
            {
                if (t < 0.38f)
                {
                    float w = t / 0.38f;
                    torsoTargetEuler += new Vector3(-16f * w, -18f * w, 0f);
                    armRTargetEuler = Vector3.Lerp(armRTargetEuler, new Vector3(-152f, 0f, -12f), w);
                    armLTargetEuler = Vector3.Lerp(armLTargetEuler, new Vector3(-115f, -18f, 20f), w);
                }
                else
                {
                    float s = (t - 0.38f) / 0.62f;
                    float slam = Mathf.Sin(Mathf.Clamp01(s * 1.25f) * Mathf.PI * 0.5f);
                    torsoTargetEuler += new Vector3(26f * slam, 22f * slam, 0f);
                    armRTargetEuler = Vector3.Lerp(new Vector3(-152f, 0f, -12f), new Vector3(-12f, 22f, 14f), slam);
                    armLTargetEuler = Vector3.Lerp(new Vector3(-115f, -18f, 20f), new Vector3(-20f, 10f, 10f), slam);
                }
                return;
            }

            if (activeWeaponType == WeaponType.Spear)
            {
                float poke = Mathf.Sin(t * Mathf.PI);
                torsoTargetEuler += new Vector3(16f * poke, -18f * poke, 0f);
                armRTargetEuler = Vector3.Lerp(new Vector3(-45f, -12f, -16f), new Vector3(-94f, 6f, 6f), poke);
                armLTargetEuler = Vector3.Lerp(armLTargetEuler, new Vector3(-52f, 20f, 12f), poke);
                return;
            }

            bool backhand = (attackComboIndex % 2) == 1;
            float slash = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI);
            if (!backhand)
            {
                torsoTargetEuler += new Vector3(12f * slash, Mathf.Lerp(-28f, 34f, t), 0f);
                armRTargetEuler = Vector3.Lerp(new Vector3(-105f, -32f, -45f), new Vector3(-48f, 45f, 32f), t);
            }
            else
            {
                torsoTargetEuler += new Vector3(10f * slash, Mathf.Lerp(32f, -30f, t), 0f);
                armRTargetEuler = Vector3.Lerp(new Vector3(-55f, 42f, 28f), new Vector3(-102f, -36f, -42f), t);
            }
            armLTargetEuler = Vector3.Lerp(armLTargetEuler, new Vector3(-48f, 12f, 22f), slash);
        }

        private void OverlayHitReaction()
        {
            if (hitFlashTimer <= 0f)
            {
                return;
            }

            float k = hitFlashTimer / 0.22f;
            torsoTargetEuler += new Vector3(-22f * k, 0f, 0f);
            headTargetEuler += new Vector3(-16f * k, 0f, 0f);
        }

        private void EvaluateDeathPose(float dt)
        {
            deathProgress = Mathf.Min(1f, deathProgress + dt * 3.2f);
            float s = Mathf.SmoothStep(0f, 1f, deathProgress);
            pelvisCharOffset = new Vector3(0f, Mathf.Lerp(0f, -0.74f, s), Mathf.Lerp(0f, -0.2f, s));
            pelvisTargetEuler = new Vector3(Mathf.Lerp(0f, -86f, s), 0f, 0f);
            legLTargetEuler = new Vector3(Mathf.Lerp(0f, 14f, s), 0f, 12f * s);
            legRTargetEuler = new Vector3(Mathf.Lerp(0f, -10f, s), 0f, -12f * s);
            torsoTargetEuler = Vector3.zero;
            headTargetEuler = new Vector3(18f * s, 0f, 0f);
            armLTargetEuler = new Vector3(-25f * s, 0f, 42f * s);
            armRTargetEuler = new Vector3(-25f * s, 0f, -42f * s);
        }

        private void ApplyTargets(float dt)
        {
            float lerpFactor = Mathf.Clamp01(dt * blendSpeed);

            if (pelvis.transform != null)
            {
                Vector3 localDelta = pelvis.axisRight * pelvisCharOffset.x + pelvis.axisUp * pelvisCharOffset.y + pelvis.axisForward * pelvisCharOffset.z;
                pelvis.transform.localPosition = Vector3.Lerp(pelvis.transform.localPosition, pelvis.restLocalPos + localDelta, lerpFactor);
                pelvis.transform.localRotation = Quaternion.Slerp(pelvis.transform.localRotation, ComposeDelta(pelvis, pelvisTargetEuler), lerpFactor);
            }

            ApplyLimbRotation(legL, legLTargetEuler, lerpFactor);
            ApplyLimbRotation(legR, legRTargetEuler, lerpFactor);
            ApplyLimbRotation(torso, torsoTargetEuler, lerpFactor);
            ApplyLimbRotation(head, headTargetEuler, lerpFactor);
            ApplyLimbRotation(armL, armLTargetEuler, lerpFactor);
            ApplyLimbRotation(armR, armRTargetEuler, lerpFactor);
        }

        private static void ApplyLimbRotation(LimbRig rig, Vector3 euler, float lerpFactor)
        {
            if (rig.transform == null) return;
            rig.transform.localRotation = Quaternion.Slerp(rig.transform.localRotation, ComposeDelta(rig, euler), lerpFactor);
        }

        private static Quaternion ComposeDelta(LimbRig rig, Vector3 euler)
        {
            Quaternion delta = Quaternion.AngleAxis(euler.y, rig.axisUp)
                * Quaternion.AngleAxis(euler.x, rig.axisRight)
                * Quaternion.AngleAxis(euler.z, rig.axisForward);
            return rig.restLocalRot * delta;
        }

        private void HandleWeaponAttackTriggered(WeaponData weapon, bool isHeavy)
        {
            WeaponType t = weapon != null ? weapon.WeaponType : activeWeaponType;
            int step = weaponController != null ? weaponController.CurrentComboStep : 0;
            PlayAttack(t, isHeavy, step);
        }

        private void HandleAstraCast(AstraData astra)
        {
            PlayAstraCast();
        }

        private void HandleEnemyStaggered(DamageInfo info)
        {
            PlayHit();
        }

        private void HandleEnemyDefeated(EnemyHealth _)
        {
            PlayDeath();
        }

        private static Transform FindRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindRecursive(root.GetChild(i), targetName);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
