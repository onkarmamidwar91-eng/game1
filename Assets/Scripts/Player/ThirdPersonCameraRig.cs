using Kurukshetra.Combat;
using Kurukshetra.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Kurukshetra.Player
{
    /// <summary>
    /// Smooth third-person orbit camera with spherecast wall collision handling and nearest-enemy lock-on.
    /// </summary>
    public class ThirdPersonCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 pivotOffset = new Vector3(0f, 1.5f, 0f);
        [SerializeField] private float distance = 5.2f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 65f;
        [SerializeField] private float sensitivity = 0.18f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private LayerMask collisionLayers = ~0;
        [SerializeField] private float lockOnRange = 22f;

        private float yaw;
        private float pitch = 16f;
        private Transform lockOnTarget;
        private HitFeedback targetHitFeedback;
        private float shakeIntensity;

        public Transform LockOnTarget => lockOnTarget;

        private void OnEnable()
        {
            BindTargetFeedback();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPauseChanged += HandlePauseChanged;
            }
        }

        private void OnDisable()
        {
            UnbindTargetFeedback();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnPauseChanged -= HandlePauseChanged;
            }

            SetCursorLocked(false);
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                SetCursorLocked(false);
                return;
            }

            if ((Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
                (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame))
            {
                ToggleLockOn();
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi && Cursor.lockState != CursorLockMode.Locked)
                {
                    SetCursorLocked(true);
                }
            }

            if (shakeIntensity > 0f)
            {
                shakeIntensity = Mathf.Max(0f, shakeIntensity - Time.unscaledDeltaTime * 1.8f);
            }
        }

        /// <summary>
        /// Assigns the follow target transform.
        /// </summary>
        public void SetTarget(Transform followTarget)
        {
            UnbindTargetFeedback();
            target = followTarget;
            if (target != null)
            {
                yaw = target.eulerAngles.y;
            }
            BindTargetFeedback();
        }

        private void BindTargetFeedback()
        {
            if (target == null) return;
            targetHitFeedback = target.GetComponent<HitFeedback>();
            if (targetHitFeedback != null)
            {
                targetHitFeedback.OnCameraShakeRequested += TriggerShake;
            }
        }

        private void UnbindTargetFeedback()
        {
            if (targetHitFeedback != null)
            {
                targetHitFeedback.OnCameraShakeRequested -= TriggerShake;
                targetHitFeedback = null;
            }
        }

        private void TriggerShake(float intensity)
        {
            shakeIntensity = Mathf.Max(shakeIntensity, Mathf.Clamp(intensity, 0f, 0.8f));
        }

        private void HandlePauseChanged(bool paused)
        {
            SetCursorLocked(!paused);
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        /// <summary>
        /// Toggles lock-on to the nearest object tagged Enemy or Boss within range.
        /// </summary>
        public void ToggleLockOn()
        {
            if (lockOnTarget != null)
            {
                lockOnTarget = null;
                return;
            }

            if (target == null)
            {
                return;
            }

            Collider[] hits = Physics.OverlapSphere(target.position, lockOnRange);
            float bestDist = float.MaxValue;
            Transform best = null;
            for (int i = 0; i < hits.Length; i++)
            {
                if (!hits[i].CompareTag("Enemy") && !hits[i].CompareTag("Boss"))
                {
                    continue;
                }

                float d = Vector3.Distance(target.position, hits[i].transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = hits[i].transform;
                }
            }

            lockOnTarget = best;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            if (lockOnTarget != null)
            {
                Vector3 dir = lockOnTarget.position - target.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    float desiredYaw = Quaternion.LookRotation(dir).eulerAngles.y;
                    yaw = Mathf.LerpAngle(yaw, desiredYaw, 8f * Time.deltaTime);
                }
            }
            else if (InputManager.Instance != null)
            {
                bool allowMouse = Cursor.lockState == CursorLockMode.Locked || (Gamepad.current != null && Gamepad.current.rightStick.ReadValue().sqrMagnitude > 0.01f);
                if (allowMouse)
                {
                    Vector2 look = InputManager.Instance.LookInput;
                    yaw += look.x * sensitivity;
                    pitch = Mathf.Clamp(pitch - look.y * sensitivity, minPitch, maxPitch);
                }
            }

            Vector3 pivot = target.position + pivotOffset;
            if (shakeIntensity > 0.001f)
            {
                pivot += Random.insideUnitSphere * (shakeIntensity * 0.25f);
            }
            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredOffset = rot * (Vector3.back * distance);

            float actualDist = distance;
            if (Physics.SphereCast(pivot, collisionRadius, desiredOffset.normalized, out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(target))
                {
                    actualDist = Mathf.Max(0.8f, hit.distance - 0.1f);
                }
            }

            transform.position = pivot + desiredOffset.normalized * actualDist;
            transform.LookAt(pivot);
        }
    }
}
