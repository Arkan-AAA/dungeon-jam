using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>
    /// Шкала удержания у алтарей (GAME_DESIGN §2.8, §6): полоса 3 секунды, без текста.
    /// Получает прогресс 0..1 из EndingChoice.onHoldProgress. Ширина заливки — через якоря,
    /// поэтому спрайт не нужен.
    /// </summary>
    public class HoldBarUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform fill;

        private void Awake() => SetProgress(0f);

        public void SetProgress(float progress)
        {
            progress = Mathf.Clamp01(progress);
            if (group != null) group.alpha = progress > 0.001f ? 1f : 0f;
            if (fill != null)
            {
                fill.anchorMin = new Vector2(0f, 0f);
                fill.anchorMax = new Vector2(progress, 1f);
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
            }
        }
    }
}
