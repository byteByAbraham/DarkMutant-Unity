using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DarkMutant
{
    /// Entorno: efecto de subtítulos para el panel de diálogo (DialogueCanvas).
    /// - El texto aparece letra por letra con un pequeño sonido.
    /// - Espacio, E o clic: termina de escribir la línea; si ya terminó y solo hay "Continuar", avanza.
    /// - Teclas 1-9: eligen la respuesta con ese número.
    /// - La respuesta elegida se escribe como subtítulo de Vadrik antes de seguir la conversación.
    /// No modifica DialogueCanvas: solo observa el texto que muestra.
    [DisallowMultipleComponent]
    public sealed class SubtitulosDialogo : MonoBehaviour
    {
        [SerializeField] private TMP_Text cuerpo;
        [SerializeField] private Transform respuestas;
        [SerializeField] private TMP_Text indicacion;
        [SerializeField] private AudioSource fuenteAudio;
        [SerializeField] private AudioClip sonidoLetra;
        [SerializeField, Min(5f)] private float letrasPorSegundo = 42f;
        [SerializeField, Min(1)] private int sonidoCadaLetras = 2;
        [SerializeField, Range(0f, 1f)] private float volumen = 0.35f;

        [Header("Respuesta elegida como subtítulo")]
        [SerializeField] private TMP_Text hablante;
        [SerializeField] private string nombreJugador = "VADRIK";
        [Tooltip("Segundos que se queda la respuesta escrita antes de continuar (clic o E la adelanta).")]
        [SerializeField, Min(0f)] private float esperaRespuesta = 1.1f;

        private readonly HashSet<Button> envueltos = new HashSet<Button>();
        private bool eco;
        private bool adelantarEco;

        private CanvasGroup grupoRespuestas;
        private string ultimoTexto;
        private float visibles;
        private int total;
        private bool escribiendo;
        private int ultimoSonido;
        private float bloqueo;
        private float habilitarEn = float.MaxValue;

        private void Awake()
        {
            if (respuestas != null)
            {
                grupoRespuestas = respuestas.GetComponent<CanvasGroup>();
                if (grupoRespuestas == null) grupoRespuestas = respuestas.gameObject.AddComponent<CanvasGroup>();
            }
            if (fuenteAudio != null) { fuenteAudio.ignoreListenerPause = true; fuenteAudio.playOnAwake = false; }
        }

        private void OnEnable() { ultimoTexto = null; eco = false; adelantarEco = false; }

        private void OnDisable() { StopAllCoroutines(); eco = false; }

        private void Update()
        {
            if (cuerpo == null) return;
            if (cuerpo.text != ultimoTexto) Iniciar();

            float dt = Time.unscaledDeltaTime;
            if (escribiendo)
            {
                visibles += letrasPorSegundo * dt;
                int v = Mathf.Min(total, Mathf.FloorToInt(visibles));
                if (v != cuerpo.maxVisibleCharacters)
                {
                    cuerpo.maxVisibleCharacters = v;
                    if (v - ultimoSonido >= sonidoCadaLetras && v > 0 && v <= total && !EsEspacio(v - 1))
                    {
                        ultimoSonido = v;
                        Sonar();
                    }
                }
                if (v >= total) Terminar();
            }

            if (!escribiendo && grupoRespuestas != null && !grupoRespuestas.interactable && Time.unscaledTime >= habilitarEn)
                grupoRespuestas.interactable = true;

            Teclado();
        }

        private void Iniciar()
        {
            ultimoTexto = cuerpo.text;
            bloqueo = Time.unscaledTime + 0.25f; // la tecla o el clic que abrió/eligió no salta la línea nueva
            cuerpo.ForceMeshUpdate();
            total = cuerpo.textInfo.characterCount;
            visibles = 0f;
            ultimoSonido = 0;
            cuerpo.maxVisibleCharacters = 0;
            escribiendo = total > 0;
            MostrarRespuestas(!escribiendo);
        }

        private void Terminar()
        {
            escribiendo = false;
            cuerpo.maxVisibleCharacters = 99999;
            MostrarRespuestas(true);
        }

        private void MostrarRespuestas(bool mostrar)
        {
            if (eco) mostrar = false;
            if (grupoRespuestas != null)
            {
                grupoRespuestas.alpha = mostrar ? 1f : 0f;
                // Se habilitan un instante después: la tecla que terminó la línea no elige una respuesta
                grupoRespuestas.interactable = false;
                grupoRespuestas.blocksRaycasts = mostrar;
            }
            habilitarEn = mostrar ? Time.unscaledTime + 0.15f : float.MaxValue;
            if (indicacion != null) indicacion.alpha = mostrar ? 1f : 0.35f;
            if (mostrar) Numerar();
        }

        // "1. Continuar", "2. ..." para que el jugador vea qué tecla elige cada respuesta
        private void Numerar()
        {
            if (respuestas == null) return;
            int n = 0;
            foreach (Transform t in respuestas)
            {
                if (!t.gameObject.activeSelf) continue;
                TMP_Text l = t.GetComponentInChildren<TMP_Text>(true);
                n++;
                if (l == null) continue;
                string prefijo = n + ".  ";
                if (!l.text.StartsWith(prefijo)) l.text = prefijo + l.text;
                Envolver(t.GetComponent<Button>(), l, prefijo);
            }
        }

        // Cambia el clic de la respuesta: primero se escribe como línea de Vadrik y después
        // se ejecuta la acción original del DialogueCanvas (que avanza o cierra la conversación).
        private void Envolver(Button b, TMP_Text etiqueta, string prefijo)
        {
            if (b == null || !envueltos.Add(b)) return;
            envueltos.RemoveWhere(x => x == null); // botones de nodos anteriores ya destruidos
            Button.ButtonClickedEvent original = b.onClick;
            b.onClick = new Button.ButtonClickedEvent();
            b.onClick.AddListener(() =>
            {
                if (eco) return;
                string texto = etiqueta != null ? etiqueta.text : "";
                if (texto.StartsWith(prefijo)) texto = texto.Substring(prefijo.Length);
                texto = texto.Trim();
                if (string.IsNullOrEmpty(texto) || texto.ToLowerInvariant().StartsWith("continuar") || texto.ToLowerInvariant().StartsWith("cerrar"))
                {
                    original.Invoke();
                    return;
                }
                StartCoroutine(Eco(texto, original));
            });
        }

        private IEnumerator Eco(string texto, Button.ButtonClickedEvent original)
        {
            eco = true;
            adelantarEco = false;
            MostrarRespuestas(false);
            if (hablante != null) hablante.text = nombreJugador;
            cuerpo.text = "<i>" + texto + "</i>";
            yield return null;                          // Update detecta el texto nuevo y empieza a escribirlo
            while (escribiendo) yield return null;
            float fin = Time.unscaledTime + esperaRespuesta;
            while (Time.unscaledTime < fin && !adelantarEco) yield return null;
            eco = false;
            original.Invoke();
        }

        private void Teclado()
        {
            if (Time.unscaledTime < bloqueo) return;
            Keyboard k = Keyboard.current;
            Mouse m = Mouse.current;
            if (eco)
            {
                bool pulso = (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                             || (m != null && m.leftButton.wasPressedThisFrame);
                if (pulso) { if (escribiendo) Terminar(); else adelantarEco = true; }
                return;
            }
            bool saltar = (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                          || (m != null && m.leftButton.wasPressedThisFrame);
            if (escribiendo)
            {
                if (saltar) Terminar();
                return;
            }
            if (grupoRespuestas != null && !grupoRespuestas.interactable) return;
            // Línea terminada con una sola respuesta: E (o Espacio sin botón seleccionado) avanza.
            // Espacio/Enter con un botón seleccionado ya lo resuelve el EventSystem (Submit).
            bool sinSeleccion = UnityEngine.EventSystems.EventSystem.current == null
                                || UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject == null;
            if (k != null && (k.eKey.wasPressedThisFrame || (sinSeleccion && k.spaceKey.wasPressedThisFrame)))
            {
                Button unica = null; int activas = 0;
                if (respuestas != null)
                    foreach (Transform t in respuestas)
                        if (t.gameObject.activeSelf && t.TryGetComponent(out Button b)) { activas++; unica = b; }
                if (activas == 1) { unica.onClick.Invoke(); return; }
            }
            if (k == null || respuestas == null) return;
            for (int i = 0; i < 9; i++)
            {
                var tecla = k[Key.Digit1 + i];
                var tecladoNum = k[Key.Numpad1 + i];
                if (!tecla.wasPressedThisFrame && !tecladoNum.wasPressedThisFrame) continue;
                int n = 0;
                foreach (Transform t in respuestas)
                {
                    if (!t.gameObject.activeSelf) continue;
                    if (n++ == i && t.TryGetComponent(out Button b) && b.interactable) { b.onClick.Invoke(); return; }
                }
            }
        }

        private bool EsEspacio(int indice)
        {
            if (indice < 0 || indice >= cuerpo.textInfo.characterCount) return true;
            char c = cuerpo.textInfo.characterInfo[indice].character;
            return char.IsWhiteSpace(c) || char.IsPunctuation(c);
        }

        private void Sonar()
        {
            if (fuenteAudio == null || sonidoLetra == null) return;
            fuenteAudio.pitch = Random.Range(0.92f, 1.12f);
            fuenteAudio.PlayOneShot(sonidoLetra, volumen);
        }
    }
}
