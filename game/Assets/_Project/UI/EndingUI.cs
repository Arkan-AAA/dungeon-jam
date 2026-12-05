using System.Collections;
using System.Collections.Generic;
using DeepBelow.Core;
using DeepBelow.Narrative;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
