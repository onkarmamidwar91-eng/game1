using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Wraps the Unity Input System asset and exposes gameplay actions and events for keyboard, mouse, and gamepad.
    /// </summary>
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        [SerializeField] private InputActionAsset inputActions;

        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction jumpAction;
        private InputAction lightAttackAction;
        private InputAction heavyAttackAction;
        private InputAction astraAction;
        private InputAction specialAction;
        private InputAction sprintAction;
        private InputAction pauseAction;

        /// <summary>
        /// Current 2D movement input vector.
        /// </summary>
        public Vector2 MoveInput => moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// Current 2D camera look delta vector.
        /// </summary>
        public Vector2 LookInput => lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>
        /// True while Sprint is held.
        /// </summary>
        public bool IsSprintHeld => sprintAction != null && sprintAction.IsPressed();

        /// <summary>
        /// True while HeavyAttack / Aim / Block is held.
        /// </summary>
        public bool IsHeavyHeld => heavyAttackAction != null && heavyAttackAction.IsPressed();

        public event Action OnJumpPressed;
        public event Action OnLightAttackPressed;
        public event Action OnHeavyAttackPressed;
        public event Action OnHeavyAttackReleased;
        public event Action OnAstraPressed;
        public event Action OnSpecialPressed;
        public event Action OnPausePressed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializeActions();
        }

        private void OnEnable()
        {
            if (inputActions != null)
            {
                inputActions.Enable();
            }
        }

        private void OnDisable()
        {
            if (inputActions != null)
            {
                inputActions.Disable();
            }
        }

        private void OnDestroy()
        {
            UnbindCallbacks();
        }

        /// <summary>
        /// Assigns an InputActionAsset at runtime or from an Editor builder and rebinds actions.
        /// </summary>
        public void SetInputActionAsset(InputActionAsset asset)
        {
            UnbindCallbacks();
            inputActions = asset;
            InitializeActions();
            if (enabled && inputActions != null)
            {
                inputActions.Enable();
            }
        }

        private void InitializeActions()
        {
            if (inputActions == null)
            {
                inputActions = BuildRuntimeDefaultAsset();
            }

            InputActionMap gameplayMap = inputActions.FindActionMap("Gameplay", true);
            moveAction = gameplayMap.FindAction("Move", true);
            lookAction = gameplayMap.FindAction("Look", true);
            jumpAction = gameplayMap.FindAction("Jump", true);
            lightAttackAction = gameplayMap.FindAction("LightAttack", true);
            heavyAttackAction = gameplayMap.FindAction("HeavyAttack", true);
            astraAction = gameplayMap.FindAction("Astra", true);
            specialAction = gameplayMap.FindAction("Special", true);
            sprintAction = gameplayMap.FindAction("Sprint", true);
            pauseAction = gameplayMap.FindAction("Pause", true);

            BindCallbacks();
        }

        private void BindCallbacks()
        {
            if (jumpAction != null) jumpAction.performed += HandleJump;
            if (lightAttackAction != null) lightAttackAction.performed += HandleLightAttack;
            if (heavyAttackAction != null)
            {
                heavyAttackAction.started += HandleHeavyStarted;
                heavyAttackAction.canceled += HandleHeavyCanceled;
            }
            if (astraAction != null) astraAction.performed += HandleAstra;
            if (specialAction != null) specialAction.performed += HandleSpecial;
            if (pauseAction != null) pauseAction.performed += HandlePause;
        }

        private void UnbindCallbacks()
        {
            if (jumpAction != null) jumpAction.performed -= HandleJump;
            if (lightAttackAction != null) lightAttackAction.performed -= HandleLightAttack;
            if (heavyAttackAction != null)
            {
                heavyAttackAction.started -= HandleHeavyStarted;
                heavyAttackAction.canceled -= HandleHeavyCanceled;
            }
            if (astraAction != null) astraAction.performed -= HandleAstra;
            if (specialAction != null) specialAction.performed -= HandleSpecial;
            if (pauseAction != null) pauseAction.performed -= HandlePause;
        }

        private void HandleJump(InputAction.CallbackContext ctx) => OnJumpPressed?.Invoke();
        private void HandleLightAttack(InputAction.CallbackContext ctx) => OnLightAttackPressed?.Invoke();
        private void HandleHeavyStarted(InputAction.CallbackContext ctx) => OnHeavyAttackPressed?.Invoke();
        private void HandleHeavyCanceled(InputAction.CallbackContext ctx) => OnHeavyAttackReleased?.Invoke();
        private void HandleAstra(InputAction.CallbackContext ctx) => OnAstraPressed?.Invoke();
        private void HandleSpecial(InputAction.CallbackContext ctx) => OnSpecialPressed?.Invoke();
        private void HandlePause(InputAction.CallbackContext ctx) => OnPausePressed?.Invoke();

        private InputActionAsset BuildRuntimeDefaultAsset()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            var map = new InputActionMap("Gameplay");

            var move = map.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddBinding("<Gamepad>/leftStick");

            var look = map.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            look.AddBinding("<Mouse>/delta");
            look.AddBinding("<Gamepad>/rightStick");

            var jump = map.AddAction("Jump", InputActionType.Button);
            jump.AddBinding("<Keyboard>/space");
            jump.AddBinding("<Gamepad>/buttonSouth");

            var lightAttack = map.AddAction("LightAttack", InputActionType.Button);
            lightAttack.AddBinding("<Mouse>/leftButton");
            lightAttack.AddBinding("<Gamepad>/buttonWest");

            var heavyAttack = map.AddAction("HeavyAttack", InputActionType.Button);
            heavyAttack.AddBinding("<Mouse>/rightButton");
            heavyAttack.AddBinding("<Gamepad>/buttonNorth");

            var astra = map.AddAction("Astra", InputActionType.Button);
            astra.AddBinding("<Keyboard>/q");
            astra.AddBinding("<Gamepad>/leftShoulder");

            var special = map.AddAction("Special", InputActionType.Button);
            special.AddBinding("<Keyboard>/e");
            special.AddBinding("<Gamepad>/rightShoulder");

            var sprint = map.AddAction("Sprint", InputActionType.Button);
            sprint.AddBinding("<Keyboard>/leftShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            var pause = map.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            asset.AddActionMap(map);
            return asset;
        }
    }
}
