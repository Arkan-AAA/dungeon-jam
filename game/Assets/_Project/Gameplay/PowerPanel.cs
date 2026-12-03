using DeepBelow.Core;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Щиток: одно включение, ставит флаг. Предохранители добавит PowerPuzzle (TASK-031)
    /// через requiredFlag, сам щиток о них не знает.
    /// </summary>
    public class PowerPanel : MonoBehaviour, IInteractable
    {
        [SerializeField] private string promptId = "ui_prompt_use";
        [Tooltip("Пусто — включается сразу. Иначе нужен этот флаг.")]
        [SerializeField] private string requiredFlag;
        [SerializeField] private string flagOnUse = "power_on";
        [SerializeField] private UnityEvent onUsed;

        private bool used;

        public string Prompt => promptId;

        public bool CanInteract(GameObject actor)
        {
            if (used) return false;
            return string.IsNullOrEmpty(requiredFlag) || GameState.HasFlag(requiredFlag);
        }

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            used = true;
            if (!string.IsNullOrEmpty(flagOnUse)) GameState.SetFlag(flagOnUse);
            onUsed?.Invoke();
        }
    }
}
