using Kurukshetra.Story;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Auto-bootstraps CoreSystems whenever Play Mode starts directly in a gameplay, duel, or story scene outside Boot.
    /// </summary>
    public static class CoreSystemsBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureCoreSystemsExist()
        {
            if (GameManager.Instance != null && InputManager.Instance != null && ProjectilePool.Instance != null)
            {
                return;
            }

            GameObject root = GameObject.Find("CoreSystems") ?? new GameObject("CoreSystems");
            if (GameManager.Instance == null) root.AddComponent<GameManager>();
            if (SceneLoader.Instance == null) root.AddComponent<SceneLoader>();
            if (DharmaManager.Instance == null) root.AddComponent<DharmaManager>();
            if (SaveSystem.Instance == null) root.AddComponent<SaveSystem>();
            if (AudioManager.Instance == null) root.AddComponent<AudioManager>();
            if (ProjectilePool.Instance == null) root.AddComponent<ProjectilePool>();
            if (InputManager.Instance == null) root.AddComponent<InputManager>();
            if (StoryManager.Instance == null) root.AddComponent<StoryManager>();

            Object.DontDestroyOnLoad(root);
        }
    }
}
