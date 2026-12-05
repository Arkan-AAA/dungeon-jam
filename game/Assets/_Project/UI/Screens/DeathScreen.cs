using DeepBelow.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Экран поимки Слухачом. Игра замирает, курсор свободен, два выхода:
    /// продолжить с последнего чекпоинта или уйти в главное меню.
    /// Собирается кодом в стиле PauseScreen, чтобы не зависеть от разводки сцены.
    /// </summary>
    public class DeathScreen : MonoBehaviour
    {
        public static bool IsShown { get; private set; }

        private static DeathScreen instance;
        private UiTheme theme;
        private AudioSource sfx;
        private GameObject root;
        private Button continueButton;
        private Button menuButton;
        private CatchRespawner respawner;

        public static void Show(CatchRespawner owner)
        {
            if (instance == null)
            {
                var go = new GameObject("DeathScreen");
                instance = go.AddComponent<DeathScreen>();
                instance.Build();
            }

            instance.respawner = owner;
            instance.root.SetActive(true);
            IsShown = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            UiKit.EnsureEventSystem();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(instance.continueButton.gameObject);
        }

        private void Build()
        {
            theme = UiTheme.Load();
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.ignoreListenerPause = true;

            var canvas = UiKit.CreateCanvas("DeathCanvas", 2000, transform);
            root = canvas.gameObject;

            var dim = UiKit.Solid("Dim", canvas.transform, new Color(UiTheme.Base.r, UiTheme.Base.g, UiTheme.Base.b, 0.97f));
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            var panel = UiKit.Stretch(UiKit.Rect("Panel", canvas.transform));
            UiKit.Title(panel, theme, UiStrings.Get("ui_death_title"), 300f);

            var subtitle = UiKit.Label("Subtitle", panel, UiStrings.Get("ui_death_subtitle"), theme.serif, 30, UiTheme.Dim);
            UiKit.PlaceTopLeft(subtitle.rectTransform, UiKit.LeftMargin, 410f, 1200f, 50f);
            UiKit.Rule(panel, UiKit.LeftMargin + 4f, 470f);

            float y = 520f;
            continueButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_death_continue"), y, Continue, sfx); y += 68f;
            menuButton = UiKit.MenuItem(panel, theme, UiStrings.Get("ui_death_menu"), y, ToMenu, sfx);
            UiKit.ChainNavigation(continueButton, menuButton);

            var hint = UiKit.Label("Hint", panel, UiStrings.Get("ui_death_hint"), theme.sans, 20, UiTheme.Dim);
            UiKit.PlaceBottomLeft(hint.rectTransform, UiKit.LeftMargin, 70f, 1000f, 30f);

            root.SetActive(false);
        }

        private void Continue()
        {
            Hide();
            if (respawner != null) respawner.RespawnNow();
        }

        private void ToMenu()
        {
            Hide();
            ScreenFader.LoadScene("SC_Menu", 0.8f, 1.2f);
        }

        public void Hide()
        {
            IsShown = false;
            if (root != null) root.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }
}
