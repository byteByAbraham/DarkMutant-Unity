using System;
using UnityEngine;

namespace DarkMutant
{
    [Serializable]
    public sealed class DialogueChoice
    {
        [TextArea(1, 2)] public string text = "Continuar";
        [Tooltip("Indice de la siguiente linea. -1 finaliza la conversacion.")]
        public int nextNode = -1;
        [Tooltip("Si no esta vacio, muestra la respuesta solo si existe esta bandera.")]
        public string requiredFlag;
        [Tooltip("Si no esta vacio, oculta la respuesta cuando ya exista esta bandera.")]
        public string hiddenIfFlag;
        [Tooltip("Bandera permanente que se registra al elegir esta respuesta.")]
        public string setFlag;
    }

    [Serializable]
    public sealed class DialogueNode
    {
        public string speaker = "DESCONOCIDO";
        [TextArea(3, 8)] public string text;
        public DialogueChoice[] choices = new DialogueChoice[0];
    }

    /// <summary>Objeto del mundo que abre una conversacion. Usa PlayerInteractor y GameProgress.</summary>
    [DisallowMultipleComponent]
    public sealed class ConversationInteractable : Interactable
    {
        [Header("Conversacion")]
        [SerializeField] private string conversationId = "demo.encounter";
        [SerializeField] private bool onlyOnce;
        [SerializeField] private string requiredFlag;
        [SerializeField] private string flagOnFinish;
        [SerializeField] private DialogueNode[] nodes = new DialogueNode[0];

        public string ConversationId => conversationId;
        public DialogueNode[] Nodes => nodes;
        public string FinishedFlag => string.IsNullOrWhiteSpace(flagOnFinish)
            ? "dialogue.finished:" + conversationId
            : flagOnFinish.Trim();

        public override string Prompt => prompt;

        public override bool CanInteract(PlayerRig player, out string failMessage)
        {
            failMessage = null;
            if (GameStateManager.Instance == null || GameStateManager.Instance.State != GameState.Playing)
                return false;
            if (!string.IsNullOrWhiteSpace(requiredFlag) && !GameProgress.HasFlag(requiredFlag))
            {
                failMessage = "Todavia no puedes iniciar esta conversacion.";
                return false;
            }
            if (onlyOnce && GameProgress.HasFlag(FinishedFlag))
            {
                failMessage = "Ya has terminado esta conversacion.";
                return false;
            }
            if (nodes == null || nodes.Length == 0)
            {
                failMessage = "Esta conversacion no tiene contenido.";
                return false;
            }
            if (DialogueCanvas.Instance == null)
            {
                failMessage = "No se encontro DialogueCanvas en la escena.";
                return false;
            }
            return true;
        }

        public override void Interact(PlayerRig player)
        {
            if (!CanInteract(player, out string error))
            {
                if (!string.IsNullOrEmpty(error)) GameEvents.ShowMessage(error);
                return;
            }
            DialogueCanvas.Instance.Open(this);
        }

        public void Complete()
        {
            GameProgress.SetFlag(FinishedFlag);
        }
    }
}
