using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public class NotesUI : MonoBehaviour
    {
        [Header("Reader (compatibilidad)")]
        [SerializeField] private GameObject readerPanel;
        [SerializeField] private ObjectInspectionView inspectionView;
        [SerializeField] private TMP_Text readerTitle;
        [SerializeField] private TMP_Text readerBody;
        [SerializeField] private Button closeReaderButton;

        [Header("Archive (compatibilidad)")]
        [SerializeField] private GameObject archivePanel;
        [SerializeField] private TMP_Text archiveContent;
        [SerializeField] private Button closeArchiveButton;

        [Header("Archivo de documentos y llaves")]
        [SerializeField] private Transform entryContainer;
        [SerializeField] private Button entryTemplate;
        [SerializeField] private TMP_Text detailTitle;
        [SerializeField] private TMP_Text detailBody;
        [SerializeField] private TMP_Text archiveCount;
        [SerializeField] private Button notesTabButton;
        [SerializeField] private Button keysTabButton;
        [SerializeField] private Button closeVisualArchiveButton;
        [SerializeField] private Button closeVisualReaderButton;

        private PlayerInputActions inputActions;
        private readonly List<Button> spawnedButtons = new List<Button>();
        private bool showingKeys;
        private bool archiveWasOpen;
        private bool readerWasOpen;

        private void Awake()
        {
            inputActions = new PlayerInputActions();
            if (closeReaderButton != null) closeReaderButton.onClick.AddListener(CloseReading);
            if (closeArchiveButton != null) closeArchiveButton.onClick.AddListener(CloseReading);
            if (closeVisualReaderButton != null) closeVisualReaderButton.onClick.AddListener(CloseReading);
            if (closeVisualArchiveButton != null) closeVisualArchiveButton.onClick.AddListener(CloseReading);
            if (notesTabButton != null) notesTabButton.onClick.AddListener(ShowNotes);
            if (keysTabButton != null) keysTabButton.onClick.AddListener(ShowKeys);
            HidePanels();
        }

        private void OnEnable()
        {
            inputActions?.Session.Enable();
            GameEvents.ReadRequested += ShowReader;
            GameEvents.InspectionRequested += ShowInspection;
            GameStateManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            inputActions?.Session.Disable();
            GameEvents.ReadRequested -= ShowReader;
            GameEvents.InspectionRequested -= ShowInspection;
            GameStateManager.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (inputActions == null || GameStateManager.Instance == null) return;
            if (!inputActions.Session.Inventory.WasPressedThisFrame()) return;

            GameState state = GameStateManager.Instance.State;
            if (state == GameState.Playing) OpenArchive();
            else if (state == GameState.Reading && archiveWasOpen) CloseReading();
        }

        private void ShowReader(string title, string body)
        {
            ShowInspection(new InspectionContent { title = title, documentText = body });
        }

        private void ShowInspection(InspectionContent content)
        {
            GameStateManager manager = GameStateManager.Instance;
            if (manager == null || manager.State != GameState.Playing) return;
            if (readerTitle != null) readerTitle.text = content.title ?? "DOCUMENTO";
            if (readerBody != null) readerBody.text = content.documentText ?? "";
            if (!manager.OpenReading()) return;
            archiveWasOpen = false;
            readerWasOpen = true;
            if (archivePanel != null) archivePanel.SetActive(false);
            if (readerPanel != null) { readerPanel.SetActive(true); readerPanel.transform.SetAsLastSibling(); }
            if (inspectionView != null) inspectionView.Present(content, CloseReading);
        }

        public void OpenArchive()
        {
            GameStateManager manager = GameStateManager.Instance;
            if (manager == null || manager.State != GameState.Playing) return;
            showingKeys = true;
            RefreshArchive();
            if (!manager.OpenReading()) return;
            readerWasOpen = false;
            archiveWasOpen = true;
            if (readerPanel != null) readerPanel.SetActive(false);
            if (archivePanel != null) { archivePanel.SetActive(true); archivePanel.transform.SetAsLastSibling(); }
        }

        public void ShowNotes() { showingKeys = true; RefreshArchive(); }
        public void ShowKeys() { showingKeys = true; RefreshArchive(); }

        private void RefreshArchive()
        {
            IReadOnlyList<ArchiveEntry> entries = GameProgress.Keys;
            if (archiveCount != null)
                archiveCount.text = showingKeys ? $"LLAVES ENCONTRADAS: {entries.Count}" : $"DOCUMENTOS ENCONTRADOS: {entries.Count}";

            if (notesTabButton != null) notesTabButton.interactable = showingKeys;
            if (keysTabButton != null) keysTabButton.interactable = !showingKeys;

            if (entryTemplate == null || entryContainer == null)
            {
                RefreshLegacyText();
                return;
            }

            foreach (Button button in spawnedButtons)
                if (button != null) Destroy(button.gameObject);
            spawnedButtons.Clear();
            entryTemplate.gameObject.SetActive(false);

            if (entries.Count == 0)
            {
                SetDetail(showingKeys ? "SIN LLAVES" : "SIN DOCUMENTOS",
                    showingKeys ? "Todavía no has encontrado llaves." : "Todavía no has encontrado documentos.");
                return;
            }

            foreach (ArchiveEntry entry in entries)
            {
                ArchiveEntry selected = entry;
                Button button = Instantiate(entryTemplate, entryContainer, false);
                button.name = "Entry_" + (string.IsNullOrWhiteSpace(entry.Id) ? "unknown" : entry.Id);
                button.gameObject.SetActive(true);
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null) label.text = string.IsNullOrWhiteSpace(entry.Title) ? "SIN TÍTULO" : entry.Title;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => ShowEntry(selected));
                spawnedButtons.Add(button);
            }
            ShowEntry(entries[0]);
        }

        private void ShowEntry(ArchiveEntry entry)
        {
            SetDetail(string.IsNullOrWhiteSpace(entry.Title) ? "SIN TÍTULO" : entry.Title,
                string.IsNullOrWhiteSpace(entry.Body) ? "Sin descripción adicional." : entry.Body);
        }

        private void SetDetail(string title, string body)
        {
            if (detailTitle != null) detailTitle.text = title;
            if (detailBody != null) detailBody.text = body;
        }

        private void RefreshLegacyText()
        {
            if (archiveContent == null) return;
            var entries = GameProgress.Keys;
            var sb = new System.Text.StringBuilder();
            foreach (ArchiveEntry entry in entries)
                sb.AppendLine(entry.Title).AppendLine(entry.Body).AppendLine();
            archiveContent.text = sb.Length == 0 ? "Todavía no hay entradas." : sb.ToString();
        }

        public void CloseReading()
        {
            GameStateManager manager = GameStateManager.Instance;
            if (manager != null && manager.State == GameState.Reading) manager.CloseReading();
            else HidePanels();
        }

        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Reading) HidePanels();
        }

        private void HidePanels()
        {
            if (inspectionView != null) inspectionView.Hide();
            archiveWasOpen = false;
            readerWasOpen = false;
            if (readerPanel != null) readerPanel.SetActive(false);
            if (archivePanel != null) archivePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (closeReaderButton != null) closeReaderButton.onClick.RemoveListener(CloseReading);
            if (closeArchiveButton != null) closeArchiveButton.onClick.RemoveListener(CloseReading);
            if (closeVisualReaderButton != null) closeVisualReaderButton.onClick.RemoveListener(CloseReading);
            if (closeVisualArchiveButton != null) closeVisualArchiveButton.onClick.RemoveListener(CloseReading);
            if (notesTabButton != null) notesTabButton.onClick.RemoveListener(ShowNotes);
            if (keysTabButton != null) keysTabButton.onClick.RemoveListener(ShowKeys);
            inputActions?.Dispose();
        }
    }
}
