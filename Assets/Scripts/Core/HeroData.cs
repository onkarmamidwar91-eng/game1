using UnityEngine;

namespace Kurukshetra.Core
{
    /// <summary>
    /// ScriptableObject defining a playable hero's identity, visuals, and base stats.
    /// </summary>
    [CreateAssetMenu(fileName = "HeroData", menuName = "Kurukshetra/Hero Data")]
    public class HeroData : ScriptableObject
    {
        [SerializeField] private string heroId;
        [SerializeField] private string heroName;
        [SerializeField] private string role;
        [SerializeField] private Sprite portrait;
        [SerializeField] private GameObject characterPrefab;
        [SerializeField] private float moveSpeed = 6f;
        [SerializeField] private float sprintSpeed = 9f;
        [SerializeField] private int maxHealth = 100;
        [SerializeField] private string signatureWeaponName;
        [SerializeField] private string signatureAstraName;

        public string HeroId => heroId;
        public string HeroName => heroName;
        public string Role => role;
        public Sprite Portrait => portrait;
        public GameObject CharacterPrefab => characterPrefab;
        public float MoveSpeed => moveSpeed;
        public float SprintSpeed => sprintSpeed;
        public int MaxHealth => maxHealth;
        public string SignatureWeaponName => signatureWeaponName;
        public string SignatureAstraName => signatureAstraName;
    }
}
