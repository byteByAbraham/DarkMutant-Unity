using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarkMutant
{
    /// Introducción tipo libro: el jugador pasa las páginas del cómic con clic (o Espacio / →),
    /// puede regresar (clic derecho / ←) y omitir todo (botón "Omitir" o Esc).
    /// La página actual gira sobre su lomo izquierdo para dejar ver la siguiente.
    [DisallowMultipleComponent]
    public sealed class IntroComic : MonoBehaviour
    {
        [Header("Páginas (en orden)")]
        [SerializeField] private Sprite[] paginas = new Sprite[0];

        [Header("Referencias del overlay")]
        [SerializeField] private CanvasGroup grupo;
        [SerializeField] private Image paginaFrente;
        [SerializeField] private Image paginaFondo;
        [SerializeField] private Image sombraGiro;
        [SerializeField] private TMP_Text contador;
        [SerializeField] private TMP_Text indicacion;
        [SerializeField] private Button botonOmitir;
        [SerializeField] private Button botonSiguiente;

        [Header("Sonido")]
        [SerializeField] private AudioSource fuente;
        [SerializeField] private AudioClip sonidoPagina;
        [SerializeField, Range(0f, 1f)] private float volumen = 0.8f;

        [Header("Tiempos")]
        [SerializeField, Min(0.1f)] private float fundido = 0.6f;
        [SerializeField, Min(0.1f)] private float giro = 0.55f;

        private Action alTerminar;
        private GameObject seleccionPrevia;
        private int indice;
        private bool reproduciendo;
        private bool animando;
        private float bloqueo;

        public bool IsPlaying => reproduciendo;
        public bool HasPages => paginas != null && paginas.Length > 0 && paginaFrente != null;

        public bool TryPlay(Action completed, GameObject selectionAfter = null)
        {
            if (reproduciendo || !HasPages) return false;
            alTerminar = completed;
            seleccionPrevia = selectionAfter;
            reproduciendo = true;
            animando = false;
            indice = 0;
            gameObject.SetActive(true);
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (botonOmitir != null) { botonOmitir.onClick.RemoveListener(Omitir); botonOmitir.onClick.AddListener(Omitir); }
            if (botonSiguiente != null) { botonSiguiente.onClick.RemoveListener(Siguiente); botonSiguiente.onClick.AddListener(Siguiente); }
            if (fuente != null) fuente.ignoreListenerPause = true;
            MostrarPagina(0);
            if (paginaFondo != null) paginaFondo.enabled = false;
            if (sombraGiro != null) sombraGiro.color = new Color(0, 0, 0, 0);
            StartCoroutine(Fundir(0f, 1f, null));
            bloqueo = Time.unscaledTime + 0.6f; // la tecla o el clic que abrió el cómic no pasa la primera página
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            return true;
        }

        public void CancelWithoutStarting()
        {
            StopAllCoroutines();
            reproduciendo = false;
            animando = false;
            alTerminar = null;
            if (grupo != null) grupo.alpha = 0f;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!reproduciendo || animando || Time.unscaledTime < bloqueo) return;
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            Gamepad g = Gamepad.current;
            if ((k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame)) { Omitir(); return; }
            bool atras = (k != null && (k.leftArrowKey.wasPressedThisFrame || k.backspaceKey.wasPressedThisFrame))
                         || (m != null && m.rightButton.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
            bool adelante = (k != null && (k.spaceKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                            || (g != null && g.buttonSouth.wasPressedThisFrame);
            // El clic izquierdo lo maneja el botón invisible de pantalla completa (así no choca con "Omitir").
            if (atras) Anterior();
            else if (adelante) Siguiente();
        }

        public void Siguiente()
        {
            if (!reproduciendo || animando || Time.unscaledTime < bloqueo) return;
            if (indice >= paginas.Length - 1) { StartCoroutine(Terminar()); return; }
            StartCoroutine(Girar(indice + 1, true));
        }

        public void Anterior()
        {
            if (!reproduciendo || animando || indice <= 0) return;
            StartCoroutine(Girar(indice - 1, false));
        }

        public void Omitir()
        {
            if (!reproduciendo || animando) return;
            StartCoroutine(Terminar());
        }

        private void MostrarPagina(int i)
        {
            indice = i;
            paginaFrente.sprite = paginas[i];
            paginaFrente.rectTransform.localScale = Vector3.one;
            paginaFrente.color = Color.white;
            if (contador != null) contador.text = (i + 1) + " / " + paginas.Length;
            if (indicacion != null)
                indicacion.text = i >= paginas.Length - 1
                    ? "Clic para comenzar"
                    : (i == 0 ? "Clic para pasar la página" : "Clic: siguiente   ·   Clic derecho: anterior");
        }

        // Adelante: la página actual gira hacia la izquierda sobre su lomo y descubre la siguiente.
        // Atrás: la página anterior vuelve desde la izquierda y tapa la actual.
        private IEnumerator Girar(int destino, bool adelante)
        {
            animando = true;
            Sonar();
            RectTransform frente = paginaFrente.rectTransform;
            if (paginaFondo != null)
            {
                paginaFondo.enabled = true;
                paginaFondo.sprite = adelante ? paginas[destino] : paginas[indice];
            }
            if (!adelante) paginaFrente.sprite = paginas[destino];

            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / giro;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                float escala = adelante ? 1f - k : k;               // 1 → 0 al pasar, 0 → 1 al regresar
                frente.localScale = new Vector3(Mathf.Max(0.0001f, escala), 1f, 1f);
                float sombra = Mathf.Sin(escala * Mathf.PI) * 0.55f; // más sombra a mitad del giro
                paginaFrente.color = Color.Lerp(Color.white, new Color(0.55f, 0.5f, 0.45f), sombra);
                if (sombraGiro != null) sombraGiro.color = new Color(0, 0, 0, sombra * 0.8f);
                yield return null;
            }
            if (paginaFondo != null) paginaFondo.enabled = false;
            if (sombraGiro != null) sombraGiro.color = new Color(0, 0, 0, 0);
            MostrarPagina(destino);
            bloqueo = Time.unscaledTime + 0.15f;
            animando = false;
        }

        private IEnumerator Terminar()
        {
            animando = true;
            yield return Fundir(1f, 0f, null);
            Action callback = alTerminar;
            reproduciendo = false;
            animando = false;
            alTerminar = null;
            gameObject.SetActive(false);
            if (EventSystem.current != null && seleccionPrevia != null && seleccionPrevia.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(seleccionPrevia);
            callback?.Invoke();
        }

        private IEnumerator Fundir(float desde, float hasta, Action fin)
        {
            if (grupo == null) { fin?.Invoke(); yield break; }
            float t = 0f;
            grupo.alpha = desde;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / fundido;
                grupo.alpha = Mathf.Lerp(desde, hasta, Mathf.Clamp01(t));
                yield return null;
            }
            fin?.Invoke();
        }

        private void Sonar()
        {
            if (fuente == null || sonidoPagina == null) return;
            fuente.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
            fuente.PlayOneShot(sonidoPagina, volumen);
        }

        private void OnDisable()
        {
            if (botonOmitir != null) botonOmitir.onClick.RemoveListener(Omitir);
            if (botonSiguiente != null) botonSiguiente.onClick.RemoveListener(Siguiente);
        }
    }
}
