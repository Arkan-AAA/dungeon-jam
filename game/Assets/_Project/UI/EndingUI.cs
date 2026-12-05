using System.Collections;
using System.Collections.Generic;
using DeepBelow.Core;
using DeepBelow.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace DeepBelow.UI
{
    /// <summary>
    /// Экран финала: показывает текст концовки по id и текущему тиру доверия.
    /// ВРЕМЕННО читает endings.json сам (REQ-004); строк игры в C# нет.
    /// Навигацию (в меню/выход) вешают кнопки сцены, подписи — из ui.json.
    /// </summary>
    public class EndingUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text body;
        [SerializeField] private FadeUI fade;
        [Tooltip("Текст титров (команда) — показывается после концовки.")]
        [SerializeField] private Text credits;
        [SerializeField] private string creditsText = "DEEP BELOW\n\nArkan-AAA — архитектура, план, приёмка\nТимур — интро, трейлер, промо\nSmaulen17 — каркас, геймплей, сохранение\nHansolo557 — мир, сцены, свет, инкубатор\nNurken11 — голос, UI, JSON, музыка, пролог\n\nDungeon Game Jam SU 2026";
        [SerializeField] private float creditsDelay = 4f;
        [Tooltip("ВРЕМЕННО: читать endings.json самому. Выключить, когда ContentLoader начнёт отдавать тексты (REQ-004).")]
        [SerializeField] private bool autoLoadFromStreamingAssets = true;
        [Tooltip("В сцене финала сразу показать выбранную концовку (EndingManager.ChosenEnding).")]
        [SerializeField] private bool autoShowOnStart = true;
        [SerializeField] private float showDelay = 1.5f;
        [Tooltip("Куда выходить после титров (Esc/Enter/клик или кнопка).")]
        [SerializeField] private string menuScene = "SC_Menu";

        private bool creditsShown;
        private Text menuHint;

        private readonly Dictionary<string, EndingEntry> endings = new Dictionary<string, EndingEntry>();

        private void Awake()
        {
            if (panel == null) panel = gameObject;
            var theme = UiTheme.Load();
            if (body != null) body.font = theme.serif;
            if (credits != null) credits.font = theme.serif;
            if (autoLoadFromStreamingAssets)
            {
                foreach (KeyValuePair<string, EndingEntry> pair in LocalContent.LoadEndings())
                {
                    endings[pair.Key] = pair.Value;
                }
            }
            if (panel != gameObject) Hide();
        }

        private void Start()
        {
            if (!autoShowOnStart) return;
            string chosen = EndingManager.ChosenEnding;
            if (string.IsNullOrEmpty(chosen)) return;
            // Ролик концовки (StreamingAssets/end_a.mp4 / end_b.mp4) — сначала он, потом титры.
            string video = System.IO.Path.Combine(Application.streamingAssetsPath, chosen + ".mp4");
            if (System.IO.File.Exists(video))
            {
                StartCoroutine(PlayEndingVideo(chosen, video));
                return;
            }
            ShowEndingWithFade(chosen, showDelay);
        }

        /// <summary>Показать концовку по id с затемнением.</summary>
        public void ShowEndingWithFade(string endingId, float seconds = 1.5f)
        {
            if (fade != null) fade.FadeTo(1f, seconds, () => ShowEnding(endingId));
            else ShowEnding(endingId);
        }

        /// <summary>Показать произвольный готовый текст (например, тест).</summary>
        public void Show(string text)
        {
            if (body != null) body.text = text ?? string.Empty;
            if (panel != null) panel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Hide()
        {
            if (body != null) body.text = string.Empty;
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>Затемнить экран и затем показать текст — как в STORY §11.</summary>
        public void ShowWithFade(string text, float seconds = 1.5f)
        {
            if (fade != null) fade.FadeTo(1f, seconds, () => Show(text));
            else Show(text);
        }

        /// <summary>Показать концовку end_a/end_b с учётом тира доверия.</summary>
        public void ShowEnding(string endingId)
        {
            if (string.IsNullOrEmpty(endingId) || !endings.TryGetValue(endingId, out EndingEntry entry))
            {
                Debug.LogError($"[EndingUI] нет концовки '{endingId}'");
                return;
            }
            string endingText = ResolveTierText(entry, GameState.TrustTier);
            Show(endingText);
            if (credits != null && !string.IsNullOrEmpty(creditsText))
                StartCoroutine(ShowCreditsAfterDelay(endingText));
        }

        private IEnumerator ShowCreditsAfterDelay(string endingText)
        {
            // Сначала даём дочитать концовку, потом — полный сюжет, затем титры.
            float readEnding = Mathf.Max(creditsDelay, (endingText?.Length ?? 0) / 13f);
            yield return new WaitForSecondsRealtime(readEnding);
            var ui = LocalContent.LoadUi();
            if (ui.TryGetValue("ui_epilogue", out string story) && body != null)
            {
                body.text = story;
                yield return new WaitForSecondsRealtime(Mathf.Max(creditsDelay, story.Length / 13f));
                body.text = string.Empty;
            }
            if (credits != null)
                credits.text = ui.TryGetValue("ui_credits", out string names) ? names : creditsText;
            ShowMenuHint(ui);
            creditsShown = true;
        }

        /// <summary>
        /// Ролик концовки во весь экран. Удержание пробела/Esc/Enter/ЛКМ 1 с — пропуск.
        /// Если ролик не пошёл за 10 с — обычный текстовый финал. Ролик заменяет текст и эпилог.
        /// </summary>
        private IEnumerator PlayEndingVideo(string endingId, string path)
        {
            // Дать отыграть затемнению сцены, иначе первые секунды ролика скрыты.
            yield return new WaitForSecondsRealtime(showDelay);

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            var panelImage = panel != null ? panel.GetComponent<Image>() : null;
            bool panelImageWas = panelImage != null && panelImage.enabled;
            if (panelImage != null) panelImage.enabled = false;
            if (body != null) body.text = string.Empty;
            if (credits != null) credits.text = string.Empty;

            Camera cam = Camera.main;
            CameraClearFlags clearFlags = cam != null ? cam.clearFlags : CameraClearFlags.SolidColor;
            Color clearColor = cam != null ? cam.backgroundColor : Color.black;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }

            var go = new GameObject("EndingVideo");
            var audioOut = go.AddComponent<AudioSource>();
            audioOut.playOnAwake = false;
            audioOut.spatialBlend = 0f;
            var vp = go.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.isLooping = false;
            vp.source = VideoSource.Url;
            vp.url = path;
            vp.renderMode = VideoRenderMode.CameraNearPlane;
            if (cam != null) vp.targetCamera = cam;
            vp.aspectRatio = VideoAspectRatio.FitInside;
            vp.audioOutputMode = VideoAudioOutputMode.AudioSource;
            vp.controlledAudioTrackCount = 1;
            vp.EnableAudioTrack(0, true);
            vp.SetTargetAudioSource(0, audioOut);

            bool done = false;
            bool failed = false;
            vp.loopPointReached += _ => done = true;
            vp.errorReceived += (p, msg) => { Debug.LogError("[EndingVideo] " + msg); failed = true; done = true; };
            vp.prepareCompleted += p => p.Play();
            vp.Prepare();

            float started = Time.unscaledTime;
            float hold = 0f;
            while (!done)
            {
                if (!vp.isPlaying && vp.frame <= 0 && Time.unscaledTime - started > 10f) { failed = true; break; }
                hold = SkipHeld() ? hold + Time.unscaledDeltaTime : 0f;
                if (hold >= 1f) break;
                yield return null;
            }

            vp.Stop();
            Destroy(go);
            if (panelImage != null) panelImage.enabled = panelImageWas;
            if (cam != null)
            {
                cam.clearFlags = clearFlags;
                cam.backgroundColor = clearColor;
            }

            if (failed)
            {
                ShowEnding(endingId);
                yield break;
            }

            var ui = LocalContent.LoadUi();
            if (body != null) body.text = string.Empty;
            if (credits != null)
                credits.text = ui.TryGetValue("ui_credits", out string names) ? names : creditsText;
            ShowMenuHint(ui);
            yield return new WaitForSecondsRealtime(0.8f);
            creditsShown = true;
        }

        private static bool SkipHeld()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.isPressed || kb.escapeKey.isPressed || kb.enterKey.isPressed)) return true;
            var mouse = Mouse.current;
            return mouse != null && mouse.leftButton.isPressed;
        }

        /// <summary>После титров — выход в главное меню: подпись-кнопка (текст из ui.json) и Esc/Enter/пробел.</summary>
        private void ShowMenuHint(Dictionary<string, string> ui)
        {
            if (menuHint != null || credits == null) return;
            if (!ui.TryGetValue("ui_pause_to_menu", out string label)) return;
            var go = new GameObject("MenuHint", typeof(RectTransform), typeof(Text), typeof(Button));
            var rt = (RectTransform)go.transform;
            rt.SetParent(credits.canvas.transform, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-48f, 36f);
            rt.sizeDelta = new Vector2(520f, 44f);
            menuHint = go.GetComponent<Text>();
            menuHint.font = credits.font;
            menuHint.fontSize = 24;
            menuHint.alignment = TextAnchor.LowerRight;
            menuHint.color = new Color(credits.color.r, credits.color.g, credits.color.b, 0.75f);
            menuHint.text = label;
            go.GetComponent<Button>().onClick.AddListener(ToMenu);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            if (!creditsShown) return;
            var kb = Keyboard.current;
            if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ToMenu();
        }

        /// <summary>В главное меню (кнопка после титров).</summary>
        public void ToMenu()
        {
            if (!creditsShown) return;
            creditsShown = false;
            if (Application.CanStreamedLevelBeLoaded(menuScene)) SceneManager.LoadScene(menuScene);
            else Debug.LogError($"[EndingUI] сцена '{menuScene}' не в Build Settings");
        }

        private static string ResolveTierText(EndingEntry entry, int tier)
        {
            if (entry.tiers != null && entry.tiers.Length > 0)
            {
                EndingTierText best = null;
                foreach (EndingTierText item in entry.tiers)
                {
                    if (item == null) continue;
                    if (item.tier == tier) return item.text;
                    if (item.tier < tier && (best == null || item.tier > best.tier)) best = item;
                }
                if (best != null) return best.text;

                // Нет нужного и нижнего — берём самый младший тир из имеющихся.
                EndingTierText lowest = null;
                foreach (EndingTierText item in entry.tiers)
                {
                    if (item != null && (lowest == null || item.tier < lowest.tier)) lowest = item;
                }
                if (lowest != null) return lowest.text;
            }
            return entry.text;
        }
    }
}
