using UnityEngine;

namespace Kurukshetra.Story
{
    /// <summary>
    /// ScriptableObject describing a campaign chapter, playable hero, target scene, and narration.
    /// </summary>
    [CreateAssetMenu(fileName = "ChapterData", menuName = "Kurukshetra/Chapter Data")]
    public class ChapterData : ScriptableObject
    {
        [SerializeField] private int chapterNumber = 1;
        [SerializeField] private string chapterTitle;
        [SerializeField] private string sceneName;
        [SerializeField] private string defaultHeroId = "Arjuna";
        [SerializeField] [TextArea(2, 4)] private string objectiveSummary;
        [SerializeField] [TextArea(2, 4)] private string sanjayaIntroLine;
        [SerializeField] private bool isStoryOnly;
        [SerializeField] private DialogueData openingDialogue;

        public int ChapterNumber => chapterNumber;
        public string ChapterTitle => chapterTitle;
        public string SceneName => sceneName;
        public string DefaultHeroId => defaultHeroId;
        public string ObjectiveSummary => objectiveSummary;
        public string SanjayaIntroLine => sanjayaIntroLine;
        public bool IsStoryOnly => isStoryOnly;
        public DialogueData OpeningDialogue => openingDialogue;
    }
}
