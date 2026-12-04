using System.Collections;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>Главное меню: плавное появление, старт игры, настройки, выход.</summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private float fadeTime = 0.7f;
        [SerializeField] private string firstScene = "SC_Intro";
        [SerializeField] private string fallbackScene = "SC_Zone1_Mine";
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Button continueButton;

        private bool busy;

        private void Start()
        {
            if (continueButton != null) continueButton.interactable = SaveSystem.HasSave();
            if (volumeSlider != null)
            {
                volumeSlider.SetValueWithoutNotify(AudioListener.volume);
                volumeSlider.onValueChanged.AddListener(SetVolume);
            }
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (group != null)
            {
                group.alpha = 0f;
                StartCoroutine(Fade(0f, 1f, fadeTime));
            }
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame && settingsPanel != null && settingsPanel.activeSelf)
                CloseSettings();
        }

        public void OpenSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        public void CloseSettings()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        public void SetVolume(float value)
        {
            AudioListener.volume = value;
        }

        public void Quit()
        {
            Application.Quit();
        }

        public void NewGame()
        {
            if (busy) return;
            busy = true;
            StartCoroutine(StartGame());
        }

        public void ContinueGame()
        {
            if (busy || !SaveSystem.HasSave()) return;
            busy = true;
            StartCoroutine(ContinueRoutine());
        }

        private IEnumerator ContinueRoutine()
        {
            if (group != null) yield return Fade(1f, 0f, fadeTime);
            if (!SaveSystem.Load())
            {
                busy = false;
                if (continueButton != null) continueButton.interactable = false;
                if (group != null) yield return Fade(0f, 1f, fadeTime);
                yield break;
            }
            string scene = SaveSystem.SceneForZone(GameState.Zone);
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else if (Application.CanStreamedLevelBeLoaded(fallbackScene)) SceneManager.LoadScene(fallbackScene);
        }

        private IEnumerator StartGame()
        {
            if (group != null) yield return Fade(1f, 0f, fadeTime);
            SaveSystem.Clear();
            if (Application.CanStreamedLevelBeLoaded(firstScene)) SceneManager.LoadScene(firstScene);
            else if (Application.CanStreamedLevelBeLoaded(fallbackScene)) SceneManager.LoadScene(fallbackScene);
            else Debug.LogError("[Menu] ни SC_Intro, ни SC_Zone1_Mine не в Build Settings");
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            if (group == null) yield break;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / duration));
                yield return null;
            }
            group.alpha = to;
        }
    }
}
