using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Настройки: громкость, полный экран, чувствительность. Значения — в PlayerPrefs.
    /// Чувствительность не применяется к PlayerLook напрямую (у него нет сеттера, REQ-006):
    /// отдаём onSensitivityChanged, сцена связывает с игроком. Подписей здесь нет — они из ui.json.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        private const string VolumeKey = "settings.volume";
        private const string FullscreenKey = "settings.fullscreen";
        private const string SensitivityKey = "settings.sensitivity";

        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Toggle fullscreenToggle;
        [SerializeField] private float defaultSensitivity = 0.1f;
        [SerializeField] private UnityEvent<float> onSensitivityChanged;

        public float Sensitivity { get; private set; }

        private void Awake()
        {
            float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            bool fullscreen = PlayerPrefs.GetInt(FullscreenKey, 1) != 0;
            Sensitivity = PlayerPrefs.GetFloat(SensitivityKey, defaultSensitivity);

            AudioListener.volume = Mathf.Clamp01(volume);
            Screen.fullScreen = fullscreen;

            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(volume);
                volumeSlider.onValueChanged.AddListener(SetMasterVolume);
            }
            if (sensitivitySlider != null)
            {
                sensitivitySlider.SetValueWithoutNotify(Sensitivity);
                sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
            }
            if (fullscreenToggle != null)
            {
                fullscreenToggle.SetIsOnWithoutNotify(fullscreen);
                fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
            }
        }

        private void OnDestroy()
        {
            if (volumeSlider != null) volumeSlider.onValueChanged.RemoveListener(SetMasterVolume);
            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.RemoveListener(SetSensitivity);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(SetFullscreen);
        }

        public void SetMasterVolume(float value)
        {
            float volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat(VolumeKey, volume);
        }

        public void SetSensitivity(float value)
        {
            Sensitivity = Mathf.Max(0.01f, value);
            PlayerPrefs.SetFloat(SensitivityKey, Sensitivity);
            onSensitivityChanged?.Invoke(Sensitivity);
        }

        public void SetFullscreen(bool on)
        {
            Screen.fullScreen = on;
            PlayerPrefs.SetInt(FullscreenKey, on ? 1 : 0);
        }

        public void Save() => PlayerPrefs.Save();
    }
}
