using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Core
{
    /// <summary>
    /// Стоит в SC_Boot: грузит контент и уходит в меню (TECH §6).
    /// </summary>
    public class BootLoader : MonoBehaviour
    {
        [SerializeField] private string menuScene = "SC_Menu";

        private void Start()
        {
            ContentLoader.LoadAll();


            // SC_Menu делает AI-3 (TASK-015); пока её нет в Build Settings, остаёмся в SC_Boot без падения.
            if (!Application.CanStreamedLevelBeLoaded(menuScene))
            {
                Debug.LogError($"[BootLoader] сцена {menuScene} не добавлена в Build Settings");
                return;
            }
            SceneManager.LoadScene(menuScene);
        }
    }
}
