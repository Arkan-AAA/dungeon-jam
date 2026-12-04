using DeepBelow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Core
{
    /// <summary>Переход между зонами: игрок входит в триггер — грузится следующая сцена.</summary>
    [RequireComponent(typeof(Collider))]
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string sceneName;
        [Tooltip("Пусто — переход свободный. Иначе нужен флаг (например, power_on).")]
        [SerializeField] private string requireFlag;

        private bool loading;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (loading || !other.CompareTag("Player")) return;
            if (!string.IsNullOrEmpty(requireFlag) && !GameState.HasFlag(requireFlag)) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[ScenePortal] сцена {sceneName} не в Build Settings");
                return;
            }
            loading = true;
            GameState.SetFlag("left_" + SceneManager.GetActiveScene().name);
            SceneManager.LoadScene(sceneName);
        }
    }
}
