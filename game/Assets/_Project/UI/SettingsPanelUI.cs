using DeepBelow.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Чувствительность мыши, полный экран и (по желанию) громкость. Общая для меню и паузы.</summary>
    public class SettingsPanelUI : MonoBehaviour
    {
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Toggle fullscreenToggle;
        [Tooltip("Пусто — громкостью управляет MenuController.")]
        [SerializeField] private Slider volumeSlider;

        private void Awake()
        {
            if (sensitivitySlider != null)
            {
                sensitivitySlider.minValue = GameSettings.MinLookSensitivity;
                sensitivitySlider.maxValue = GameSettings.MaxLookSensitivity;
                sensitivitySlider.onValueChanged.AddListener(v => GameSettings.LookSensitivity = v);
            }
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(v => GameSettings.Fullscreen = v);
            if (volumeSlider != null) volumeSlider.onValueChanged.AddListener(v => AudioListener.volume = v);
        }

        private void OnEnable()
        {
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(GameSettings.LookSensitivity);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(AudioListener.volume);
        }
    }
}
