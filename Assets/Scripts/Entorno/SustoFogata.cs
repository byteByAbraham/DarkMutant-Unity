using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

namespace DarkMutant
{
    /// Al terminar el diálogo con el "niño" de la fogata, Jereth aparece en su lugar con un jumpscare
    /// (sin matar al jugador) y en ese instante empieza a perseguirlo.
    [DisallowMultipleComponent]
    public sealed class SustoFogata : MonoBehaviour
    {
        [SerializeField] private string banderaFinDialogo = "event.fogata.finished";
        [SerializeField] private string banderaHecho = "event.fogata.susto";
        [SerializeField] private CreatureAI criatura;
        [SerializeField] private JumpscareNoLetal susto;
        [Tooltip("Donde estaba el niño. La criatura aparece aquí (un poco más atrás para dar ventaja al jugador).")]
        [SerializeField] private Transform puntoAparicion;
        [SerializeField] private GameObject[] ocultar = new GameObject[0];
        [SerializeField, Min(0f)] private float espera = 0.35f;
        [SerializeField, Min(0.3f)] private float duracionSusto = 1.5f;
        [SerializeField, Min(0f)] private float ventaja = 6f;
        [Tooltip("Segundos que Jereth se queda mirando antes de perseguir (tiempo para reaccionar).")]
        [SerializeField, Min(0f)] private float graciaAntesDePerseguir = 1.2f;
        [SerializeField] private string mensaje = "¡Era Jereth! ¡Corre y escóndete!";

        private bool enCurso;

        private void Update()
        {
            if (enCurso || criatura == null || susto == null) return;
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Playing) return;
            if (!GameProgress.HasFlag(banderaFinDialogo) || GameProgress.HasFlag(banderaHecho)) return;
            StartCoroutine(Secuencia());
        }

        public void Probar() { if (!enCurso) StartCoroutine(Secuencia()); }

        private IEnumerator Secuencia()
        {
            enCurso = true;
            GameProgress.SetFlag(banderaHecho);
            yield return new WaitForSeconds(espera);
            foreach (GameObject g in ocultar) if (g != null) g.SetActive(false);

            PlayerRig rig = PlayerRig.Instance;
            Vector3 jugador = rig != null ? rig.transform.position : transform.position;
            Vector3 origen = puntoAparicion != null ? puntoAparicion.position : transform.position;
            Vector3 lejos = origen - jugador; lejos.y = 0f;
            Vector3 lugar = origen + (lejos.sqrMagnitude > 0.01f ? lejos.normalized : Vector3.forward) * ventaja;
            if (NavMesh.SamplePosition(lugar, out NavMeshHit h, 4f, NavMesh.AllAreas)) lugar = h.position;

            // La IA se pausa durante el susto para que no capture al jugador
            criatura.enabled = false;
            NavMeshAgent agente = criatura.GetComponent<NavMeshAgent>();
            if (agente != null && agente.enabled) { agente.Warp(lugar); if (agente.isOnNavMesh) agente.isStopped = true; }
            else criatura.transform.position = lugar;
            Vector3 mira = jugador - lugar; mira.y = 0f;
            if (mira.sqrMagnitude > 0.01f) criatura.transform.rotation = Quaternion.LookRotation(mira.normalized, Vector3.up);

            yield return susto.Reproducir(duracionSusto, false, true);
            if (!string.IsNullOrWhiteSpace(mensaje)) GameEvents.ShowMessage(mensaje);
            yield return new WaitForSeconds(graciaAntesDePerseguir);

            criatura.enabled = true;
            Perseguir(criatura, rig != null ? rig.transform.position : jugador);
            enCurso = false;
        }

        /// Pone a la criatura en persecución hacia la posición del jugador.
        public static void Perseguir(CreatureAI ia, Vector3 objetivo)
        {
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(CreatureAI).GetField("lastKnownPosition", F)?.SetValue(ia, objetivo);
            NavMeshAgent a = ia.GetComponent<NavMeshAgent>();
            if (a == null || !a.isActiveAndEnabled || !a.isOnNavMesh) return;
            a.isStopped = false;
            typeof(CreatureAI).GetMethod("EnterChase", F)?.Invoke(ia, null);
        }
    }
}
