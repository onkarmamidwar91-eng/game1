using Kurukshetra.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Serialized button component on the Test Weapon Range HUD to equip a WeaponData at runtime.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class WeaponSwapButton : MonoBehaviour
    {
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private WeaponData weaponData;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            if (weaponController != null && weaponData != null)
            {
                weaponController.Equip(weaponData);
            }
        }
    }
}
