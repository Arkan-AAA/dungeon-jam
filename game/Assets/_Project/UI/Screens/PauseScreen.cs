using System.Collections.Generic;
using DeepBelow.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Пауза в стиле меню. Появляется сама в любой сцене с игроком (см. SettingsRuntime)
    /// и выключает старые PauseController/PauseMenu, чтобы Esc не ловили двое.
    /// Время стоит, звук на паузе, управление игроком выключено, курсор свободен.
    /// </summary>
    public class PauseScreen : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        [SerializeField] private string menuScene = "SC_Menu";

        private UiTheme theme;
        private AudioSource sfx;
        private GameObject root;
        private GameObject mainPanel;
        private SettingsView settings;
        private Button continueButton;
        private readonly List<Behaviour> frozen = new List<Behaviour>();
        private bool savedAudioPause;

        private void Awake()
        {
            DisableLegacyPause();
            theme = UiTheme.Load();
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.ignoreListenerPause = true;   // щелчки слышны, пока игра на паузе
            Build();
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (!IsPaused) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            IsPaused = false;
        }

        private static void DisableLegacyPause()
        {
            foreach (var p in FindObjectsByType<PauseController>(FindObjectsSortMode.None)) p.enabled = false;
            foreach (var p in FindObjectsByType<PauseMenu>(FindObjectsSortMode.None)) p.enabled = false;
        }

        private void Build()
        {
            var canvas = UiKit.CreateCanvas("PauseCanvas", 500, transform);
            root = canvas.gameObject;

            var dim = UiKit.Solid("Dim", canvas.transform, new Color(UiTheme.Base.r, UiTheme.Base.g, UiTheme.Base.b, 0.78f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;   // клики не уходят в игру
            var shade = UiKit.Stretch(UiKit.Rect("LeftShade", canvas.transform)).gameObject.AddComponent<RawImage>();
            shade.texture = Gradients.Horizontal(0.9f);
            shade.raycastTarget = false;

            var panel = UiKit.Stretch(UiKit.Rect("PausePanel", canvas.transform));
            mainPanel = panel.gameObject;
            UiKit.Title(panel, theme, UiStrings.Get("ui_pause_title"), 330f);

            string zoneKey = "ui_zone_" + SceneManager.GetActiveScene().name;
            if (UiStrings.TryGet(zoneKey, out string zone))
            {
                var where = UiKit.Label("Zone", panel, zone, theme.serif, 26, UiTheme.Dim);
                UiKit.PlaceTopLeft(where.rectTransform, UiKit.LeftMargin, 450f, 900f, 40f);
            }

            float y = 530f;
            continueButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_pause_continue"), y, Resume, sfx); y += 68f;
            var settingsButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_pause_settings"), y, OpenSettings, sfx); y += 68f;
            var menuButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_pause_to_menu"), y, ToMenu, sfx);
            UiKit.ChainNavigation(continueButton, settingsButton, menuButton);

            var controls = UiKit.Label("Controls", panel, UiStrings.Get("ui_menu_controls"), theme.sans, 19, UiTheme.Dim);
            UiKit.PlaceBottomLeft(controls.rectTransform, UiKit.LeftMargin, 70f, 1100f, 30f);

            settings = SettingsView.Build(canvas.transform, theme, sfx, CloseSettings);
        }

        private void Update()
        {
            if (ScreenFader.IsBusy || DeathScreen.IsShown || !CancelPressed()) return;
            if (DemoEndUI.IsShown && !IsPaused) { ToMenu(); return; }   // «Esc — в главное меню» после демо
            if (!IsPaused) Pause();
            else if (settings.Root.activeSelf) CloseSettings();
            else Resume();
        }

        private void LateUpdate()
        {
            if (!IsPaused || EventSystem.current == null) return;
            var current = EventSystem.current.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy)
            {
                var kb = Keyboard.current;
                if (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))
                    Select(settings.Root.activeSelf ? settings.First : continueButton);
            }
        }

        private static bool CancelPressed()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            return pad != null && (pad.startButton.wasPressedThisFrame || (IsPaused && pad.buttonEast.wasPressedThisFrame));
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            savedAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            Freeze<PlayerLook>();
            Freeze<PlayerMotor>();
            Freeze<PlayerInteractor>();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UiKit.EnsureEventSystem();
            root.SetActive(true);
            CloseSettings();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            root.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = savedAudioPause;
            IsPaused = false;
            foreach (var b in frozen)
                if (b != null) b.enabled = true;   // PlayerLook снова захватит курсор
            frozen.Clear();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private void OpenSettings()
        {
            mainPanel.SetActive(false);
            settings.Root.SetActive(true);
            settings.Refresh();
            Select(settings.First);
        }

        private void CloseSettings()
        {
            settings.Root.SetActive(false);
            mainPanel.SetActive(true);
            Select(continueButton);
        }

        private void ToMenu()
        {
            frozen.Clear();
            IsPaused = false;
            AudioListener.pause = false;
            if (!ScreenFader.LoadScene(menuScene, 0.8f, 0.8f))
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(menuScene);
            }
        }

        private void Freeze<T>() where T : Behaviour
        {
            foreach (var b in FindObjectsByType<T>(FindObjectsSortMode.None))
            {
                if (!b.enabled) continue;
                b.enabled = false;
                frozen.Add(b);
            }
        }

        private static void Select(Selectable s)
        {
            if (s == null || EventSystem.current == null) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }
}
