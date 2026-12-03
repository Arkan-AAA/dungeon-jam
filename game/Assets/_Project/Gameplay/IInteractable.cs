using UnityEngine;

namespace DeepBelow.Gameplay
{
    /// <summary>Всё, с чем игрок взаимодействует клавишей E (TECH §3).</summary>
    public interface IInteractable
    {
        /// <summary>id строки подсказки из JSON, например "ui_prompt_open". Текст в C# не хранится.</summary>
        string Prompt { get; }
        bool CanInteract(GameObject actor);
        void Interact(GameObject actor);
    }
}
