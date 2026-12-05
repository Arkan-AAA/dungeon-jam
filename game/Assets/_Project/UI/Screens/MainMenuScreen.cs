using System.Collections;
using System.Collections.Generic;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Главное меню (SC_Menu), собирается кодом: копёр в снегу, название, пять пунктов
    /// (Продолжить, Новая игра, Настройки, Титры, Выход), настройки и титры на фоне
    /// комнаты с телефоном. Подписи — ui.json, оформление — UiTheme.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private string firstScene = "SC_Intro";
        [SerializeField] private string fallbackScene = "SC_Zone1_Mine";
        [SerializeField] private int snowflakes = 70;

        private UiTheme theme;
        private AudioSource music;
        private AudioSource sfx;
        private CanvasGroup mainGroup;
        private CanvasGroup altBackdrop;
        private RawImage background;
        private GameObject mainPanel;
        private GameObject creditsPanel;
        private SettingsView settings;
        private Button continueButton;
        private Button newGameButton;
        private Button creditsBack;
        private readonly List<RectTransform> snow = new List<RectTransform>();
        private readonly List<Vector2> snowVelocity = new List<Vector2>();
        private bool busy;
        private float musicFade;
        private Coroutine altFade;

        private void Awake()
        {
            theme = UiTheme.Load();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            UiKit.EnsureEventSystem();

            music = gameObject.AddComponent<AudioSource>();
            music.clip = theme.menuMusic;
            music.loop = true;
            music.playOnAwake = false;
            music.volume = 0f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.ignoreListenerPause = true;

            Build();
        }

        private void OnEnable() => GameSettings.Changed += OnSettingsChanged;
        private void OnDisable() => GameSettings.Changed -= OnSettingsChanged;

        private void Start()
        {
            if (music.clip != null) music.Play();
            ShowMain();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject((continueButton.interactable ? continueButton : newGameButton).gameObject);
            StartCoroutine(FadeGroup(mainGroup, 0f, 1f, 1.4f));
        }

        private void Build()
        {
            var canvas = UiKit.CreateCanvas("MenuCanvas", 0, transform);
            var root = canvas.transform;

            background = UiKit.Backdrop(root, theme.menuBackground, 0.92f);

            // Второй фон (комната с телефоном) — для настроек и титров, проявляется поверх.
            var alt = UiKit.Stretch(UiKit.Rect("AltBackdrop", root));
            altBackdrop = alt.gameObject.AddComponent<CanvasGroup>();
            altBackdrop.alpha = 0f;
            altBackdrop.blocksRaycasts = false;
            UiKit.Backdrop(alt, theme.settingsBackground, 0.95f);

            BuildSnow(root);

            var main = UiKit.Stretch(UiKit.Rect("Main", root));
            mainGroup = main.gameObject.AddComponent<CanvasGroup>();
            mainGroup.alpha = 0f;
            BuildMainPanel(main);
            settings = SettingsView.Build(main, theme, sfx, ShowMain);
            BuildCredits(main);
        }

        private void BuildMainPanel(Transform parent)
        {
            var panel = UiKit.Stretch(UiKit.Rect("MainPanel", parent));
            mainPanel = panel.gameObject;

            var title = UiKit.Label("Title", panel, UiKit.Spaced(UiStrings.Get("ui_menu_title"), true), theme.serifLight, 92, UiTheme.Bone);
            UiKit.PlaceTopLeft(title.rectTransform, UiKit.LeftMargin, 236f, 1400f, 130f);
            // Подзаголовок совпадает с названием — второй раз не пишем.
            string subText = UiStrings.Get("ui_menu_subtitle");
            if (!string.IsNullOrEmpty(subText) && subText != UiStrings.Get("ui_menu_title"))
            {
                var sub = UiKit.Label("Subtitle", panel, UiKit.Spaced(subText, true), theme.sans, 26, UiTheme.Amber);
                UiKit.PlaceTopLeft(sub.rectTransform, UiKit.LeftMargin + 4f, 366f, 800f, 40f);
            }
            UiKit.Rule(panel, UiKit.LeftMargin + 4f, 424f);

            float y = 490f;
            const float step = 68f;
            continueButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_menu_continue"), y, ContinueGame, sfx); y += step;
            newGameButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_menu_new_game"), y, NewGame, sfx); y += step;
            var settingsButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_menu_settings"), y, ShowSettings, sfx); y += step;
            var creditsButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_menu_credits"), y, ShowCredits, sfx); y += step;
            var quitButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_menu_quit"), y, Quit, sfx);

            continueButton.interactable = SaveSystem.HasSave();
            continueButton.GetComponent<MenuItemView>().Refresh();
            UiKit.ChainNavigation(continueButton, newGameButton, settingsButton, creditsButton, quitButton);

            var controls = UiKit.Label("Controls", panel, UiStrings.Get("ui_menu_controls"), theme.sans, 19, UiTheme.Dim);
            UiKit.PlaceBottomLeft(controls.rectTransform, UiKit.LeftMargin, 70f, 1100f, 30f);
            var footer = UiKit.Label("Footer", panel, UiStrings.Get("ui_menu_footer"), theme.serifLight, 19, UiTheme.Dim, TextAnchor.MiddleRight);
            UiKit.PlaceBottomRight(footer.rectTransform, UiKit.LeftMargin, 70f, 700f, 30f);
        }

        private void BuildCredits(Transform parent)
        {
            var panel = UiKit.Stretch(UiKit.Rect("Credits", parent));
            creditsPanel = panel.gameObject;
            UiKit.Title(panel, theme, UiStrings.Get("ui_credits_title"), 200f);
            var body = UiKit.Label("Body", panel, UiStrings.Get("ui_credits"), theme.serif, 30, UiTheme.Bone, TextAnchor.UpperLeft);
            body.lineSpacing = 1.25f;
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Девять строк титров при 30 pt и межстрочном 1.25 — ~485 px: 480 обрезало последнюю строку.
            body.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.PlaceTopLeft(body.rectTransform, UiKit.LeftMargin, 340f, 1100f, 505f);
            creditsBack = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_settings_back"), 860f, ShowMain, sfx);
            UiKit.ChainNavigation(creditsBack);
            creditsPanel.SetActive(false);
        }

        /// <summary>Редкий снег поверх кадра: маленькие квадраты, медленно падают и сносятся ветром.</summary>
        private void BuildSnow(Transform parent)
        {
            var layer = UiKit.Stretch(UiKit.Rect("Snow", parent));
            for (int i = 0; i < snowflakes; i++)
            {
                var img = UiKit.Solid("Flake", layer, new Color(0.9f, 0.9f, 0.95f, Random.Range(0.08f, 0.35f)));
                float s = Random.Range(2f, 5f);
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.sizeDelta = new Vector2(s, s);
                rt.anchoredPosition = new Vector2(Random.Range(0f, UiKit.RefWidth), Random.Range(0f, UiKit.RefHeight));
                snow.Add(rt);
                snowVelocity.Add(new Vector2(Random.Range(-30f, -8f), -Random.Range(18f, 55f) * (s / 3f)));
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            // Медленный наезд на фон и едва заметное мерцание лампы.
            if (background != null)
            {
                float k = 1.03f + 0.03f * Mathf.Sin(t * 0.05f);
                background.rectTransform.localScale = new Vector3(k, k, 1f);
                float flicker = 0.6f + 0.025f * Mathf.PerlinNoise(t * 3f, 0.3f) + (Mathf.PerlinNoise(t * 9f, 1.7f) > 0.82f ? -0.06f : 0f);
                background.color = new Color(flicker, flicker * 0.98f, flicker * 0.97f, 1f);
            }

            for (int i = 0; i < snow.Count; i++)
            {
                var p = snow[i].anchoredPosition + snowVelocity[i] * dt + new Vector2(Mathf.Sin(t * 0.7f + i) * 6f * dt, 0f);
                if (p.y < -10f) p = new Vector2(Random.Range(0f, UiKit.RefWidth + 200f), UiKit.RefHeight + 10f);
                if (p.x < -10f) p.x += UiKit.RefWidth + 20f;
                snow[i].anchoredPosition = p;
            }

            if (music != null && music.clip != null)
            {
                musicFade = Mathf.MoveTowards(musicFade, busy ? 0f : 1f, dt * (busy ? 1.2f : 0.35f));
                music.volume = musicFade * 0.8f * GameSettings.MusicVolume;
            }

            if (busy) return;
            if (BackPressed())
            {
                if (settings.Root.activeSelf || creditsPanel.activeSelf) ShowMain();
            }
            KeepSelection();
        }

        private static bool BackPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
        }

        /// <summary>Клик мимо пунктов снимает выбор — возвращаем его, чтобы стрелки работали.</summary>
        private void KeepSelection()
        {
            var es = EventSystem.current;
            if (es == null) return;
            var current = es.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy) return;
            var kb = Keyboard.current;
            bool nav = kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                                      kb.wKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame);
            nav |= Gamepad.current != null && Gamepad.current.dpad.ReadValue() != Vector2.zero;
            if (current == null && !nav) return;
            Select(DefaultSelection());
        }

        private Selectable DefaultSelection()
        {
            if (settings.Root.activeSelf) return settings.First;
            if (creditsPanel.activeSelf) return creditsBack;
            return continueButton.interactable ? continueButton : newGameButton;
        }

        private static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        private void ShowMain()
        {
            mainPanel.SetActive(true);
            settings.Root.SetActive(false);
            creditsPanel.SetActive(false);
            FadeAlt(0f);
            Select(DefaultSelection());
        }

        private void ShowSettings()
        {
            mainPanel.SetActive(false);
            creditsPanel.SetActive(false);
            settings.Root.SetActive(true);
            settings.Refresh();
            FadeAlt(1f);
            Select(settings.First);
        }

        private void ShowCredits()
        {
            mainPanel.SetActive(false);
            settings.Root.SetActive(false);
            creditsPanel.SetActive(true);
            FadeAlt(1f);
            Select(creditsBack);
        }

        private void FadeAlt(float to)
        {
            if (altFade != null) StopCoroutine(altFade);
            altFade = StartCoroutine(FadeGroup(altBackdrop, altBackdrop.alpha, to, 0.6f));
        }

        private void OnSettingsChanged()
        {
            if (music != null && music.clip != null) music.volume = musicFade * 0.8f * GameSettings.MusicVolume;
        }

        private void NewGame()
        {
            if (busy) return;
            busy = true;
            SaveSystem.Clear();
            if (!ScreenFader.LoadScene(firstScene, 1.4f, 0.6f) && !ScreenFader.LoadScene(fallbackScene, 1.4f, 0.8f))
                busy = false;
        }

        private void ContinueGame()
        {
            if (busy || !SaveSystem.HasSave()) return;
            if (!SaveSystem.Load())
            {
                continueButton.interactable = false;
                continueButton.GetComponent<MenuItemView>().Refresh();
                Select(newGameButton);
                return;
            }
            busy = true;
            string scene = SaveSystem.SceneForZone(GameState.Zone);
            if (!ScreenFader.LoadScene(scene, 1.2f, 0.8f) && !ScreenFader.LoadScene(fallbackScene, 1.2f, 0.8f))
                busy = false;
        }

        private void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float duration)
        {
            if (g == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                g.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            g.alpha = to;
        }
    }
}
