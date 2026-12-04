using System;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Панель настроек, общая для главного меню и паузы. Значения пишет в GameSettings
    /// (PlayerPrefs), подписи — из ui.json.
    /// </summary>
    public class SettingsView
    {
        public GameObject Root { get; private set; }
        public Selectable First { get; private set; }
        public Button Back { get; private set; }

        private Slider master, music, voice, sensitivity, brightness;
        private Toggle fullscreen, subtitles;

        public static SettingsView Build(Transform parent, UiTheme theme, AudioSource sfx, Action onBack, float top = 200f)
        {
            var v = new SettingsView();
            var root = UiKit.Stretch(UiKit.Rect("Settings", parent));
            v.Root = root.gameObject;

            UiKit.Title(root, theme, UiStrings.Get("ui_settings_title"), top);
            float y = top + 150f;
            const float step = 64f;
            v.master = UiKit.SliderRow(root, theme, UiStrings.Get("ui_settings_volume"), y, 0f, 1f,
                GameSettings.MasterVolume, x => GameSettings.MasterVolume = x, sfx); y += step;
            v.music = UiKit.SliderRow(root, theme, UiStrings.Get("ui_settings_music"), y, 0f, 1f,
                GameSettings.MusicVolume, x => GameSettings.MusicVolume = x, sfx); y += step;
            v.voice = UiKit.SliderRow(root, theme, UiStrings.Get("ui_settings_voice"), y, 0f, 1f,
                GameSettings.VoiceVolume, x => GameSettings.VoiceVolume = x, sfx); y += step;
            v.sensitivity = UiKit.SliderRow(root, theme, UiStrings.Get("ui_settings_sensitivity"), y,
                GameSettings.MinLookSensitivity, GameSettings.MaxLookSensitivity,
                GameSettings.LookSensitivity, x => GameSettings.LookSensitivity = x, sfx); y += step;
            v.brightness = UiKit.SliderRow(root, theme, UiStrings.Get("ui_settings_brightness"), y, 0f, 1f,
                GameSettings.Brightness, x => GameSettings.Brightness = x, sfx); y += step;
            v.fullscreen = UiKit.ToggleRow(root, theme, UiStrings.Get("ui_settings_fullscreen"), y,
                GameSettings.Fullscreen, x => GameSettings.Fullscreen = x, sfx); y += step;
            v.subtitles = UiKit.ToggleRow(root, theme, UiStrings.Get("ui_settings_subtitles"), y,
                GameSettings.Subtitles, x => GameSettings.Subtitles = x, sfx); y += step + 30f;
            v.Back = UiKit.MenuItem(root, theme, UiStrings.Get("ui_settings_back"), y, onBack, sfx);

            UiKit.ChainNavigation(v.master, v.music, v.voice, v.sensitivity, v.brightness, v.fullscreen, v.subtitles, v.Back);
            v.First = v.master;
            v.Root.SetActive(false);
            return v;
        }

        /// <summary>Подтянуть текущие значения (могли смениться в другой сцене). Ползунки через value — чтобы обновилось число.</summary>
        public void Refresh()
        {
            master.value = GameSettings.MasterVolume;
            music.value = GameSettings.MusicVolume;
            voice.value = GameSettings.VoiceVolume;
            sensitivity.value = GameSettings.LookSensitivity;
            brightness.value = GameSettings.Brightness;
            fullscreen.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            subtitles.SetIsOnWithoutNotify(GameSettings.Subtitles);
        }
    }
}
