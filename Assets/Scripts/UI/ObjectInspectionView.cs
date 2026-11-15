using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace DarkMutant
{
    public sealed class ObjectInspectionView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerUpHandler, IScrollHandler
    {
        [Header("Presentación editable en la jerarquía")]
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text descriptionLabel;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private RawImage modelImage;
        [SerializeField] private Image spriteImage;
        [SerializeField] private GameObject paper;
        [SerializeField] private TMP_Text documentLabel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button readButton;
        [SerializeField] private TMP_Text readButtonLabel;
        [SerializeField] private InspectionPreviewStage previewStage;
        [Header("Controles")]
        [Tooltip("Sprite Asset de TextMesh Pro para los iconos de los controles. Usa etiquetas <sprite name=\"nombre\"> en los hints.")]
        [SerializeField] private TMP_SpriteAsset controlIcons;
        [TextArea(1, 3)] [SerializeField] private string closeHint = "ESC  —  CERRAR";
        [TextArea(1, 3)] [SerializeField] private string modelHint = "CLIC IZQ. — GIRAR     ·     CLIC DER. — ALTURA     ·     RUEDA — ZOOM     ·     ESC — CERRAR";
        [TextArea(1, 3)] [SerializeField] private string readTextHint = "R  ·  LEER TEXTO";
        [TextArea(1, 3)] [SerializeField] private string viewObjectHint = "R  ·  VER OBJETO";
        private Action close;
        private bool hasModel;
        private bool hasImage;
        private bool hasDocument;
        private bool showingText;
        private int openedFrame;
        private bool mouseRotating;
        private bool gamepadRotating;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (readButton != null) readButton.onClick.AddListener(ToggleText);
        }
        public void Present(InspectionContent content, Action onClose)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            close = onClose;
            if (controlIcons != null)
            {
                hintLabel.spriteAsset = controlIcons;
                if (readButtonLabel != null) readButtonLabel.spriteAsset = controlIcons;
            }
            openedFrame = Time.frameCount;
            titleLabel.text = string.IsNullOrWhiteSpace(content.title) ? "Objeto" : content.title;
            descriptionLabel.text = content.description ?? "";
            descriptionLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(content.description));
            hasModel = previewStage != null && previewStage.Show(this, content.model, content.rotation);
            modelImage.gameObject.SetActive(hasModel);
            hasImage = !hasModel && content.image != null;
            spriteImage.gameObject.SetActive(hasImage);
            spriteImage.sprite = hasImage ? content.image : null;
            hasDocument = !string.IsNullOrWhiteSpace(content.documentText);
            showingText = !hasModel && !hasImage;
            paper.SetActive(showingText && hasDocument);
            documentLabel.text = content.documentText ?? "";
            if (showingText && hasDocument) ResetDocumentScroll();
            if (readButton != null) readButton.gameObject.SetActive(hasDocument && (hasModel || hasImage));
            if (readButtonLabel != null) readButtonLabel.text = readTextHint;
            hintLabel.text = hasModel ? modelHint : closeHint;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
        }
        public void Hide() => gameObject.SetActive(false);
        public void Close()
        {
            // EventSystem puede procesar el mismo Intro que acaba de abrir el examen.
            if (Time.frameCount <= openedFrame) return;
            Action callback = close; close = null; callback?.Invoke();
        }
        public void ToggleText()
        {
            if (!hasDocument || (!hasModel && !hasImage)) return;
            showingText = !showingText;
            EndMouseRotation();
            if (gamepadRotating) { gamepadRotating = false; previewStage.EndRotation(); }
            paper.SetActive(showingText);
            if (showingText) ResetDocumentScroll();
            modelImage.gameObject.SetActive(hasModel && !showingText);
            spriteImage.gameObject.SetActive(hasImage && !showingText);
            hintLabel.text = hasModel && !showingText ? modelHint : closeHint;
            if (readButtonLabel != null) readButtonLabel.text = showingText ? viewObjectHint : readTextHint;
        }
        private void ResetDocumentScroll()
        {
            ScrollRect scroll = documentLabel.GetComponentInParent<ScrollRect>(true);
            if (scroll == null) return;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1;
        }
        public void OnBeginDrag(PointerEventData data)
        {
            if (!hasModel || showingText || data.button != PointerEventData.InputButton.Left) return;
            mouseRotating = true;
            previewStage.BeginRotation();
        }
        public void OnDrag(PointerEventData data)
        {
            if (!hasModel || showingText) return;
            if (data.button == PointerEventData.InputButton.Left)
            {
                mouseRotating = true;
                previewStage.Rotate(data.delta);
            }
            else if (data.button == PointerEventData.InputButton.Right)
            {
                float height = modelImage.rectTransform.rect.height * modelImage.canvas.scaleFactor;
                previewStage.PanVertical(data.delta.y / Mathf.Max(1, height));
            }
        }
        public void OnEndDrag(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) EndMouseRotation(); }
        public void OnPointerUp(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) EndMouseRotation(); }
        private void EndMouseRotation()
        {
            if (!mouseRotating) return;
            mouseRotating = false;
            if (previewStage != null && !gamepadRotating) previewStage.EndRotation();
        }
        private void OnApplicationFocus(bool focused) { if (!focused) EndMouseRotation(); }
        public void OnScroll(PointerEventData data) { if (hasModel && !showingText) previewStage.Zoom(data.scrollDelta.y); }
        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) ToggleText();
            if (!hasModel || showingText) return;
            if (mouseRotating && Mouse.current != null && !Mouse.current.leftButton.isPressed) EndMouseRotation();
            // The new Input System's UI module forwards scroll through OnScroll.
            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                bool moving = stick.sqrMagnitude > .01f;
                if (moving) previewStage.Rotate(stick * (300f * Time.unscaledDeltaTime));
                else if (gamepadRotating && !mouseRotating) previewStage.EndRotation();
                gamepadRotating = moving;
                previewStage.Zoom((pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue()) * Time.unscaledDeltaTime * 4f);
            }
            else if (gamepadRotating)
            {
                gamepadRotating = false;
                if (!mouseRotating) previewStage.EndRotation();
            }
        }
        private void OnDisable() { if (previewStage != null) previewStage.Release(this); close = null; hasModel = false; mouseRotating = gamepadRotating = false; }
        private void OnDestroy()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(Close);
            if (readButton != null) readButton.onClick.RemoveListener(ToggleText);
        }
    }
}
