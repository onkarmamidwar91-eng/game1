using System;

namespace Kurukshetra.Story
{
    /// <summary>
    /// A player dialogue option with a Dharma modifier, optional story flag, and next node link.
    /// </summary>
    [Serializable]
    public class DialogueChoiceData
    {
        public string choiceText;
        public float dharmaDelta;
        public string flagToSet;
        public bool flagValue = true;
        public string nextNodeId;
    }
}
