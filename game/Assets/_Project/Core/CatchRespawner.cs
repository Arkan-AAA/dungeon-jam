using System.Collections;
using DeepBelow.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

namespace DeepBelow.Core
{
    /// <summary>
    /// Поимка: через 2 секунды сцена перезагружается с последнего чекпоинта (TECH §5).
    /// Перезагрузка, а не телепорт: Слухач, двери и триггеры сбрасываются сами,
    /// а флаги и тир восстанавливаются из save.json.
    /// </summary>
    public class CatchRespawner : MonoBehaviour
    {
        [SerializeField] private float delay = 2f;
        [Tooltip("Управление игроком, которое выключается на время затемнения.")]
        [SerializeField] private Behaviour[] lockOnCaught;
        [SerializeField] private UnityEvent onCaught;

        private bool respawning;
        private FadeUI fade;

        private void OnEnable() => GameEvents.PlayerCaught += OnPlayerCaught;

        private void OnDisable() => GameEvents.PlayerCaught -= OnPlayerCaught;

        private void OnPlayerCaught(string checkpointId)
        {
            if (respawning) return;
            respawning = true;
            if (lockOnCaught != null)
            {
                foreach (var behaviour in lockOnCaught)
                {
                    if (behaviour != null) behaviour.enabled = false;
                }
            }
            onCaught?.Invoke();
            if (fade == null) fade = FindFirstObjectByType<FadeUI>();
            if (fade != null) fade.FadeOut(Mathf.Max(0.6f, delay));
            StartCoroutine(ShowDeathScreen());
        }

        private IEnumerator ShowDeathScreen()
        {
            yield return new WaitForSecondsRealtime(Mathf.Max(0.6f, delay));
            DeathScreen.Show(this);
        }

        /// <summary>Кнопка «Продолжить»: восстановить сейв и перезагрузить сцену с чекпоинта.</summary>
        public void RespawnNow()
        {
            if (!SaveSystem.Load())
            {
                Debug.LogError("[CatchRespawner] нет сейва — перезапуск сцены с начала");
            }
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
