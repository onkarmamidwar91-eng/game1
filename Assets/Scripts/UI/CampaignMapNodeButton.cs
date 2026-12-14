using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Serialized button component on CampaignMap nodes that launches the configured scene/day.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class CampaignMapNodeButton : MonoBehaviour
    {
        [SerializeField] private string sceneName;
        [SerializeField] private int warDay = 1;
        [SerializeField] private bool kauravaPath;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            CampaignMapUI map = FindFirstObjectByType<CampaignMapUI>();
            if (map != null)
            {
                map.LaunchNode(sceneName, warDay, kauravaPath);
            }
        }
    }
}
