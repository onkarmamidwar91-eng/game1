using System;
using Kurukshetra.Core;
using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Karna's Vijaya bow mechanics: fast 0.9s draw (18-48 dmg) and piercing Surya Shot (up to 4 enemies, 70 dmg).
    /// </summary>
    public class VijayaBowBehavior : MonoBehaviour
    {
        [SerializeField] private ProjectileBase sunArrowPrefab;
        [SerializeField] private Transform fireOrigin;
        [SerializeField] private float maxDrawTime = 0.9f;
        [SerializeField] private int minDamage = 18;
        [SerializeField] private int maxDamage = 48;
        [SerializeField] private int suryaShotDamage = 70;
        [SerializeField] private int suryaShotMaxPierce = 4;
        [SerializeField] private float suryaStaminaCost = 25f;
        [SerializeField] private float suryaCooldown = 10f;

        private WeaponController weaponController;
        private CharacterAnimator characterAnimator;
        private bool isDrawing;
        private float drawTimer;
        private float nextSuryaTime;

        public bool IsDrawing => isDrawing;
        public float DrawNormalized => Mathf.Clamp01(drawTimer / Mathf.Max(0.05f, maxDrawTime));

        public event Action<int> OnSuryaShotFired;

        private void Awake()
        {
            weaponController = GetComponent<WeaponController>();
            characterAnimator = GetComponent<CharacterAnimator>();
        }

        private void Update()
        {
            if (isDrawing)
            {
                drawTimer = Mathf.Min(maxDrawTime, drawTimer + Time.deltaTime);
                if (characterAnimator != null)
                {
                    characterAnimator.SetDrawingBow(true, DrawNormalized);
                }
            }
        }

        /// <summary>
        /// Begins drawing Vijaya.
        /// </summary>
        public void BeginDraw()
        {
            isDrawing = true;
            drawTimer = 0f;
        }

        /// <summary>
        /// Cancels bow draw without firing.
        /// </summary>
        public void CancelDraw()
        {
            isDrawing = false;
            drawTimer = 0f;
            if (characterAnimator != null)
            {
                characterAnimator.SetDrawingBow(false, 0f);
            }
        }

        /// <summary>
        /// Fires a standard drawn SunArrow scaled between 18 and 48 damage.
        /// </summary>
        public void ReleaseDraw()
        {
            if (!isDrawing)
            {
                return;
            }

            isDrawing = false;
            float t = DrawNormalized;
            drawTimer = 0f;
            if (characterAnimator != null)
            {
                characterAnimator.SetDrawingBow(false, 0f);
                characterAnimator.PlayAttack(WeaponType.Bow, t >= 0.85f);
            }

            int dmg = Mathf.RoundToInt(Mathf.Lerp(minDamage, maxDamage, t));
            FireSunArrow(dmg, Mathf.Lerp(26f, 42f, t), 1, t >= 0.85f);
        }

        /// <summary>
        /// Fires Surya Shot piercing up to 4 targets for 70 damage (Special E).
        /// </summary>
        public void TriggerSuryaShot()
        {
            if (Time.time < nextSuryaTime)
            {
                return;
            }

            if (weaponController != null && !weaponController.TryConsumeStamina(suryaStaminaCost))
            {
                return;
            }

            nextSuryaTime = Time.time + suryaCooldown;
            FireSunArrow(suryaShotDamage, 46f, suryaShotMaxPierce, true);
            OnSuryaShotFired?.Invoke(suryaShotDamage);
        }

        private void FireSunArrow(int damage, float speed, int pierce, bool heavy)
        {
            GameObject prefabObj = sunArrowPrefab != null
                ? sunArrowPrefab.gameObject
                : (weaponController != null && weaponController.CurrentWeapon != null ? weaponController.CurrentWeapon.ProjectilePrefab : null);

            if (prefabObj == null)
            {
                return;
            }

            Transform resolvedOrigin = fireOrigin != null ? fireOrigin : (weaponController != null ? weaponController.FireOrigin : null);
            Vector3 pos = resolvedOrigin != null
                ? resolvedOrigin.position
                : transform.position + Vector3.up * 1.35f + transform.forward * 0.65f;
            Vector3 aimDir = weaponController != null ? weaponController.ResolveAimDirection(pos) : transform.forward;
            Vector3 flatAim = new Vector3(aimDir.x, 0f, aimDir.z);
            if (flatAim.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatAim.normalized);
            }

            if (characterAnimator != null)
            {
                characterAnimator.PlayAttack(WeaponType.Bow, heavy);
            }

            GameObject spawned = ProjectilePool.Instance != null
                ? ProjectilePool.Instance.Spawn(prefabObj, pos, Quaternion.LookRotation(aimDir))
                : Instantiate(prefabObj, pos, Quaternion.LookRotation(aimDir));
            ProjectileBase proj = spawned.GetComponent<ProjectileBase>();
            if (proj != null) proj.Launch(aimDir, gameObject, damage, speed, pierce, heavy);
        }
    }
}
