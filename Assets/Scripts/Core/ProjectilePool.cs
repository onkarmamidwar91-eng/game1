using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// Lightweight per-prefab GameObject pool to eliminate Instantiate/Destroy spikes for projectiles and VFX.
    /// </summary>
    public class ProjectilePool : MonoBehaviour
    {
        public static ProjectilePool Instance { get; private set; }

        [SerializeField] private int defaultPrewarmCount = 12;

        private readonly Dictionary<int, Queue<GameObject>> pools = new Dictionary<int, Queue<GameObject>>();
        private readonly Dictionary<int, int> instanceToPrefabKey = new Dictionary<int, int>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        /// <summary>
        /// Pre-populates pool instances for a given prefab.
        /// </summary>
        public void Prewarm(GameObject prefab, int count = -1)
        {
            if (prefab == null) return;
            int total = count > 0 ? count : defaultPrewarmCount;
            int key = prefab.GetInstanceID();
            if (!pools.ContainsKey(key)) pools[key] = new Queue<GameObject>();

            for (int i = 0; i < total; i++)
            {
                GameObject obj = Instantiate(prefab, transform);
                obj.SetActive(false);
                instanceToPrefabKey[obj.GetInstanceID()] = key;
                pools[key].Enqueue(obj);
            }
        }

        /// <summary>
        /// Acquires an inactive instance from the pool (or instantiates one) at the requested pose.
        /// </summary>
        public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;
            int key = prefab.GetInstanceID();
            if (!pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                pools[key] = queue;
            }

            GameObject obj = null;
            while (queue.Count > 0 && obj == null)
            {
                obj = queue.Dequeue();
            }

            if (obj == null)
            {
                obj = Instantiate(prefab);
                instanceToPrefabKey[obj.GetInstanceID()] = key;
            }

            obj.transform.SetPositionAndRotation(position, rotation);
            obj.SetActive(true);
            return obj;
        }

        /// <summary>
        /// Returns an instance back to its pool (or destroys it if untracked).
        /// </summary>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;
            int id = instance.GetInstanceID();
            if (instanceToPrefabKey.TryGetValue(id, out int key) && pools.TryGetValue(key, out Queue<GameObject> queue))
            {
                instance.SetActive(false);
                instance.transform.SetParent(transform, false);
                queue.Enqueue(instance);
            }
            else
            {
                Destroy(instance);
            }
        }
    }
}
