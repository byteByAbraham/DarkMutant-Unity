using System;
using UnityEngine;

namespace DarkMutant
{
    public enum ProgressRequirementKind
    {
        Key,
        Note,
        Flag,
        DoorUnlocked,
        DoorOpened,
        GeneratorActive
    }

    [Serializable]
    public sealed class ProgressRequirement
    {
        public ProgressRequirementKind kind;
        [Tooltip("ID exacto: por ejemplo key.demo.cabin o door.demo.power")]
        public string id;

        public bool IsSatisfied()
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            switch (kind)
            {
                case ProgressRequirementKind.Key: return GameProgress.HasKey(id);
                case ProgressRequirementKind.Note: return GameProgress.HasNote(id);
                case ProgressRequirementKind.Flag: return GameProgress.HasFlag(id);
                case ProgressRequirementKind.DoorUnlocked:
                    return GameProgress.HasFlag(GameProgress.DoorUnlockedFlag(id));
                case ProgressRequirementKind.DoorOpened:
                    return GameProgress.HasFlag(GameProgress.DoorOpenFlag(id));
                case ProgressRequirementKind.GeneratorActive:
                    return GameProgress.HasFlag(GeneratorInteractable.ActiveFlag(id));
                default: return false;
            }
        }
    }

    [Serializable]
    public sealed class ProgressionStep
    {
        [Tooltip("ID estable, unico dentro de la secuencia. No lo cambies tras publicar guardados.")]
        public string id;
        [TextArea(1, 3)] public string objective;
        [Tooltip("Todas las condiciones se deben cumplir. Sin condiciones, es un objetivo final permanente.")]
        public ProgressRequirement[] requirements = new ProgressRequirement[0];
    }

    /// Cada objetivo completado tiene una bandera permanente: evita retroceder si una puerta se vuelve a cerrar.
    /// Solo debe existir un director ACTIVO por escena jugable.
    [DisallowMultipleComponent]
    public sealed class ProgressionDirector : MonoBehaviour
    {
        [SerializeField] private string campaignId = "demo";
        [SerializeField] private ProgressionStep[] steps = new ProgressionStep[0];
        [SerializeField] private bool controlObjectiveText = true;
        [SerializeField] private bool announceCompletedSteps = false;

        private bool dirty = true;
        private int currentIndex = -1;
        private string currentObjective = "";

        public int CurrentStepIndex => currentIndex;
        public string CurrentObjective => currentObjective;
        public int TotalSteps => steps == null ? 0 : steps.Length;

        private string CompletedFlag(string stepId)
        {
            return "progression.done:" + campaignId + ":" + stepId;
        }

        private void OnEnable()
        {
            GameProgress.Changed += MarkDirty;
            GameProgress.Restored += MarkDirty;
            dirty = true;
        }

        private void OnDisable()
        {
            GameProgress.Changed -= MarkDirty;
            GameProgress.Restored -= MarkDirty;
        }

        private void MarkDirty() { dirty = true; }

        private void LateUpdate()
        {
            // Otros interactuables pueden establecer un objetivo al recoger objetos.
            // Reconciliarlo en LateUpdate impide que ese texto sobrescriba la secuencia.
            if (!dirty && (!controlObjectiveText || GameProgress.Objective == currentObjective)) return;
            dirty = false;
            Evaluate();
        }

        private void Evaluate()
        {
            if (steps == null || steps.Length == 0) return;
            int index = 0;

            while (index < steps.Length)
            {
                ProgressionStep step = steps[index];
                if (step == null || string.IsNullOrWhiteSpace(step.id)) break;

                string flag = CompletedFlag(step.id);
                if (GameProgress.HasFlag(flag)) { index++; continue; }
                if (!RequirementsSatisfied(step.requirements)) break;

                GameProgress.SetFlag(flag);
                if (announceCompletedSteps && currentIndex >= 0 && index >= currentIndex)
                    GameEvents.ShowMessage("Objetivo completado.");
                index++;
            }

            currentIndex = index;
            currentObjective = index < steps.Length && steps[index] != null
                ? (steps[index].objective ?? "")
                : "Secuencia completada.";

            if (controlObjectiveText && GameProgress.Objective != currentObjective)
                GameProgress.SetObjective(currentObjective);
        }

        private static bool RequirementsSatisfied(ProgressRequirement[] requirements)
        {
            // Los pasos sin requisitos son finales: se muestran, pero no se autocompletan.
            if (requirements == null || requirements.Length == 0) return false;
            foreach (ProgressRequirement requirement in requirements)
                if (requirement == null || !requirement.IsSatisfied()) return false;
            return true;
        }

        [ContextMenu("Depuración / Mostrar objetivo actual (Play Mode)")]
        private void DebugStep()
        {
            if (!Application.isPlaying) return;
            Debug.Log("[Dark Mutant] Progreso: paso " + currentIndex + "/" + TotalSteps + ": " + currentObjective, this);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(campaignId)) campaignId = "demo";
            if (steps == null) return;
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (ProgressionStep step in steps)
            {
                if (step == null || string.IsNullOrWhiteSpace(step.id)) continue;
                if (!ids.Add(step.id)) Debug.LogWarning("[Dark Mutant] ID de paso repetido: " + step.id, this);
            }
        }
#endif
    }
}
