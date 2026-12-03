using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Статическая обёртка для подсказок взаимодействия.</summary>
    public static class PromptUI
    {
        public static void Show(string text) => UiOverlay.Current?.ShowPrompt(text);
        public static void Hide() => UiOverlay.Current?.HidePrompt();
    }
}
