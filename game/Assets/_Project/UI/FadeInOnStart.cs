using System.Collections;
using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Затемнение, которое плавно рассеивается при старте сцены.</summary>
    public class FadeInOnStart : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float duration = 1.2f;

        private IEnumerator Start()
        {
            if (group == null) yield break;
            group.alpha = 1f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(1f, 0f, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = 0f;
        }
    }
}
