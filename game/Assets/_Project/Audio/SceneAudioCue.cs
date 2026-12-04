using DeepBelow.Core;
using DeepBelow.Narrative;
using UnityEngine;

namespace DeepBelow.Audio
{
    /// <summary>
    /// Стартовый звук сцены: включает трек и ставит первые реплики Архива.
    /// Id трека и реплик — из данных, строк в коде нет (ADR-002).
    /// </summary>
    public class SceneAudioCue : MonoBehaviour
    {
        [SerializeField] private MusicDirector music;
        [SerializeField] private VoiceDirector voice;
        [SerializeField] private string startTrack;
        [Tooltip("Флаги, которые ставит сцена на старте (например, первый оклик Архива).")]
        [SerializeField] private string[] startFlags;
        [SerializeField] private string[] startLines;
        [Tooltip("Варианты приветствия по возрастанию доверия: произнести только старший доступный.")]
        [SerializeField] private bool chooseHighestTier;
        [Tooltip("Пауза перед первой репликой, сек: игрок сначала осматривается (nikto, 5 дек).")]
        [SerializeField] private float startLineDelay = 3f;

        private System.Collections.IEnumerator Start()
        {
            if (music != null && !string.IsNullOrEmpty(startTrack)) music.Play(startTrack);
            if (startFlags != null)
            {
                foreach (string flag in startFlags)
                    if (!string.IsNullOrEmpty(flag)) GameState.SetFlag(flag);
            }
            if (voice != null && startLines != null)
            {
                // Пробуждение в пещере (темнота, подъём головы) — не «начало игры»: 3 с отсчитываем
                // с момента, когда игрок получил управление (nikto, 5 дек).
                yield return null;
                var wake = Object.FindFirstObjectByType<DeepBelow.Gameplay.WakeUpSequence>();
                while (wake != null && wake.IsWaking) yield return null;
                if (startLineDelay > 0f) yield return new WaitForSeconds(startLineDelay);
                if (chooseHighestTier)
                {
                    for (int i = startLines.Length - 1; i >= 0; i--)
                        if (voice.TryPlay(startLines[i])) break;
                    yield break;
                }
                foreach (string line in startLines)
                    if (!string.IsNullOrEmpty(line)) voice.TryPlay(line);
            }
        }
    }
}
