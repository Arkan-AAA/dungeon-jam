using DeepBelow.Core;
using DeepBelow.UI;
using UnityEngine;
using UnityEngine.Events;

namespace DeepBelow.Gameplay
{
    /// <summary>
    /// Записка. Текст живёт в notes.json (AI-3); здесь только id и флаг.
    /// Окно чтения подключается в сцене через onRead.
    /// </summary>
    public class Note : MonoBehaviour, IInteractable
    {
        [SerializeField] private string noteId = "z1_note_01";
        [SerializeField] private string promptId = "ui_prompt_read";
        [Tooltip("Флаг из GLOSSARY, например read_note_1. Пусто — флаг не ставится.")]
        [SerializeField] private string flagOnRead;
        [SerializeField] private UnityEvent<string> onRead;

        public string Prompt => promptId;

        // Перечитывать записку можно сколько угодно; флаг ставится один раз сам по себе.
        public bool CanInteract(GameObject actor) => !string.IsNullOrEmpty(noteId);

        public void Interact(GameObject actor)
        {
            if (!string.IsNullOrEmpty(flagOnRead)) GameState.SetFlag(flagOnRead);
            onRead?.Invoke(noteId);
            UiOverlay.Current?.ShowNote(noteId);
        }
    }
}
