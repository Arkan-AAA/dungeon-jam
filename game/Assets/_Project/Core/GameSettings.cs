using System;
using UnityEngine;

namespace DeepBelow.Core
{
    /// <summary>
    /// Настройки игрока между сессиями: чувствительность мыши (PlayerPrefs) и полный экран.
    /// Полноэкранный режим Unity сохраняет сам.
    /// </summary>
    public static class GameSettings
    {
        public const string LookSensitivityKey = "look_sensitivity";
        public const float MinLookSensitivity = 0.2f;
        public const float MaxLookSensitivity = 3f;

        private static float? lookSensitivity;

        /// <summary>Множитель к базовой чувствительности PlayerLook, 1 — по умолчанию.</summary>
        public static float LookSensitivity
        {
            get
            {
                if (!lookSensitivity.HasValue)
                    lookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(LookSensitivityKey, 1f), MinLookSensitivity, MaxLookSensitivity);
                return lookSensitivity.Value;
            }
            set
            {
                float v = Mathf.Clamp(value, MinLookSensitivity, MaxLookSensitivity);
                if (lookSensitivity.HasValue && Mathf.Approximately(lookSensitivity.Value, v)) return;
                lookSensitivity = v;
                PlayerPrefs.SetFloat(LookSensitivityKey, v);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                Changed?.Invoke();
            }
        }

        public static event Action Changed;
    }
}
