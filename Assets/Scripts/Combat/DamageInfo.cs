using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Payload describing a single hit delivered to an IDamageable target.
    /// </summary>
    public struct DamageInfo
    {
        public int amount;
        public WeaponType weaponType;
        public GameObject source;
        public Vector3 knockback;
        public Vector3 hitPoint;
        public bool isHeavy;
        public bool breaksShield;
    }
}
