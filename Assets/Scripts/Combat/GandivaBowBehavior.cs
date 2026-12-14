using System;
using System.Collections;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Arjuna's Gandiva bow mechanics: draw scaling (0 to 1.2s, 20-60 dmg), saffron full-draw glow, and Rapid Volley special.
    /// </summary>
    public class GandivaBowBehavior : MonoBehaviour
    {
        [SerializeField] private ProjectileBase arrowPrefab;
        [SerializeField] private Transform fireOrigin;
        [SerializeField] private float maxDrawTime = 1.2f;
        [SerializeField] private int minDamage = 20;
        [SerializeField] private int maxDamage = 60;
        [SerializeField] private float minSpeed = 24f;
        [SerializeField] private float maxSpeed = 44f;
        [SerializeField] private int volleyCount = 5;
        [SerializeField] private float volleyDuration = 1f;
        [SerializeField] private float volleySpreadDegrees = 6f;
        [SerializeField] private float volleyStaminaCost = 15f;
        [SerializeField] private float volleyCooldown = 8f;

        private WeaponController weaponController;
        private CharacterAnimator characterAnimator;
        private bool isDrawing;
        private float drawTimer;
        private bool isFullDraw;
        private float nextVolleyTime;

        public bool IsDrawing => isDrawing;
        public bool IsFullDraw => isFullDraw;
        public float DrawNormalized => Mathf.Clamp01(drawTimer / Mathf.Max(0.05f, maxDrawTime));

        public event Action<float, bool> OnDrawUpdated;
        public event Action<int> OnArrowReleased;

        private void Awake()
        {
            weaponController = GetComponent<WeaponController>();
            characterAnimator = GetComponent<CharacterAnimator>();
        }

        private void Update()
        {
            if (!isDrawing)
            {
                return;
            }

            drawTimer = Mathf.Min(maxDrawTime, drawTimer + Time.deltaTime);
            isFullDraw = drawTimer >= maxDrawTime;
            OnDrawUpdated?.Invoke(DrawNormalized, isFullDraw);
            if (characterAnimator != null)
            {
                characterAnimator.SetDrawingBow(true, DrawNormalized);
            }
        }

        /// <summary>
        /// Starts drawing the bowstring.
        /// </summary>
        public void BeginDraw()
        {
            isDrawing = true;
            drawTimer = 0f;
            isFullDraw = false;
        }

        /// <summary>
        /// Cancels bow draw without firing.
        /// </summary>
        public void CancelDraw()
        {
            isDrawing = false;
            isFullDraw = false;
            drawTimer = 0f;
            if (characterAnimator != null)
            {
                characterAnimator.SetDrawingBow(false, 0f);
            }
            OnDrawUpdated?.Invoke(0f, false);
        }

        /// <summary>
        /// Releases a charged arrow with damage and speed scaled by draw duration.
        /// </summary>
        public void ReleaseDraw()
        {
            if (!isDrawing)
            {
                return;
            }

            isDrawing = false;
            if (characterAnimator != null)
            {
                characterAnimator.SetDrawingBow(false, 0f);
                characterAnimator.PlayAttack(WeaponType.Bow, isFullDraw);
            }
            float t = DrawNormalized;
            int dmg = Mathf.RoundToInt(Mathf.Lerp(minDamage, maxDamage, t));
            float spd = Mathf.Lerp(minSpeed, maxSpeed, t);
            FireSingle(dmg, spd, 0f, isFullDraw);

            isFullDraw = false;
            drawTimer = 0f;
            OnDrawUpdated?.Invoke(0f, false);
        }

        /// <summary>
        /// Fires 5 arrows over 1 second in a tight spread (Special E).
        /// </summary>
        public void TriggerRapidVolley()
        {
            if (Time.time < nextVolleyTime)
            {
                return;
            }

            if (weaponController != null && !weaponController.TryConsumeStamina(volleyStaminaCost))
            {
                return;
            }

            nextVolleyTime = Time.time + volleyCooldown;
            StartCoroutine(RapidVolleyRoutine());
        }

        private IEnumerator RapidVolleyRoutine()
        {
            float interval = volleyDuration / Mathf.Max(1, volleyCount);
            for (int i = 0; i < volleyCount; i++)
            {
                float yaw = Mathf.Lerp(-volleySpreadDegrees, volleySpreadDegrees, volleyCount > 1 ? (float)i / (volleyCount - 1) : 0.5f);
                FireSingle(minDamage, minSpeed * 1.1f, yaw, false);
                yield return new WaitForSeconds(interval);
            }
        }

        private void FireSingle(int damage, float speed, float yawOffset, bool heavy)
        {
            GameObject prefabObj = arrowPrefab != null
                ? arrowPrefab.gameObject
                : (weaponController != null && weaponController.CurrentWeapon != null ? weaponController.CurrentWeapon.ProjectilePrefab : null);

            if (prefabObj == null)
            {
                return;
            }

            Transform resolvedOrigin = fireOrigin != null ? fireOrigin : (weaponController != null ? weaponController.FireOrigin : null);
            Vector3 pos = resolvedOrigin != null
                ? resolvedOrigin.position
                : transform.position + Vector3.up * 1.35f + transform.forward * 0.65f;
            Vector3 aimBase = weaponController != null ? weaponController.ResolveAimDirection(pos) : transform.forward;
            Vector3 dir = Quaternion.Euler(0f, yawOffset, 0f) * aimBase;

            Vector3 flatAim = new Vector3(aimBase.x, 0f, aimBase.z);
            if (flatAim.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatAim.normalized);
            }

            if (characterAnimator != null)
            {
                characterAnimator.PlayAttack(WeaponType.Bow, heavy);
            }

            GameObject spawned = ProjectilePool.Instance != null
                ? ProjectilePool.Instance.Spawn(prefabObj, pos, Quaternion.LookRotation(dir))
                : Instantiate(prefabObj, pos, Quaternion.LookRotation(dir));
            ProjectileBase proj = spawned.GetComponent<ProjectileBase>();
            if (proj != null) proj.Launch(dir, gameObject, damage, speed, 1, heavy);
            OnArrowReleased?.Invoke(damage);
        }
    }
}
