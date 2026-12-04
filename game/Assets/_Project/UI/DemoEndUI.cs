using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.UI
{
    /// <summary>
    /// Заглушка финала демо-среза: надпись и освобождение курсора.
    /// Esc после неё ведёт в главное меню — это делает PauseMenu (единственный обработчик UI/Cancel в зоне).
    /// </summary>
    public static class DemoEndUI
    {
        private static int shownInScene = -1;

        /// <summary>Надпись конца демо показана в текущей сцене.</summary>
        public static bool IsShown => shownInScene == SceneManager.GetActiveScene().handle;

        public static void Show()
        {
            shownInScene = SceneManager.GetActiveScene().handle;
            UiOverlay.Current?.ShowSubtitle(UiStrings.Get("ui_demo_end"), 999f);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            // Замораживаем игрока, чтобы он не ушёл мимо триггера.
            var motor = Object.FindFirstObjectByType<Gameplay.PlayerMotor>();
            if (motor != null) motor.enabled = false;
            var look = Object.FindFirstObjectByType<Gameplay.PlayerLook>();
            if (look != null) look.enabled = false;
            Time.timeScale = 0f;
        }
    }
}
