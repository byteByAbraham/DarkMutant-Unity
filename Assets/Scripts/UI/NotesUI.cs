using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DarkMutant
{
    public class NotesUI : MonoBehaviour
    {
        [Header("Reader")]
        [SerializeField] private GameObject readerPanel;
        [SerializeField] private TMP_Text readerTitle;
        [SerializeField] private TMP_Text readerBody;
        [SerializeField] private Button closeReaderButton;

        [Header("Archive")]
        [SerializeField] private GameObject archivePanel;
        [SerializeField] private TMP_Text archiveContent;
        [SerializeField] private Button closeArchiveButton;

        private PlayerInputActions inputActions;

        private void Awake()
        {
            inputActions = new PlayerInputActions();

            if (closeReaderButton != null)
                closeReaderButton.onClick.AddListener(CloseReader);

            if (closeArchiveButton != null)
                closeArchiveButton.onClick.AddListener(CloseArchive);

            HidePanels();
        }

        private void OnEnable()
        {
            inputActions?.Session.Enable();
            GameEvents.ReadRequested += ShowReader;
            GameStateManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            inputActions?.Session.Disable();
            GameEvents.ReadRequested -= ShowReader;
            GameStateManager.StateChanged -= OnStateChanged;
        }

        private void Update()
        {
            if (inputActions == null || GameStateManager.Instance == null) return;
            if (!inputActions.Session.Inventory.WasPressedThisFrame()) return;

            GameStateManager manager = GameStateManager.Instance;

            if (manager.State == GameState.Playing)
                OpenArchive();
            else if (manager.State == GameState.Reading)
                CloseArchive();
        }

        private void ShowReader(string title, string body)
        {
            GameStateManager manager = GameStateManager.Instance;
            if (manager == null || manager.State != GameState.Playing) return;

            if (readerTitle != null) readerTitle.text = title;
            if (readerBody != null) readerBody.text = body;

            if (archivePanel != null) archivePanel.SetActive(false);
            if (readerPanel != null) readerPanel.SetActive(true);

            manager.OpenReading();
        }

        private void OpenArchive()
        {
            GameStateManager manager = GameStateManager.Instance;
            if (manager == null || manager.State != GameState.Playing) return;

            RefreshArchive();

            if (readerPanel != null) readerPanel.SetActive(false);
            if (archivePanel != null) archivePanel.SetActive(true);

            manager.OpenReading();
        }

        private void RefreshArchive()
        {
            if (archiveContent == null) return;

            StringBuilder content = new StringBuilder();

            content.AppendLine("DOCUMENTOS");
            content.AppendLine();

            if (GameProgress.Notes.Count == 0)
                content.AppendLine("Todavía no has encontrado documentos.");

            foreach (ArchiveEntry note in GameProgress.Notes)
            {
                content.AppendLine(note.Title);
                content.AppendLine(note.Body);
                content.AppendLine();
            }

            content.AppendLine("--------------------");
            content.AppendLine("LLAVES");
            content.AppendLine();

            if (GameProgress.Keys.Count == 0)
                content.AppendLine("Todavía no has encontrado llaves.");

            foreach (ArchiveEntry key in GameProgress.Keys)
                content.AppendLine(key.Title);

            archiveContent.text = content.ToString();
        }

        private void CloseReader()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.CloseReading();
            else
                HidePanels();
        }

        private void CloseArchive()
        {
            if (GameStateManager.Instance != null)
                GameStateManager.Instance.CloseReading();
            else
                HidePanels();
        }

        private void OnStateChanged(GameState state)
        {
            if (state != GameState.Reading)
                HidePanels();
        }

        private void HidePanels()
        {
            if (readerPanel != null) readerPanel.SetActive(false);
            if (archivePanel != null) archivePanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (closeReaderButton != null)
                closeReaderButton.onClick.RemoveListener(CloseReader);

            if (closeArchiveButton != null)
                closeArchiveButton.onClick.RemoveListener(CloseArchive);

            inputActions?.Dispose();
        }
    }
}