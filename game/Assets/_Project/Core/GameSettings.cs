using System;
using UnityEngine;

namespace DeepBelow.Core
{
    /// <summary>
    /// Настройки игрока между сессиями (PlayerPrefs): громкость (общая, музыка, голоса),
    /// чувствительность мыши, яркость, субтитры, полный экран.
    /// Общая громкость применяется сама при старте игры; остальное читают MusicDirector,
    /// VoiceDirector, PlayerLook и SettingsRuntime (яркость).
    /// </summary>
    public static class GameSettings
    {
        public const string LookSensitivityKey = "look_sensitivity";
        public const float MinLookSensitivity = 0.2f;
        public const float MaxLookSensitivity = 3f;

        private const string MasterKey = "settings.volume";
        private const string MusicKey = "settings.music";
        private const string VoiceKey = "settings.voice";
        private const string BrightnessKey = "settings.brightness";
        private const string SubtitlesKey = "settings.subtitles";

        private static float? lookSensitivity;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnBoot()
        {
            AudioListener.volume = MasterVolume;
        }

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

        /// <summary>Общая громкость 0..1 (AudioListener.volume).</summary>
        public static float MasterVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MasterKey, 1f));
            set
            {
                float v = Mathf.Clamp01(value);
                AudioListener.volume = v;
                Store(MasterKey, v);
            }
        }

        /// <summary>Громкость музыки 0..1, множитель в MusicDirector.</summary>
        public static float MusicVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(MusicKey, 0.8f));
            set => Store(MusicKey, Mathf.Clamp01(value));
        }

        /// <summary>Громкость голосов 0..1, множитель в VoiceDirector.</summary>
        public static float VoiceVolume
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(VoiceKey, 1f));
            set => Store(VoiceKey, Mathf.Clamp01(value));
        }

        /// <summary>Яркость 0..1, 0.5 — как задумано. SettingsRuntime переводит в экспозицию.</summary>
        public static float Brightness
        {
            get => Mathf.Clamp01(PlayerPrefs.GetFloat(BrightnessKey, 0.5f));
            set => Store(BrightnessKey, Mathf.Clamp01(value));
        }

        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt(SubtitlesKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(SubtitlesKey, value ? 1 : 0);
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

        private static void Store(string key, float value)
        {
            if (Mathf.Approximately(PlayerPrefs.GetFloat(key, -1f), value)) return;
            PlayerPrefs.SetFloat(key, value);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
