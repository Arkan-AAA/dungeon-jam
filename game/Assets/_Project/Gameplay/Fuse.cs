using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>Предохранитель на полу Конторы. Подобранный уходит в PowerPuzzle.</summary>
    public class Fuse : MonoBehaviour, IInteractable
    {
        [SerializeField] private PowerPuzzle puzzle;
        [SerializeField] private string promptId = "ui_prompt_take";

        private bool taken;

        public string Prompt => promptId;

        public bool CanInteract(GameObject actor) => !taken && puzzle != null && !puzzle.IsPowered;

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            taken = true;
            puzzle.AddFuse();
            gameObject.SetActive(false);
        }

        /// <summary>Питание уже есть (загрузка сейва): предохранителя на полу быть не должно.</summary>
        internal void HideAsUsed()
        {
            taken = true;
            gameObject.SetActive(false);
        }
    }
}
