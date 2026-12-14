using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// ScriptableObject storing base stats, socket, VFX, and SFX for a weapon.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponData", menuName = "Kurukshetra/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [SerializeField] private string weaponName;
        [SerializeField] private WeaponType weaponType;
        [SerializeField] private GameObject weaponPrefab;
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private int lightDamage = 20;
        [SerializeField] private int heavyDamage = 45;
        [SerializeField] private float attackSpeed = 1f;
        [SerializeField] private float range = 2f;
        [SerializeField] private float staminaCost = 15f;
        [SerializeField] private float hitStun = 0.25f;
        [SerializeField] private float knockbackForce = 4f;
        [SerializeField] private float specialCooldown = 8f;
        [SerializeField] private float specialStaminaCost = 20f;
        [SerializeField] private GameObject hitVfxPrefab;
        [SerializeField] private AudioClip hitSfx;
        [SerializeField] private RuntimeAnimatorController animationSet;
        [SerializeField] private WeaponSocket socket = WeaponSocket.RightHand;

        public string WeaponName => weaponName;
        public WeaponType WeaponType => weaponType;
        public GameObject WeaponPrefab => weaponPrefab;
        public GameObject ProjectilePrefab => projectilePrefab;
        public int LightDamage => lightDamage;
        public int HeavyDamage => heavyDamage;
        public float AttackSpeed => attackSpeed;
        public float Range => range;
        public float StaminaCost => staminaCost;
        public float HitStun => hitStun;
        public float KnockbackForce => knockbackForce;
        public float SpecialCooldown => specialCooldown;
        public float SpecialStaminaCost => specialStaminaCost;
        public GameObject HitVfxPrefab => hitVfxPrefab;
        public AudioClip HitSfx => hitSfx;
        public RuntimeAnimatorController AnimationSet => animationSet;
        public WeaponSocket Socket => socket;
    }
}
