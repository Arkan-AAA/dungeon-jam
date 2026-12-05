using DeepBelow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Субтитр: не больше двух строк, слова не рвутся (Text сам переносит по словам).
    /// Текст приходит снаружи (VoiceDirector) — в C# строк игры нет (ADR-002).
    /// Прячется по Hide() или по таймеру, если он задан.
    /// </summary>
    public class SubtitleUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text label;
        [Tooltip("0 — не скрывать по таймеру; скрывает вызывающий (конец реплики).")]
        [SerializeField] private float autoHideSeconds;

        private float hideAt = -1f;

        private void Awake()
        {
            if (panel == null) panel = gameObject;
            if (label != null)
            {
                label.font = UiTheme.Load().sans;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.verticalOverflow = VerticalWrapMode.Truncate;
            }
            Hide();
        }

        /// <summary>Показать субтитр. Пустая строка прячет его.</summary>
        public void Show(string text)
        {
            if (label == null || string.IsNullOrEmpty(text) || !GameSettings.Subtitles)
            {
                Hide();
                return;
            }
            label.text = text;
            if (panel != null) panel.SetActive(true);
            hideAt = autoHideSeconds > 0f ? Time.unscaledTime + autoHideSeconds : -1f;
        }

        /// <summary>Скрыть субтитр (конец реплики, пауза, финал).</summary>
        public void Hide()
        {
            if (label != null) label.text = string.Empty;
            if (panel != null) panel.SetActive(false);
            hideAt = -1f;
        }

        private void Update()
        {
            if (hideAt >= 0f && Time.unscaledTime >= hideAt) Hide();
        }
    }
}
