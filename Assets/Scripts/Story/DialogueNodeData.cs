using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Story
{
    /// <summary>
    /// A single line of story dialogue or narration with optional voice clip and branching choices.
    /// </summary>
    [Serializable]
    public class DialogueNodeData
    {
        public string nodeId;
        public string speakerName;
        [TextArea(2, 5)] public string lineText;
        public AudioClip voiceClip;
        public string nextNodeId;
        public List<DialogueChoiceData> choices = new List<DialogueChoiceData>();
    }
}
