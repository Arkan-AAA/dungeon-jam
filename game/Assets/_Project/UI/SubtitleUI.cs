using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Статическая обёртка для субтитров и текстов записок.</summary>
    public static class SubtitleUI
    {
        public static void Show(string text, float seconds = 3f) => UiOverlay.Current?.ShowSubtitle(text, seconds);
        public static void Hide() => UiOverlay.Current?.ShowSubtitle(string.Empty, 0.01f);
    }
}
