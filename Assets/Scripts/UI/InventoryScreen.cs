using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace DarkMutant
{
    /// <summary>
    /// Inventario visual de objetos: linterna y entradas persistentes de GameProgress.Keys
    /// (llaves y fusibles). NotesUI gestiona Tab y GameState.Reading; las notas se leen aparte.
    /// Flechas/W/S seleccionan; F o Intro examinan; Escape cierra primero el examen.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventoryScreen : MonoBehaviour
    {
        [Serializable]
        public struct ItemArt
        {
            public string id;
            public Sprite sprite;
            public GameObject inspectionModel;
            public Vector3 inspectionRotation;
        }

        [Header("Pestañas")]
        [SerializeField] private Button[] tabButtons = new Button[0];
        [SerializeField] private TMP_Text[] tabLabels = new TMP_Text[0];
        [SerializeField] private RectTransform tabUnderline;

        [Header("Lista")]
        [SerializeField] private RectTransform listContent;
        [SerializeField] private ScrollRect listScroll;
        [SerializeField] private InventoryRowView rowTemplate;
        [SerializeField] private TMP_Text emptyText;

        [Header("Detalle")]
        [SerializeField] private GameObject detailGroup;
        [Header("Examen de modelos")]
        [SerializeField] private ObjectInspectionView inspectionView;
        [SerializeField] private CanvasGroup archivePresentation;
        [SerializeField] private GameObject defaultKeyModel;
        [SerializeField] private GameObject defaultFuseModel;
        [SerializeField] private GameObject defaultFlashlightModel;
        [SerializeField] private Vector3 defaultKeyRotation;
        [SerializeField] private Vector3 defaultFuseRotation = new Vector3(15, -60, 10);
        [SerializeField] private Vector3 defaultFlashlightRotation = new Vector3(15, -65, 10);
        [SerializeField] private RectTransform artRect;
        [SerializeField] private Image artImage;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;

        [Header("Lectura de documentos")]
        [SerializeField] private GameObject readerGroup;
        [SerializeField] private TMP_Text readerTitle;
        [SerializeField] private TMP_Text readerBody;

        [Header("Pie")]
        [SerializeField] private Button examineButton;
        [SerializeField] private Button closeButton;

        [Header("Imágenes (cámbialas por tus propias imágenes)")]
        [SerializeField] private Sprite defaultKeyArt;
        [SerializeField] private Sprite defaultNoteArt; // compatibilidad con Canvas existente
        [SerializeField] private Sprite defaultFuseArt;
        [SerializeField] private Sprite defaultFlashlightArt;
        [SerializeField] private Sprite keyIcon;
        [SerializeField] private Sprite noteIcon; // compatibilidad
        [SerializeField] private Sprite fuseIcon;
        [SerializeField] private Sprite flashlightIcon;
        [Tooltip("Imagen propia para una llave o documento concreto, según su id (keyId / noteId del pickup).")]
        [SerializeField] private ItemArt[] itemArt = new ItemArt[0];

        [Header("Etiquetas del rediseño (opcionales)")]
        [SerializeField] private TMP_Text objectCountText;
        [SerializeField] private TMP_Text selectionText;

        [Header("Colores de pestaña")]
        [SerializeField] private Color tabActiveColor = new Color(0.62f, 0.86f, 1f, 1f);
        [SerializeField] private Color tabIdleColor = new Color(0.47f, 0.55f, 0.63f, 1f);

        private readonly List<InventoryRowView> rows = new List<InventoryRowView>();
        private readonly List<ArchiveEntry> objectEntries = new List<ArchiveEntry>();
        private IReadOnlyList<ArchiveEntry> entries;
        private int tab;
        private int selected;
        private bool examining;
        private Action examineBackHandler;
        private bool wired;
        private float archiveAlpha;
        private bool archiveInteractable;
        private bool archiveRaycasts;

        public int Tab => tab;

        private void Awake()
        {
            Wire();
        }

        private void Wire()
        {
            if (wired) return;
            wired = true;
            examineBackHandler = StopExamining;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int index = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SetTab(index));
            }
            if (examineButton != null) examineButton.onClick.AddListener(ToggleExamine);
            if (closeButton != null) closeButton.onClick.AddListener(CloseScreen);
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            Wire();
            examining = false;
            SetTab(0);
        }

        private void OnDisable()
        {
            RestoreArchivePresentation();
            if (inspectionView != null) inspectionView.Hide();
            BackStackUI.Remove(examineBackHandler);
            examining = false;
        }

        private void Update()
        {
            if (examining) return;
            bool prev, next, up, down, examine;
            ReadInput(out prev, out next, out up, out down, out examine);

            // Una sola sección de Objetos: Q/E ya no cambian pestañas.
            if (up) Select(selected - 1);
            if (down) Select(selected + 1);
            if (examine) ToggleExamine();
        }

        private static void ReadInput(out bool prev, out bool next, out bool up, out bool down, out bool examine)
        {
            prev = next = up = down = examine = false;
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;
            prev = kb.qKey.wasPressedThisFrame;
            next = kb.eKey.wasPressedThisFrame;
            up = kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame;
            down = kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame;
            examine = kb.fKey.wasPressedThisFrame || (kb.enterKey.wasPressedThisFrame && HandleEnterDirectly());
#elif ENABLE_LEGACY_INPUT_MANAGER
            prev = Input.GetKeyDown(KeyCode.Q);
            next = Input.GetKeyDown(KeyCode.E);
            up = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W);
            down = Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S);
            examine = Input.GetKeyDown(KeyCode.F) || (Input.GetKeyDown(KeyCode.Return) && HandleEnterDirectly());
#endif
        }

        // EventSystem procesa Intro sobre los botones del pie: evitar dos acciones en un fotograma.
        private static bool HandleEnterDirectly()
        {
            GameObject selectedObject = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selectedObject == null || !selectedObject.activeInHierarchy ||
                selectedObject.GetComponent<Button>() == null || selectedObject.GetComponent<InventoryRowView>() != null;
        }

        // ------------------------------------------------------------------ pestañas y lista

        public void SetTab(int index)
        {
            tab = 0;
            StopExamining();
            objectEntries.Clear();
            objectEntries.Add(new ArchiveEntry("item.flashlight", "Linterna", "Tu linterna. Necesita baterías para funcionar."));
            foreach (ArchiveEntry entry in GameProgress.Keys) objectEntries.Add(entry);
            entries = objectEntries;
            if (objectCountText != null)
                objectCountText.text = entries.Count == 1 ? "1 OBJETO RECUPERADO" : entries.Count + " OBJETOS RECUPERADOS";
            // Mantener los objetos de UI existentes sin reconstruir el Canvas.
            for (int i = 0; i < tabButtons.Length; i++)
                if (tabButtons[i] != null) tabButtons[i].gameObject.SetActive(i == 0);
            for (int i = 0; i < tabLabels.Length; i++)
            {
                if (tabLabels[i] == null) continue;
                tabLabels[i].text = i == 0 ? "OBJETOS RECUPERADOS" : "";
                tabLabels[i].color = tabActiveColor;
            }
            if (tabUnderline != null) tabUnderline.gameObject.SetActive(false);
            RebuildRows();
            Select(0);
        }

        private void RebuildRows()
        {
            for (int i = 0; i < rows.Count; i++)
                if (rows[i] != null) Destroy(rows[i].gameObject);
            rows.Clear();

            if (rowTemplate == null || listContent == null)
            {
                Debug.LogWarning("[Dark Mutant] InventoryScreen: falta la plantilla de fila. Ejecuta Dark Mutant > UI > Aplicar diseño de inventario.", this);
                return;
            }

            Sprite icon = keyIcon;
            for (int i = 0; i < entries.Count; i++)
            {
                int index = i;
                InventoryRowView row = Instantiate(rowTemplate, listContent, false);
                row.gameObject.name = "Row_" + (string.IsNullOrWhiteSpace(entries[i].Id) ? i.ToString() : entries[i].Id);
                row.gameObject.SetActive(true);
                if (row.Label != null) row.Label.text = string.IsNullOrWhiteSpace(entries[i].Title) ? "Sin título" : entries[i].Title;
                if (row.Icon != null)
                {
                    string id = entries[i].Id ?? "";
                    Sprite rowIcon = id.StartsWith("fuse.", StringComparison.OrdinalIgnoreCase) ? fuseIcon :
                        id == "item.flashlight" ? flashlightIcon : keyIcon;
                    Sprite specificArt = FindArt(entries[i].Id);
                    if (specificArt != null) rowIcon = specificArt;
                    if (rowIcon == null) rowIcon = icon;
                    if (rowIcon != null) row.Icon.sprite = rowIcon;
                }
                if (row.Button != null)
                {
                    row.Button.onClick.RemoveAllListeners();
                    row.Button.onClick.AddListener(() => Select(index));
                }
                rows.Add(row);
            }
        }

        public void Select(int index)
        {
            int count = entries == null ? 0 : entries.Count;
            bool any = count > 0;

            if (emptyText != null)
            {
                emptyText.gameObject.SetActive(!any);
                emptyText.text = "No tienes objetos.";
            }
            if (detailGroup != null) detailGroup.SetActive(any);
            if (examineButton != null) examineButton.gameObject.SetActive(any);
            if (!any)
            {
                selected = 0;
                if (readerGroup != null) readerGroup.SetActive(false);
                return;
            }

            int previous = selected;
            selected = Mathf.Clamp(index, 0, count - 1);
            if (selected != previous) StopExamining();

            for (int i = 0; i < rows.Count; i++)
                if (rows[i] != null) rows[i].SetSelected(i == selected);

            if (selectionText != null) selectionText.text = "OBJETO // " + (selected + 1).ToString("00");
            ArchiveEntry entry = entries[selected];
            string title = string.IsNullOrWhiteSpace(entry.Title) ? "Sin título" : entry.Title;
            string body = string.IsNullOrWhiteSpace(entry.Body) ? "Sin descripción adicional." : entry.Body;

            if (titleText != null) titleText.text = title;
            if (bodyText != null) bodyText.text = body;
            if (readerTitle != null) readerTitle.text = title;
            if (readerBody != null) readerBody.text = body;
            if (artImage != null)
            {
                Sprite art = FindArt(entry.Id);
                if (art == null)
                {
                    string id = entry.Id ?? "";
                    art = id.StartsWith("fuse.", StringComparison.OrdinalIgnoreCase) ? defaultFuseArt :
                        id == "item.flashlight" ? defaultFlashlightArt : defaultKeyArt;
                    if (art == null) art = defaultKeyArt;
                }
                artImage.sprite = art;
                artImage.enabled = art != null;
            }
            ApplyExamineVisuals();
            EnsureVisible();
        }

        private Sprite FindArt(string id)
        {
            if (string.IsNullOrEmpty(id) || itemArt == null) return null;
            for (int i = 0; i < itemArt.Length; i++)
                if (itemArt[i].id == id) return itemArt[i].sprite;
            return null;
        }

        private void EnsureVisible()
        {
            if (listScroll == null || listContent == null || selected < 0 || selected >= rows.Count || rows[selected] == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(listContent);

            RectTransform viewport = listScroll.viewport != null ? listScroll.viewport : (RectTransform)listScroll.transform;
            RectTransform row = (RectTransform)rows[selected].transform;
            Vector3[] vc = new Vector3[4];
            Vector3[] rc = new Vector3[4];
            viewport.GetWorldCorners(vc);
            row.GetWorldCorners(rc);
            float scale = listContent.lossyScale.y;
            if (scale <= 0.0001f) return;

            Vector2 pos = listContent.anchoredPosition;
            if (rc[1].y > vc[1].y) pos.y -= (rc[1].y - vc[1].y) / scale;
            else if (rc[0].y < vc[0].y) pos.y += (vc[0].y - rc[0].y) / scale;
            listContent.anchoredPosition = pos;
        }

        // ------------------------------------------------------------------ examinar

        public void ToggleExamine()
        {
            if (entries == null || entries.Count == 0) return;
            if (examining) StopExamining();
            else StartExamining();
        }

        private void StartExamining()
        {
            if (examining) return;
            examining = true;
            if (inspectionView != null && archivePresentation != null)
            {
                archiveAlpha = archivePresentation.alpha;
                archiveInteractable = archivePresentation.interactable;
                archiveRaycasts = archivePresentation.blocksRaycasts;
                archivePresentation.alpha = 0;
                archivePresentation.interactable = false;
                archivePresentation.blocksRaycasts = false;
            }
            BackStackUI.Push(examineBackHandler);
            if (inspectionView != null)
            {
                ArchiveEntry entry = entries[selected];
                string id = entry.Id ?? "";
                GameObject model = id.StartsWith("fuse.", StringComparison.OrdinalIgnoreCase) ? defaultFuseModel :
                    id == "item.flashlight" ? defaultFlashlightModel : defaultKeyModel;
                Vector3 rotation = id.StartsWith("fuse.", StringComparison.OrdinalIgnoreCase) ? defaultFuseRotation :
                    id == "item.flashlight" ? defaultFlashlightRotation : defaultKeyRotation;
                foreach (ItemArt art in itemArt)
                    if (art.id == id) { if (art.inspectionModel != null) model = art.inspectionModel; rotation = art.inspectionRotation; break; }
                inspectionView.Present(new InspectionContent { title = entry.Title, description = entry.Body,
                    model = model, image = artImage != null ? artImage.sprite : null, rotation = rotation }, StopExamining);
            }
            ApplyExamineVisuals();
        }

        private void StopExamining()
        {
            if (!examining) { ApplyExamineVisuals(); return; }
            RestoreArchivePresentation();
            examining = false;
            BackStackUI.Remove(examineBackHandler);
            if (inspectionView != null) inspectionView.Hide();
            ApplyExamineVisuals();
            if (EventSystem.current != null && examineButton != null && examineButton.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(examineButton.gameObject);
        }

        private void RestoreArchivePresentation()
        {
            if (!examining || archivePresentation == null || inspectionView == null) return;
            archivePresentation.alpha = archiveAlpha;
            archivePresentation.interactable = archiveInteractable;
            archivePresentation.blocksRaycasts = archiveRaycasts;
        }

        private void ApplyExamineVisuals()
        {
            bool document = false;
            bool reading = examining && document;
            if (readerGroup != null) readerGroup.SetActive(reading);
            if (artRect != null)
            {
                artRect.gameObject.SetActive(!reading);
                float zoom = examining && !document ? 1.35f : 1f;
                artRect.localScale = new Vector3(zoom, zoom, 1f);
            }
            if (titleText != null) titleText.gameObject.SetActive(!reading);
            if (bodyText != null) bodyText.gameObject.SetActive(!reading);
        }

        private void CloseScreen()
        {
            if (GameStateManager.Instance != null) GameStateManager.Instance.CloseReading();
        }
    }
}
