using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace DarkMutant
{
    /// Entorno: acciones que ocurren cuando termina una conversación (ConversationInteractable).
    /// Fogata: lanza el jumpscare (evento), desaparece el niño y Vadrik reacciona.
    /// Cooper: reproduce su animación de muerte y ya no se puede volver a hablar con él.
    [DisallowMultipleComponent]
    public sealed class EventoTrasDialogo : MonoBehaviour
    {
        [SerializeField] private ConversationInteractable conversacion;

        [Header("Al terminar")]
        [Tooltip("Aquí se conecta el jumpscare (u otra acción) cuando exista.")]
        [SerializeField] private UnityEvent alTerminar = new UnityEvent();
        [SerializeField, Min(0f)] private float retraso = 0.6f;
        [Tooltip("Objetos que se ocultan (por ejemplo, el niño de la alucinación).")]
        [SerializeField] private GameObject[] ocultar = new GameObject[0];
        [Tooltip("Colliders que se desactivan junto con lo oculto (para no chocar con algo invisible).")]
        [SerializeField] private Collider[] collidersAQuitar = new Collider[0];
        [SerializeField] private Animator animator;
        [SerializeField] private string triggerAnimacion = "";
        [Tooltip("Estado del Animator que se muestra al cargar una partida donde esto ya ocurrió.")]
        [SerializeField] private string estadoFinal = "";
        [SerializeField] private bool desactivarConversacion = true;

        [Header("Reacción de Vadrik (mensajes en pantalla)")]
        [SerializeField] private string[] mensajes = new string[0];
        [SerializeField, Min(0.5f)] private float intervaloMensajes = 3f;

        private bool procesado;

        private string Flag => conversacion != null ? conversacion.FinishedFlag : null;

        private void Awake()
        {
            if (conversacion == null) conversacion = GetComponent<ConversationInteractable>();
        }

        private void OnEnable()
        {
            GameProgress.Changed += Revisar;
            GameProgress.Restored += AlRestaurar;
        }

        private void OnDisable()
        {
            GameProgress.Changed -= Revisar;
            GameProgress.Restored -= AlRestaurar;
        }

        private void Start()
        {
            if (Flag != null && GameProgress.HasFlag(Flag)) AplicarEstadoFinal();
        }

        private void Revisar()
        {
            if (procesado || Flag == null || !GameProgress.HasFlag(Flag)) return;
            procesado = true;
            StartCoroutine(Secuencia());
        }

        private void AlRestaurar()
        {
            StopAllCoroutines();
            procesado = false;
            Ocultar(false);
            if (conversacion != null) conversacion.enabled = true;
            if (Flag != null && GameProgress.HasFlag(Flag)) AplicarEstadoFinal();
        }

        private IEnumerator Secuencia()
        {
            alTerminar?.Invoke();
            if (animator != null && !string.IsNullOrEmpty(triggerAnimacion)) animator.SetTrigger(triggerAnimacion);
            if (desactivarConversacion && conversacion != null) conversacion.enabled = false;
            if (retraso > 0f) yield return new WaitForSeconds(retraso);
            Ocultar(true);
            foreach (string m in mensajes)
            {
                if (string.IsNullOrWhiteSpace(m)) continue;
                GameEvents.ShowMessage(m);
                yield return new WaitForSeconds(intervaloMensajes);
            }
        }

        private void Ocultar(bool ocultarlos)
        {
            foreach (GameObject g in ocultar) if (g != null) g.SetActive(!ocultarlos);
            foreach (Collider c in collidersAQuitar) if (c != null) c.enabled = !ocultarlos;
        }

        private void AplicarEstadoFinal()
        {
            procesado = true;
            Ocultar(true);
            if (desactivarConversacion && conversacion != null) conversacion.enabled = false;
            if (animator != null && !string.IsNullOrEmpty(estadoFinal)) animator.Play(estadoFinal, 0, 1f);
        }
    }
}
