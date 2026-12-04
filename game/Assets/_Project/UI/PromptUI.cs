using System.Collections.Generic;
using DeepBelow.Gameplay;
using DeepBelow.Narrative;
using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Подсказка взаимодействия. Слушает PlayerInteractor.PromptChanged (id из IInteractable),
    /// а текст берёт из словаря, который снаружи заполняет ContentLoader из ui.json.
    /// В C# строк игры нет; неизвестный id — подсказка просто скрывается.
    /// </summary>
    public class PromptUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text label;
        [SerializeField] private PlayerInteractor interactor;
        [Tooltip("ВРЕМЕННО: читать ui.json самому. Выключить, когда ContentLoader начнёт отдавать строки (REQ-002/003).")]
        [SerializeField] private bool autoLoadFromStreamingAssets = true;

        private IDictionary<string, string> catalog;
        private float labelAlpha = 1f;

        private void Awake()
        {
            if (panel == null) panel = gameObject;
            if (label != null) labelAlpha = label.color.a;
            if (autoLoadFromStreamingAssets && catalog == null) catalog = LocalContent.LoadUi();
            Hide();
        }

        private void OnEnable()
        {
            if (interactor != null) interactor.PromptChanged += OnPromptChanged;
        }

        private void OnDisable()
        {
            if (interactor != null) interactor.PromptChanged -= OnPromptChanged;
        }

        /// <summary>Словарь id → текст подсказки (ui_prompt_*).</summary>
        public void Load(IDictionary<string, string> prompts) => catalog = prompts;

        private void OnPromptChanged(string promptId)
        {
            if (string.IsNullOrEmpty(promptId) || catalog == null || !catalog.TryGetValue(promptId, out string text))
            {
                Hide();
                return;
            }
            Show(text);
        }

        private void LateUpdate()
        {
            // Пока на экране кольцо удержания E — подсказка не перекрывает его.
            if (label != null)
            {
                var c = label.color;
                c.a = labelAlpha * (1f - HoldRingUI.Visibility);
                label.color = c;
            }
        }

        public void Show(string text)
        {
            if (label != null) label.text = text ?? string.Empty;
            if (panel != null) panel.SetActive(true);
        }

        public void Hide()
        {
            if (label != null) label.text = string.Empty;
            if (panel != null) panel.SetActive(false);
        }
    }
}
