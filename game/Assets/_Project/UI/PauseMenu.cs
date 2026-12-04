using System.Collections.Generic;
using DeepBelow.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Пауза на UI/Cancel (Esc): время стоит, управление игроком выключено, курсор свободен.
    /// Продолжить, Настройки, В главное меню.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }

        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button backButton;
        [SerializeField] private string menuScene = "SC_Menu";

        private InputAction cancel;
        private readonly List<Behaviour> frozen = new List<Behaviour>();

        private void Awake()
        {
            cancel = InputSystem.actions?.FindAction("UI/Cancel");
            if (cancel == null) Debug.LogError("[PauseMenu] нет действия UI/Cancel");
            if (continueButton != null) continueButton.onClick.AddListener(Resume);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (menuButton != null) menuButton.onClick.AddListener(ToMenu);
            if (backButton != null) backButton.onClick.AddListener(CloseSettings);
            if (root != null) root.SetActive(false);
        }

        private void OnEnable() => cancel?.Enable();

        private void OnDestroy()
        {
            if (IsPaused)
            {
                Time.timeScale = 1f;
                IsPaused = false;
            }
        }

        private void Update()
        {
            if (cancel == null || !cancel.WasPressedThisFrame()) return;
            if (DemoEndUI.IsShown && !IsPaused) { ToMenu(); return; }   // B-18: «Esc — в главное меню»
            if (!IsPaused) Pause();
            else if (settingsPanel != null && settingsPanel.activeSelf) CloseSettings();
            else Resume();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            Freeze<PlayerLook>();
            Freeze<PlayerMotor>();
            Freeze<PlayerInteractor>();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            EnsureEventSystem();
            if (root != null) root.SetActive(true);
            CloseSettings();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            if (root != null) root.SetActive(false);
            Time.timeScale = 1f;
            IsPaused = false;
            foreach (var b in frozen)
                if (b != null) b.enabled = true;   // PlayerLook снова захватит курсор
            frozen.Clear();
            EventSystem.current?.SetSelectedGameObject(null);
        }

        public void OpenSettings()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            Select(backButton);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (mainPanel != null) mainPanel.SetActive(true);
            Select(continueButton);
        }

        public void ToMenu()
        {
            Time.timeScale = 1f;
            IsPaused = false;
            frozen.Clear();
            SceneManager.LoadScene(menuScene);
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

        private static void Select(Button button)
        {
            if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }
}
