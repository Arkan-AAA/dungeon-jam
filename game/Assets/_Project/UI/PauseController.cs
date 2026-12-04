using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace DeepBelow.UI
{
    /// <summary>
    /// Пауза по Esc: Time.timeScale = 0, панель, курсор. PlayerLook при отключении
    /// сам освобождает курсор (см. его OnDisable) — поэтому компоненты игрока гасим.
    /// Подписи пунктов меню берутся из ui.json; строк игры здесь нет.
    /// </summary>
    public class PauseController : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [Tooltip("Компоненты игрока на паузе: PlayerLook (курсор), PlayerMotor, PlayerInteractor.")]
        [SerializeField] private Behaviour[] playerComponents;
        [SerializeField] private UnityEvent onPaused;
        [SerializeField] private UnityEvent onResumed;

        private InputAction pauseAction;
        private bool paused;
        private float savedTimeScale = 1f;
        private bool savedAudioPause;

        public bool IsPaused => paused;

        private void Awake()
        {
            pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            if (panel != null) panel.SetActive(false);
        }

        private void OnEnable() => pauseAction.Enable();

        private void OnDisable()
        {
            pauseAction.Disable();
            // Уходим из сцены во время паузы — вернуть время, иначе следующий уровень замрёт.
            if (paused) Resume();
        }

        private void Update()
        {
            if (pauseAction.WasPressedThisFrame()) Toggle();
        }

        public void Toggle()
        {
            if (paused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (paused) return;
            paused = true;
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            savedAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            SetPlayerActive(false);
            if (panel != null) panel.SetActive(true);
            onPaused?.Invoke();
        }

        public void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = savedTimeScale;
            AudioListener.pause = savedAudioPause;
            if (panel != null) panel.SetActive(false);
            SetPlayerActive(true);
            onResumed?.Invoke();
        }

        public void ToggleFullscreen() => Screen.fullScreen = !Screen.fullScreen;

        private void SetPlayerActive(bool active)
        {
            if (playerComponents == null) return;
            foreach (Behaviour component in playerComponents)
            {
                if (component != null) component.enabled = active;
            }
        }
    }
}
