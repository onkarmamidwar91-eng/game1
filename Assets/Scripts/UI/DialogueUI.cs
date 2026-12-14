using System;
using System.Collections;
using System.Collections.Generic;
using Kurukshetra.Core;
using Kurukshetra.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Kurukshetra.UI
{
    /// <summary>
    /// Typewriter DialogueUI supporting voice clips, skip, branching moral choices, Dharma shifts, and StoryManager flags.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [SerializeField] private Text speakerText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button continueButton;
        [SerializeField] private Transform choiceContainer;
        [SerializeField] private float charsPerSecond = 45f;
        [SerializeField] private DialogueData defaultConversation;
        [SerializeField] private Sprite choiceButtonSprite;
        [SerializeField] private Font choiceFont;

        private readonly List<Button> spawnedChoiceButtons = new List<Button>();
        private DialogueData activeDialogue;
        private DialogueNodeData currentNode;
        private Coroutine typingRoutine;
        private bool isTyping;

        public event Action<DialogueData> OnConversationCompleted;
        public event Action<DialogueNodeData> OnNodeDisplayed;

        private void Start()
        {
            if (defaultConversation != null)
            {
                StartConversation(defaultConversation);
            }
        }

        /// <summary>
        /// Begins playing a DialogueData ScriptableObject from its first node.
        /// </summary>
        public void StartConversation(DialogueData data)
        {
            activeDialogue = data;
            if (activeDialogue == null || activeDialogue.Nodes.Count == 0)
            {
                OnConversationCompleted?.Invoke(data);
                return;
            }

            DisplayNode(activeDialogue.Nodes[0]);
        }

        /// <summary>
        /// Completes typewriter text immediately if still typing, or advances to the next node if no choices block it.
        /// </summary>
        public void AdvanceOrSkip()
        {
            if (currentNode == null) return;

            if (isTyping)
            {
                if (typingRoutine != null) StopCoroutine(typingRoutine);
                isTyping = false;
                if (bodyText != null) bodyText.text = currentNode.lineText;
                PopulateChoices();
                return;
            }

            if (currentNode.choices != null && currentNode.choices.Count > 0)
            {
                return;
            }

            GoToNode(currentNode.nextNodeId);
        }

        private void DisplayNode(DialogueNodeData node)
        {
            ClearChoices();
            currentNode = node;
            if (currentNode == null)
            {
                OnConversationCompleted?.Invoke(activeDialogue);
                return;
            }

            if (speakerText != null) speakerText.text = currentNode.speakerName;
            if (currentNode.voiceClip != null && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayVoice(currentNode.voiceClip);
            }

            OnNodeDisplayed?.Invoke(currentNode);

            if (typingRoutine != null) StopCoroutine(typingRoutine);
            typingRoutine = StartCoroutine(TypeLineRoutine(currentNode.lineText));
        }

        private IEnumerator TypeLineRoutine(string fullText)
        {
            isTyping = true;
            if (bodyText != null) bodyText.text = string.Empty;

            float delay = 1f / Mathf.Max(5f, charsPerSecond);
            for (int i = 0; i < fullText.Length; i++)
            {
                if (bodyText != null) bodyText.text += fullText[i];
                yield return new WaitForSeconds(delay);
            }

            isTyping = false;
            PopulateChoices();
        }

        private void PopulateChoices()
        {
            ClearChoices();
            bool hasChoices = currentNode != null && currentNode.choices != null && currentNode.choices.Count > 0;
            if (continueButton != null) continueButton.gameObject.SetActive(!hasChoices);
            if (!hasChoices || choiceContainer == null) return;

            for (int i = 0; i < currentNode.choices.Count; i++)
            {
                DialogueChoiceData choice = currentNode.choices[i];
                Button btn = CreateChoiceButton(choice.choiceText);
                btn.onClick.AddListener(() => SelectChoice(choice));
                spawnedChoiceButtons.Add(btn);
            }
        }

        private void SelectChoice(DialogueChoiceData choice)
        {
            if (DharmaManager.Instance != null && !Mathf.Approximately(choice.dharmaDelta, 0f))
            {
                DharmaManager.Instance.Change(choice.dharmaDelta);
            }

            if (StoryManager.Instance != null && !string.IsNullOrEmpty(choice.flagToSet))
            {
                StoryManager.Instance.SetFlag(choice.flagToSet, choice.flagValue);
            }

            GoToNode(choice.nextNodeId);
        }

        private void GoToNode(string nextId)
        {
            if (activeDialogue == null || string.IsNullOrEmpty(nextId))
            {
                currentNode = null;
                ClearChoices();
                OnConversationCompleted?.Invoke(activeDialogue);
                return;
            }

            DisplayNode(activeDialogue.GetNode(nextId));
        }

        private Button CreateChoiceButton(string label)
        {
            var obj = new GameObject("ChoiceButton");
            obj.transform.SetParent(choiceContainer, false);
            var img = obj.AddComponent<Image>();
            if (choiceButtonSprite != null)
            {
                img.sprite = choiceButtonSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2.2f;
                img.color = Color.white;
            }
            else
            {
                img.color = new Color(0.24f, 0.14f, 0.08f, 0.92f);
            }
            var btn = obj.AddComponent<Button>();

            var layout = obj.AddComponent<LayoutElement>();
            layout.preferredHeight = 48f;

            var txtObj = new GameObject("Text");
            txtObj.transform.SetParent(obj.transform, false);
            var txt = txtObj.AddComponent<Text>();
            txt.text = label;
            txt.font = choiceFont != null ? choiceFont : (bodyText != null && bodyText.font != null ? bodyText.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            txt.fontSize = 21;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.98f, 0.88f, 0.62f, 1f);
            var shadow = txtObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            var rect = txt.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            return btn;
        }

        private void ClearChoices()
        {
            for (int i = 0; i < spawnedChoiceButtons.Count; i++)
            {
                if (spawnedChoiceButtons[i] != null) Destroy(spawnedChoiceButtons[i].gameObject);
            }

            spawnedChoiceButtons.Clear();
        }
    }
}
