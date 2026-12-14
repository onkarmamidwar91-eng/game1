using System.Collections.Generic;
using UnityEngine;

namespace Kurukshetra.Story
{
    /// <summary>
    /// ScriptableObject holding a sequence of DialogueNodeData entries for a story conversation.
    /// </summary>
    [CreateAssetMenu(fileName = "DialogueData", menuName = "Kurukshetra/Dialogue Data")]
    public class DialogueData : ScriptableObject
    {
        [SerializeField] private string conversationId;
        [SerializeField] private List<DialogueNodeData> nodes = new List<DialogueNodeData>();

        public string ConversationId => conversationId;
        public IReadOnlyList<DialogueNodeData> Nodes => nodes;

        /// <summary>
        /// Finds a node by its string identifier, returning null if missing.
        /// </summary>
        public DialogueNodeData GetNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId))
            {
                return null;
            }

            for (int i = 0; i < nodes.Count; i++)
            {
                if (nodes[i].nodeId == nodeId)
                {
                    return nodes[i];
                }
            }

            return null;
        }
    }
}
