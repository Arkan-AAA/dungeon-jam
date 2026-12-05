using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Переход между сценами через чёрное: затемнить, загрузить, проявить.</summary>
    public class ScreenFader : MonoBehaviour
    {
        private static ScreenFader instance;
        private CanvasGroup group;
        private bool busy;

        public static bool IsBusy => instance != null && instance.busy;

        /// <summary>Загрузить сцену с затемнением. Сцены нет в Build Settings — false, ничего не делает.</summary>
        public static bool LoadScene(string scene, float fadeOut = 0.8f, float fadeIn = 0.8f)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"[ScreenFader] сцена {scene} не в Build Settings");
                return false;
            }
            Ensure();
            if (instance.busy) return true;
            instance.StartCoroutine(instance.Run(scene, fadeOut, fadeIn));
            return true;
        }

        /// <summary>Плавно затемнить экран, не меняя сцену.</summary>
        public static void FadeToBlack(float seconds = 1f)
        {
            Ensure();
            if (instance.busy) return;
            instance.StartCoroutine(instance.FadeAndCall(1f, seconds));
        }

        /// <summary>Плавно вернуть экран из чёрного.</summary>
        public static void FadeFromBlack(float seconds = 1f)
        {
            Ensure();
            if (instance.busy) return;
            instance.StartCoroutine(instance.FadeAndCall(0f, seconds));
        }

        private IEnumerator FadeAndCall(float target, float duration)
        {
            busy = true;
            group.blocksRaycasts = target > 0.5f;
            yield return Fade(group.alpha, target, duration);
            group.blocksRaycasts = false;
            busy = false;
        }

        private static void Ensure()
        {
            if (instance != null) return;
            var canvas = UiKit.CreateCanvas("[ScreenFader]", 1000);
            DontDestroyOnLoad(canvas.gameObject);
            var black = UiKit.Solid("Black", canvas.transform, Color.black);
            UiKit.Stretch(black.rectTransform);
            instance = canvas.gameObject.AddComponent<ScreenFader>();
            instance.group = canvas.gameObject.AddComponent<CanvasGroup>();
            instance.group.alpha = 0f;
            instance.group.blocksRaycasts = false;
        }

        private IEnumerator Run(string scene, float fadeOut, float fadeIn)
        {
            busy = true;
            group.blocksRaycasts = true;
            yield return Fade(group.alpha, 1f, fadeOut);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            var op = SceneManager.LoadSceneAsync(scene);
            while (op != null && !op.isDone) yield return null;
            yield return null;   // кадр на Start() новой сцены
            group.blocksRaycasts = false;
            busy = false;
            yield return Fade(1f, 0f, fadeIn);
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
