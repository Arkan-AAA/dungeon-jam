using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Заглушка финала демо-среза: надпись и освобождение курсора.</summary>
    public static class DemoEndUI
    {
        public static void Show()
        {
            UiOverlay.Current?.ShowSubtitle("КОНЕЦ ДЕМО\nEsc — выход", 999f);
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
