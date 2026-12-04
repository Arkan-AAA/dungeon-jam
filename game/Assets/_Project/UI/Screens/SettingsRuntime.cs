using DeepBelow.Core;
using DeepBelow.Gameplay;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace DeepBelow.UI
{
    /// <summary>
    /// Применяет настройки во всех сценах без ручной разводки:
    /// яркость — глобальный Volume с экспозицией (приоритет 100), пауза — PauseScreen
    /// в каждой сцене, где есть игрок (PlayerLook). Создаётся сам при старте игры.
    /// </summary>
    public class SettingsRuntime : MonoBehaviour
    {
        private const float ExposureRange = 1.2f;   // ±EV на краях ползунка «Яркость»

        private Volume volume;
        private ColorAdjustments color;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<SettingsRuntime>() != null) return;
            var go = new GameObject("[SettingsRuntime]");
            DontDestroyOnLoad(go);
            go.AddComponent<SettingsRuntime>();
        }

        private void Awake()
        {
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "RuntimeBrightness";
            color = profile.Add<ColorAdjustments>(true);
            volume.sharedProfile = profile;
            Apply();
        }

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            GameSettings.Changed -= Apply;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Apply();
            if (mode == LoadSceneMode.Single && FindAnyObjectByType<PlayerLook>() != null && FindAnyObjectByType<PauseScreen>() == null)
                new GameObject("PauseScreen").AddComponent<PauseScreen>();
        }

        private void Apply()
        {
            float ev = (GameSettings.Brightness - 0.5f) * 2f * ExposureRange;
            if (color != null) color.postExposure.Override(ev);
            // Без постобработки на камере экспозиция не работает; включаем, только если яркость сдвинута.
            if (Mathf.Abs(ev) > 0.01f)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    var data = cam.GetUniversalAdditionalCameraData();
                    if (data != null && !data.renderPostProcessing) data.renderPostProcessing = true;
                }
            }
        }
    }
}
