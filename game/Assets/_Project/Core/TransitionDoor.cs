using System.Collections;
using DeepBelow.Gameplay;
using DeepBelow.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Core
{
    /// <summary>
    /// Дверь-переход между зонами: игрок жмёт [E] у двери — дверь не открывается,
    /// экран уходит в темноту и грузится следующая сцена (как ScenePortal, только по взаимодействию).
    /// </summary>
    public class TransitionDoor : MonoBehaviour, IInteractable
    {
        [SerializeField] private string sceneName;
        [Tooltip("Пусто — дверь свободна. Иначе нужен флаг.")]
        [SerializeField] private string requireFlag;
        [SerializeField] private string promptId = "ui_prompt_open";
        [SerializeField] private float fadeSeconds = 1.1f;
        [Tooltip("Звук ручки/засова перед темнотой (необязательно).")]
        [SerializeField] private AudioSource handleSound;

        private bool loading;

        public string Prompt => promptId;

        public bool CanInteract(GameObject actor)
        {
            if (loading) return false;
            return string.IsNullOrEmpty(requireFlag) || GameState.HasFlag(requireFlag);
        }

        public void Interact(GameObject actor)
        {
            if (!CanInteract(actor)) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"[TransitionDoor] сцена {sceneName} не в Build Settings");
                return;
            }
            loading = true;
            GameState.SetFlag("left_" + SceneManager.GetActiveScene().name);
            if (handleSound != null) handleSound.Play();
            StartCoroutine(LoadWithFade());
        }

        private IEnumerator LoadWithFade()
        {
            foreach (var motor in FindObjectsByType<PlayerMotor>(FindObjectsSortMode.None)) motor.enabled = false;
            foreach (var look in FindObjectsByType<PlayerLook>(FindObjectsSortMode.None)) look.enabled = false;
            var fade = FindFirstObjectByType<FadeUI>();
            if (fade != null) fade.FadeOut(fadeSeconds);
            float wait = fade != null ? Mathf.Max(0f, fadeSeconds) : 0f;
            if (wait > 0f) yield return new WaitForSecondsRealtime(wait);
            SceneManager.LoadScene(sceneName);
        }
    }
}
