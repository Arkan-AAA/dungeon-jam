using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.UI
{
    /// <summary>Кнопки паузы: продолжить, полный экран, в главное меню. Подписи приходят из ui.json.</summary>
    public class PauseMenuActions : MonoBehaviour
    {
        [SerializeField] private PauseController pause;
        [SerializeField] private string menuScene = "SC_Menu";

        public void Resume()
        {
            if (pause != null) pause.Resume();
        }

        public void ToggleFullscreen()
        {
            Screen.fullScreen = !Screen.fullScreen;
        }

        public void ToMenu()
        {
            if (pause != null) pause.Resume();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Application.CanStreamedLevelBeLoaded(menuScene)) SceneManager.LoadScene(menuScene);
        }
    }
}
