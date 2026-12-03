using DeepBelow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DeepBelow.UI
{
    /// <summary>
    /// Главное меню. Кнопки подключаются в сцене SC_Menu.
    /// Продолжить активно только при наличии незавершённого сейва.
    /// </summary>
    public class MenuController : MonoBehaviour
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Button prologueButton;
        [SerializeField] private string firstScene = "SC_Intro";
        [SerializeField] private string fallbackScene = "SC_Zone1_Mine";

        private void Awake()
        {
            if (continueButton != null) continueButton.interactable = SaveSystem.HasSave();
            if (prologueButton != null) prologueButton.interactable = CanLoad(firstScene);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Quit();
        }

        public void NewGame()
        {
            SaveSystem.Clear();
            LoadFirst();
        }

        public void Continue()
        {
            if (!SaveSystem.Load()) return;
            string scene = SaveSystem.SceneForZone(GameState.Zone);
            if (!string.IsNullOrEmpty(scene) && CanLoad(scene)) SceneManager.LoadScene(scene);
            else LoadFirst();
        }

        public void Prologue()
        {
            if (CanLoad(firstScene)) SceneManager.LoadScene(firstScene);
            else LoadFirst();
        }

        public void Quit()
        {
            Application.Quit();
        }

        private void LoadFirst()
        {
            if (CanLoad(firstScene)) SceneManager.LoadScene(firstScene);
            else if (CanLoad(fallbackScene)) SceneManager.LoadScene(fallbackScene);
            else Debug.LogError("[Menu] ни SC_Intro, ни SC_Zone1_Mine не в Build Settings");
        }

        private static bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);
    }
}
