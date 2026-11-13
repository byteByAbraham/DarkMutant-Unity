using UnityEngine;

namespace DarkMutant
{
    /// Entorno: mensajes en pantalla según lo que hace la criatura.
    /// Al empezar a perseguir avisa que hay que esconderse; si la persecución sigue, insiste;
    /// cuando la criatura pierde al jugador, lo dice. Solo lee CreatureAI.State.
    [DisallowMultipleComponent]
    public sealed class AvisosCriatura : MonoBehaviour
    {
        [SerializeField] private CreatureAI criatura;
        [SerializeField] private string alVerte = "¡Jereth te vio! ¡Escóndete para que no te atrape!";
        [SerializeField] private string insistir = "¡Corre! Busca un escondite: un contenedor, una leñera o una cabaña.";
        [SerializeField] private string alPerderte = "Te perdió de vista... no hagas ruido.";
        [SerializeField] private string alEsconderte = "No te muevas. Espera a que se aleje.";
        [SerializeField, Min(1f)] private float segundosParaInsistir = 7f;
        [SerializeField, Min(1f)] private float esperaEntreAvisos = 12f;

        private CreatureState anterior;
        private float inicioPersecucion;
        private float ultimoAviso = -999f;
        private bool insistio;
        private bool avisoEscondido;

        private void Awake()
        {
            if (criatura == null) criatura = GetComponent<CreatureAI>();
            if (criatura != null) anterior = criatura.State;
        }

        private void Update()
        {
            if (criatura == null) return;
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Playing) return;

            CreatureState s = criatura.State;
            bool escondido = PlayerRig.Instance != null && PlayerRig.Instance.Hiding != null && PlayerRig.Instance.Hiding.IsHidden;

            if (s == CreatureState.Chase && anterior != CreatureState.Chase)
            {
                inicioPersecucion = Time.time;
                insistio = false;
                avisoEscondido = false;
                if (Time.time - ultimoAviso >= esperaEntreAvisos) Avisar(alVerte);
            }
            else if (s == CreatureState.Chase)
            {
                if (escondido && !avisoEscondido) { avisoEscondido = true; Avisar(alEsconderte); }
                else if (!escondido && !insistio && Time.time - inicioPersecucion >= segundosParaInsistir)
                {
                    insistio = true;
                    Avisar(insistir);
                }
            }
            else if (anterior == CreatureState.Chase && s != CreatureState.Captured)
            {
                Avisar(alPerderte);
            }
            anterior = s;
        }

        private void Avisar(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return;
            ultimoAviso = Time.time;
            GameEvents.ShowMessage(texto);
        }
    }
}
