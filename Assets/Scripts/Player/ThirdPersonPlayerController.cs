using Kurukshetra.Combat;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Player
{
    /// <summary>
    /// Third-person CharacterController driving movement, sprint, jump, and dodge via InputManager.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThirdPersonPlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float sprintSpeed = 9f;
        [SerializeField] private float jumpHeight = 1.6f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float turnSmoothSpeed = 12f;
        [SerializeField] private float dodgeImpulse = 9f;
        [SerializeField] private float dodgeDuration = 0.28f;
        [SerializeField] private float dodgeCooldown = 0.85f;
        [SerializeField] private Transform cameraTransform;

        private CharacterController controller;
        private KhadgaWeaponBehavior khadgaBehavior;
        private Vector3 verticalVelocity;
        private float dodgeTimer;
        private float nextDodgeTime;
        private Vector3 dodgeDirection;

        public bool IsDodging => dodgeTimer > 0f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            khadgaBehavior = GetComponent<KhadgaWeaponBehavior>();
            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }
        }

        private void Start()
        {
            if (GameSession.SelectedHero != null)
            {
                ApplyHeroStats(GameSession.SelectedHero);
            }

            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnJumpPressed += HandleJumpOrDodge;
            }
        }

        private void OnDestroy()
        {
            if (InputManager.Instance != null)
            {
                InputManager.Instance.OnJumpPressed -= HandleJumpOrDodge;
            }
        }

        /// <summary>
        /// Applies movement speeds and health from a HeroData ScriptableObject.
        /// </summary>
        public void ApplyHeroStats(HeroData hero)
        {
            if (hero == null)
            {
                return;
            }

            moveSpeed = hero.MoveSpeed;
            sprintSpeed = hero.SprintSpeed;
            HeroHealth health = GetComponent<HeroHealth>();
            if (health != null)
            {
                int bonusHp = SaveSystem.Instance != null ? SaveSystem.Instance.CurrentData.unlockedGitaBuffs.Count * 10 : 0;
                health.ConfigureMaxHealth(hero.MaxHealth + bonusHp, true);
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (transform.position.y < -2f)
            {
                controller.enabled = false;
                transform.position = new Vector3(transform.position.x, 0.5f, transform.position.z);
                verticalVelocity = Vector3.zero;
                controller.enabled = true;
            }

            if (cameraTransform == null && Camera.main != null)
            {
                cameraTransform = Camera.main.transform;
            }

            if (dodgeTimer > 0f)
            {
                dodgeTimer -= dt;
                controller.Move((dodgeDirection * dodgeImpulse + verticalVelocity) * dt);
                ApplyGravity(dt);
                return;
            }

            Vector2 move = InputManager.Instance != null ? InputManager.Instance.MoveInput : Vector2.zero;
            bool sprinting = InputManager.Instance != null && InputManager.Instance.IsSprintHeld;
            float targetSpeed = sprinting ? sprintSpeed : moveSpeed;

            Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            Vector3 moveDir = forward * move.y + right * move.x;
            if (moveDir.sqrMagnitude > 0.01f)
            {
                moveDir.Normalize();
                Quaternion targetRot = Quaternion.LookRotation(moveDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnSmoothSpeed * dt);
            }

            ApplyGravity(dt);
            Vector3 motion = moveDir * targetSpeed + verticalVelocity;
            controller.Move(motion * dt);
        }

        private void ApplyGravity(float dt)
        {
            if (controller.isGrounded && verticalVelocity.y < 0f)
            {
                verticalVelocity.y = -2f;
            }

            verticalVelocity.y += gravity * dt;
        }

        private void HandleJumpOrDodge()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                return;
            }

            Vector2 move = InputManager.Instance != null ? InputManager.Instance.MoveInput : Vector2.zero;
            bool sprinting = InputManager.Instance != null && InputManager.Instance.IsSprintHeld;

            // Directional sprint+space or double-movement triggers quick dodge roll
            if (sprinting && move.sqrMagnitude > 0.1f && Time.time >= nextDodgeTime)
            {
                nextDodgeTime = Time.time + dodgeCooldown;
                dodgeTimer = dodgeDuration;
                Vector3 fwd = cameraTransform != null ? cameraTransform.forward : transform.forward;
                Vector3 right = cameraTransform != null ? cameraTransform.right : transform.right;
                fwd.y = 0f;
                right.y = 0f;
                dodgeDirection = (fwd.normalized * move.y + right.normalized * move.x).normalized;
                if (khadgaBehavior != null)
                {
                    khadgaBehavior.CancelForDodge(false);
                }

                return;
            }

            if (controller.isGrounded)
            {
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }
    }
}
