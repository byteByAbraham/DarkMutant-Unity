using System.Collections;
using TMPro;
using UnityEngine;

namespace DarkMutant
{
    /// Al ganar (estado Victory, sin importar qué lo active), muestra una pantalla negra con
    /// "Continuará..." y después la desvanece para dejar ver la pantalla final con créditos y menú.
    [DisallowMultipleComponent]
    public sealed class PantallaContinuara : MonoBehaviour
    {
        [SerializeField] private CanvasGroup pantalla;
        [SerializeField] private TMP_Text texto;
        [SerializeField] private string mensaje = "Continuará...";
        [SerializeField, Min(0.5f)] private float segundosTexto = 3.5f;

        private bool mostrada;

        private void Awake()
        {
            if (pantalla == null) pantalla = GetComponent<CanvasGroup>();
            Ocultar();
        }

        private void OnEnable() => GameStateManager.StateChanged += AlCambiar;
        private void OnDisable() => GameStateManager.StateChanged -= AlCambiar;

        private void AlCambiar(GameState estado)
        {
            if (estado == GameState.Victory && !mostrada) { mostrada = true; StartCoroutine(Mostrar()); }
            else if (estado == GameState.Playing) { mostrada = false; StopAllCoroutines(); Ocultar(); }
        }

        private void Ocultar()
        {
            if (pantalla != null) { pantalla.alpha = 0f; pantalla.blocksRaycasts = false; pantalla.interactable = false; }
        }

        // El juego queda en pausa (timeScale 0) al ganar: todo va con tiempo sin escalar
        private IEnumerator Mostrar()
        {
            if (pantalla == null) yield break;
            if (texto != null) { texto.text = mensaje; texto.alpha = 0f; }
            pantalla.alpha = 1f;               // corte a negro inmediato, tapa la pantalla final
            pantalla.blocksRaycasts = true;
            yield return Esperar(0.6f);
            if (texto != null) yield return Fundir(a => texto.alpha = a, 0f, 1f, 1.6f);
            yield return Esperar(segundosTexto);
            if (texto != null) yield return Fundir(a => texto.alpha = a, 1f, 0f, 1f);
            yield return Fundir(a => pantalla.alpha = a, 1f, 0f, 1.2f);
            pantalla.blocksRaycasts = false;
        }

        private static IEnumerator Esperar(float s)
        {
            float t = 0f;
            while (t < s) { t += Time.unscaledDeltaTime; yield return null; }
        }

        private static IEnumerator Fundir(System.Action<float> aplicar, float desde, float hasta, float segundos)
        {
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / segundos;
                aplicar(Mathf.Lerp(desde, hasta, Mathf.Clamp01(t)));
                yield return null;
            }
        }
    }
}
