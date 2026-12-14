using UnityEngine;

namespace Kurukshetra.Combat
{
    /// <summary>
    /// Base class for divine Astra effect implementations invoked by AstraController.
    /// </summary>
    public abstract class AstraEffectBase : MonoBehaviour
    {
        /// <summary>
        /// Executes the Astra's combat effect from casterOrigin along aimDirection.
        /// </summary>
        public abstract void Execute(AstraData data, GameObject caster, Vector3 casterOrigin, Vector3 aimDirection);
    }
}
