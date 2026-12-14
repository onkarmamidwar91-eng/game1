namespace Kurukshetra.Combat
{
    /// <summary>
    /// Contract implemented by heroes, enemies, bosses, and test dummies that can receive damage.
    /// </summary>
    public interface IDamageable
    {
        /// <summary>
        /// Applies damage described by DamageInfo to the target.
        /// </summary>
        void TakeDamage(DamageInfo info);
    }
}
