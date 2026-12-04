using System.Collections;
using DeepBelow.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DeepBelow.UI
{
    /// <summary>
    /// Интро (SC_Intro): видео StreamingAssets/intro.mp4 — пять кадров пролога, рассказчик,
    /// звонок и «Малыш. Я здесь.» (STORY §8.1). Звук видео идёт через AudioSource, поэтому
    /// подчиняется общей громкости. Удержание пробела/Esc/Enter/кнопки мыши — пропуск.
    /// В конце — Штольня через затемнение.
    /// </summary>
    public class IntroVideoController : MonoBehaviour
    {
        [SerializeField] private string nextScene = "SC_Zone1_Mine";
        [SerializeField] private string fileName = "intro.mp4";
        [Tooltip("Если видео не загрузилось — ждать столько секунд и перейти.")]
        [SerializeField] private float fallbackSeconds = 5f;
        [Tooltip("Сколько держать клавишу для пропуска.")]
        [SerializeField] private float holdToSkip = 1f;

        private VideoPlayer vp;
        private AudioSource audioOut;
        private bool finished;
        private float hold;
        private float hintUntil;
        private CanvasGroup hintGroup;
        private Image hintFill;

        private void Awake()
        {
            // Старый пролог играл mus_intro отдельно — в новом видео музыка уже есть.
            foreach (var cue in FindObjectsByType<SceneAudioCue>(FindObjectsSortMode.None)) cue.enabled = false;

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            BuildHint();

            vp = GetComponent<VideoPlayer>();
            if (vp == null) { StartCoroutine(Fallback(fallbackSeconds)); return; }

            audioOut = GetComponent<AudioSource>();
            if (audioOut == null) audioOut = gameObject.AddComponent<AudioSource>();
            audioOut.playOnAwake = false;
            audioOut.spatialBlend = 0f;
            audioOut.volume = 1f;

            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.source = VideoSource.Url;
            vp.url = System.IO.Path.Combine(Application.streamingAssetsPath, fileName);
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.controlledAudioTrackCount = 1;
            vp.EnableAudioTrack(0, true);
            vp.SetTargetAudioSource(0, audioOut);

            vp.loopPointReached += _ => Finish(0.4f);
            vp.errorReceived += (p, msg) =>
            {
                Debug.LogError("[IntroVideo] " + msg);
                StartCoroutine(Fallback(fallbackSeconds));
            };
            vp.prepareCompleted += p => p.Play();
        }

        private void Start()
        {
            if (vp == null) return;
            vp.Prepare();
            StartCoroutine(Watchdog());
            hintUntil = Time.unscaledTime + 4f;   // подсказку про пропуск показываем в начале
        }

        /// <summary>Видео так и не пошло (нет файла, кодек) — не держим игрока на чёрном экране.</summary>
        private IEnumerator Watchdog()
        {
            yield return new WaitForSecondsRealtime(10f);
            if (!finished && (vp == null || !vp.isPlaying) && (vp == null || vp.frame <= 0))
            {
                Debug.LogError("[IntroVideo] видео не запустилось за 10 с, переходим дальше");
                Finish(0.4f);
            }
        }

        private void Update()
        {
            if (finished) return;

            bool held = SkipHeld();
            if (AnyPressed()) hintUntil = Time.unscaledTime + 2.5f;
            hold = held ? hold + Time.unscaledDeltaTime : Mathf.Max(0f, hold - Time.unscaledDeltaTime * 2f);
            if (hintFill != null) hintFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hold / holdToSkip), 1f);
            if (hintGroup != null)
            {
                float target = held || Time.unscaledTime < hintUntil ? 1f : 0f;
                hintGroup.alpha = Mathf.MoveTowards(hintGroup.alpha, target, Time.unscaledDeltaTime * 3f);
            }
            if (hold >= holdToSkip) Finish(0.8f);
        }

        private static bool SkipHeld()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed || kb.enterKey.isPressed)) return true;
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed) return true;
            var pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.isPressed || pad.startButton.isPressed);
        }

        private static bool AnyPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.anyKey.wasPressedThisFrame) return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.wasPressedThisFrame;
        }

        private void BuildHint()
        {
            var theme = UiTheme.Load();
            var canvas = UiKit.CreateCanvas("IntroHint", 100, transform);
            var box = UiKit.PlaceBottomRight(UiKit.Rect("Hint", canvas.transform), 90f, 60f, 700f, 40f);
            hintGroup = box.gameObject.AddComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintGroup.blocksRaycasts = false;
            var label = UiKit.Label("Label", box, UiStrings.Get("ui_intro_skip"), theme.sans, 22, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.Stretch(label.rectTransform);
            label.rectTransform.offsetMax = new Vector2(-48f, 0f);

            // Полоска прогресса удержания справа от подписи.
            var track = UiKit.Solid("Track", box, new Color(1f, 1f, 1f, 0.12f));
            track.rectTransform.anchorMin = track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.pivot = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(28f, 3f);
            hintFill = UiKit.Solid("Fill", track.transform, UiTheme.Amber);
            UiKit.Stretch(hintFill.rectTransform);
            hintFill.rectTransform.anchorMax = new Vector2(0f, 1f);
        }

        private IEnumerator Fallback(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Finish(0.4f);
        }

        private void Finish(float fade)
        {
            if (finished) return;
            finished = true;
            if (hintGroup != null) hintGroup.alpha = 0f;
            StartCoroutine(FadeAudio(fade));
            if (!ScreenFader.LoadScene(nextScene, fade, 1.2f))
                Debug.LogError($"[IntroVideo] сцена {nextScene} не в Build Settings");
        }

        private IEnumerator FadeAudio(float duration)
        {
            if (audioOut == null) yield break;
            float start = audioOut.volume;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                audioOut.volume = Mathf.Lerp(start, 0f, t / duration);
                yield return null;
            }
            audioOut.volume = 0f;
        }
    }
}
