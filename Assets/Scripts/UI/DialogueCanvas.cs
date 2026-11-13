using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DarkMutant
{
    /// UI modal de dialogos. Reutiliza GameState.Reading para pausar la simulacion.
    /// Las elecciones solo escriben flags en GameProgress, incluidos en los guardados existentes.
    [DisallowMultipleComponent]
    public sealed class DialogueCanvas : MonoBehaviour
    {
        public static DialogueCanvas Instance { get; private set; }

        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text speakerLabel;
        [SerializeField] private TMP_Text dialogueBody;
        [SerializeField] private Transform choicesContainer;
        [SerializeField] private Button choiceTemplate;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text hintLabel;

        [Header("Lectura y respuestas largas (opcional)")]
        [SerializeField] private ScrollRect dialogueScroll;
        [SerializeField] private ScrollRect choicesScroll;

        private readonly List<Button> spawnedChoices = new List<Button>();
        private ConversationInteractable conversation;
        private int currentNode = -1;
        private bool isOpen;
        private bool completedNormally;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogError("Ya existe un DialogueCanvas activo en esta escena.", this);
                enabled = false;
                return;
            }
            Instance = this;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (choiceTemplate != null) choiceTemplate.gameObject.SetActive(false);
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable()
        {
            GameStateManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            GameStateManager.StateChanged -= OnStateChanged;
            ClearChoices();
            conversation = null;
            isOpen = false;
        }

        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (Instance == this) Instance = null;
        }

        public bool Open(ConversationInteractable source)
        {
            GameStateManager state = GameStateManager.Instance;
            if (source == null || source.Nodes == null || source.Nodes.Length == 0 || panel == null ||
                state == null || state.State != GameState.Playing || isOpen) return false;

            if (!state.OpenReading()) return false;
            conversation = source;
            currentNode = -1;
            completedNormally = false;
            isOpen = true;
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            ShowNode(0);
            return true;
        }

        private void ShowNode(int index)
        {
            if (!isOpen || conversation == null) return;
            DialogueNode[] nodes = conversation.Nodes;
            if (index == -1)
            {
                completedNormally = true;
                Close();
                return;
            }
            if (index < 0 || index >= nodes.Length)
            {
                Debug.LogWarning("Dark Mutant: indice de dialogo fuera de rango: " + index, conversation);
                Close();
                return;
            }

            currentNode = index;
            DialogueNode node = nodes[index];
            if (speakerLabel != null) speakerLabel.text = string.IsNullOrWhiteSpace(node.speaker) ? "DESCONOCIDO" : node.speaker;
            if (dialogueBody != null) dialogueBody.text = node.text ?? string.Empty;
            ClearChoices();
            ResetScroll(dialogueScroll);
            ResetScroll(choicesScroll);

            int visibleCount = 0;
            if (node.choices != null)
            {
                foreach (DialogueChoice option in node.choices)
                {
                    if (option == null ||
                        (!string.IsNullOrWhiteSpace(option.requiredFlag) && !GameProgress.HasFlag(option.requiredFlag)) ||
                        (!string.IsNullOrWhiteSpace(option.hiddenIfFlag) && GameProgress.HasFlag(option.hiddenIfFlag))) continue;
                    visibleCount++;
                    if (choiceTemplate == null || choicesContainer == null) continue;
                    DialogueChoice selected = option;
                    Button button = Instantiate(choiceTemplate, choicesContainer, false);
                    button.gameObject.name = "Choice_" + visibleCount;
                    button.gameObject.SetActive(true);
                    TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                    if (label != null) label.text = selected.text ?? "Continuar";
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => Choose(selected));
                    spawnedChoices.Add(button);
                }
            }
            if (spawnedChoices.Count > 0 && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(spawnedChoices[0].gameObject);
            if (hintLabel != null)
                hintLabel.text = visibleCount == 0 ? "Sin respuestas disponibles. Usa CERRAR." : "Elige una respuesta";
        }

        private static void ResetScroll(ScrollRect scroll)
        {
            if (scroll == null || scroll.content == null) return;
            scroll.StopMovement();
            scroll.content.anchoredPosition = Vector2.zero;
        }

        private void Choose(DialogueChoice choice)
        {
            if (!isOpen || choice == null || conversation == null) return;
            if (!string.IsNullOrWhiteSpace(choice.setFlag)) GameProgress.SetFlag(choice.setFlag.Trim());
            ShowNode(choice.nextNode);
        }

        public void Close()
        {
            if (!isOpen) return;
            ConversationInteractable finished = conversation;
            bool completion = completedNormally;
            isOpen = false;
            conversation = null;
            currentNode = -1;
            completedNormally = false;
            ClearChoices();
            if (panel != null) panel.SetActive(false);
            if (completion && finished != null) finished.Complete();
            GameStateManager state = GameStateManager.Instance;
            if (state != null && state.State == GameState.Reading) state.CloseReading();
        }

        private void OnStateChanged(GameState state)
        {
            // ESC es gestionado por GameStateManager: Reading -> Playing.
            if (isOpen && state != GameState.Reading)
            {
                isOpen = false;
                conversation = null;
                completedNormally = false;
                currentNode = -1;
                ClearChoices();
                if (panel != null) panel.SetActive(false);
            }
        }

        private void ClearChoices()
        {
            foreach (Button button in spawnedChoices)
                if (button != null) Destroy(button.gameObject);
            spawnedChoices.Clear();
        }
    }
}
