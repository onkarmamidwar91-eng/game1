using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Starts the scene's looping background music track on Start when AudioManager is active.
    /// </summary>
    public class SceneMusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip musicTrack;
        [SerializeField] private bool loop = true;

        private void Start()
        {
            if (musicTrack != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayMusic(musicTrack, loop);
            }
        }
    }
}
