using System;
using System.Collections;
using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>
    /// Затемнение экрана через CanvasGroup. Время unscaled — работает и на паузе.
    /// Текстов здесь нет: экран финала (EndingUI) берёт их из endings.json.
    /// FadeIn — с чёрного к прозрачному, FadeOut — к чёрному.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class FadeUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float defaultSeconds = 0.6f;
        [Tooltip("Включить — сцена стартует из чёрного (alpha = 1).")]
        [SerializeField] private bool startOpaque;

        private Coroutine routine;

        public bool IsFading => routine != null;

        private void Awake()
        {
            if (group == null) group = GetComponent<CanvasGroup>();
            if (group == null)
            {
                enabled = false;
                return;
            }
            group.interactable = false;
            group.blocksRaycasts = false;
            group.alpha = startOpaque ? 1f : 0f;
        }

        public void FadeIn(float seconds = -1f) => StartFade(0f, seconds, null);

        public void FadeOut(float seconds = -1f) => StartFade(1f, seconds, null);

        public void FadeTo(float alpha, float seconds = -1f, Action onDone = null) =>
            StartFade(Mathf.Clamp01(alpha), seconds, onDone);

        private void StartFade(float target, float seconds, Action onDone)
        {
            if (group == null)
            {
                onDone?.Invoke();
                return;
            }
            if (routine != null) StopCoroutine(routine);

            float duration = seconds < 0f ? defaultSeconds : seconds;
            if (duration <= 0f)
            {
                group.alpha = target;
                routine = null;
                onDone?.Invoke();
                return;
            }
            routine = StartCoroutine(Fade(target, duration, onDone));
        }

        private IEnumerator Fade(float target, float duration, Action onDone)
        {
            float start = group.alpha;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            group.alpha = target;
            routine = null;
            onDone?.Invoke();
        }
    }
}
