using System.Collections;
using DeepBelow.Gameplay;
using DeepBelow.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Core
{
    /// <summary>Переход между зонами: игрок входит в триггер — экран гаснет, грузится сцена.</summary>
    [RequireComponent(typeof(Collider))]
    public class ScenePortal : MonoBehaviour
    {
        [SerializeField] private string sceneName;
        [Tooltip("Пусто — переход свободный. Иначе нужен флаг (например, power_on).")]
        [SerializeField] private string requireFlag;
        [Tooltip("Сколько секунд длится затемнение перед загрузкой.")]
        [SerializeField] private float fadeSeconds = 0.8f;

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
            StartCoroutine(LoadWithFade());
        }

        /// <summary>Гасим экран и замораживаем игрока, чтобы он не ушёл вслепую.</summary>
        private IEnumerator LoadWithFade()
        {
            var fade = FindFirstObjectByType<FadeUI>();
            if (fade != null) fade.FadeOut(fadeSeconds);

            foreach (var motor in FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) motor.enabled = false;
            foreach (var look in FindObjectsByType<PlayerLook>(FindObjectsSortMode.None)) look.enabled = false;

            float wait = fade != null ? Mathf.Max(0f, fadeSeconds) : 0f;
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            SceneManager.LoadScene(sceneName);
        }
    }
}
