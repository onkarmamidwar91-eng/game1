using Kurukshetra.Combat;
using Kurukshetra.Core;
using Kurukshetra.Enemies;
using Kurukshetra.UI;
using UnityEngine;

namespace Kurukshetra.Player
{
    /// <summary>
    /// Replaces the default scene hero with GameSession.SelectedHero's prefab at runtime when the player selected another hero.
    /// </summary>
    public class CombatHeroSpawner : MonoBehaviour
    {
        [SerializeField] private string defaultHeroId = "Arjuna";
        [SerializeField] private GameObject currentHero;
        [SerializeField] private BattleHUD battleHud;
        [SerializeField] private WaveSpawner waveSpawner;

        private void Awake()
        {
            HeroData chosen = GameSession.SelectedHero;
            if (chosen == null || chosen.CharacterPrefab == null || chosen.HeroId == defaultHeroId)
            {
                return;
            }

            Vector3 pos = currentHero != null ? currentHero.transform.position : transform.position;
            Quaternion rot = currentHero != null ? currentHero.transform.rotation : transform.rotation;
            if (currentHero != null)
            {
                Destroy(currentHero);
            }

            GameObject spawned = Instantiate(chosen.CharacterPrefab, pos, rot);
            spawned.name = "HeroPlayer";
            spawned.tag = "Player";
            currentHero = spawned;

            if (Camera.main != null)
            {
                var rig = Camera.main.GetComponent<ThirdPersonCameraRig>();
                if (rig != null)
                {
                    rig.SetTarget(spawned.transform);
                }
            }

            if (battleHud != null)
            {
                battleHud.Bind(
                    spawned.GetComponent<HeroHealth>(),
                    spawned.GetComponent<AstraController>(),
                    waveSpawner);
            }
        }
    }
}
