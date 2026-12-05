using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using DeepBelow.UI;

namespace DeepBelow.Core
{
    /// <summary>
    /// Финальный выбор (STORY §8.4, §11): ставит флаг end_a или end_b, помечает
    /// сохранение завершённым и грузит SC_Ending. Текстов здесь нет: экран финала (AI-3)
    /// берёт их из endings.json по <see cref="ChosenEnding"/> и <see cref="Tier"/>.
    /// </summary>
    public class EndingManager : MonoBehaviour
    {
        public const string EndA = "end_a";
        public const string EndB = "end_b";

        [SerializeField] private string endingScene = "SC_Ending";
        [SerializeField] private DeepBelow.Narrative.VoiceDirector voice;
        [Tooltip("Пауза перед загрузкой финала: затемнение и последняя реплика Кайрата.")]
        [SerializeField] private float loadDelay = 3f;
        [Tooltip("Вызывается сразу после выбора с id концовки: звук, свет капсул, затемнение.")]
        [SerializeField] private UnityEvent<string> onEndingChosen;

        private bool chosen;

        /// <summary>Выбранная концовка ("end_a" / "end_b") или null, пока выбора не было.</summary>
        public static string ChosenEnding =>
            GameState.HasFlag(EndA) ? EndA : GameState.HasFlag(EndB) ? EndB : null;

        /// <summary>Тир доверия, по которому выбирается текст финала (1..3).</summary>
        public static int Tier => GameState.TrustTier;

        /// <summary>Выбор сделан в этой сцене. Второй выбор игнорируется.</summary>
        public bool IsChosen => chosen;

        /// <summary>Принять финал. endingId — "end_a" или "end_b".</summary>
        public void Choose(string endingId)
        {
            if (chosen) return;
            if (endingId != EndA && endingId != EndB)
            {
                Debug.LogError($"[EndingManager] неизвестная концовка '{endingId}'");
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(endingScene))
            {
                Debug.LogError($"[EndingManager] сцена '{endingScene}' не в Build Settings");
                return;
            }
            chosen = true;
            GameState.SetFlag(endingId);
            if (voice != null)
            {
                voice.Stop();
                voice.TryPlay(endingId == EndA ? "end_voice_a" : "end_voice_b");
            }
            onEndingChosen?.Invoke(endingId);
            StartCoroutine(LoadEnding());
        }

        private IEnumerator LoadEnding()
        {
            ScreenFader.FadeToBlack(1.5f);
            if (loadDelay > 0f) yield return new WaitForSeconds(loadDelay);
            while (voice != null && voice.IsPlaying) yield return null;
            var load = SceneManager.LoadSceneAsync(endingScene);
            if (load != null)
                load.completed += _ =>
                {
                    SaveSystem.MarkFinished();
                    ScreenFader.FadeFromBlack(1.2f);
                };
            else ScreenFader.FadeFromBlack(1.2f);
        }
    }
}
