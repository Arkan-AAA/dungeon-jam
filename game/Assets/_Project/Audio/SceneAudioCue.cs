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

        private void Start()
        {
            if (music != null && !string.IsNullOrEmpty(startTrack)) music.Play(startTrack);
            if (startFlags != null)
            {
                foreach (string flag in startFlags)
                    if (!string.IsNullOrEmpty(flag)) GameState.SetFlag(flag);
            }
            if (voice != null && startLines != null)
            {
                if (chooseHighestTier)
                {
                    for (int i = startLines.Length - 1; i >= 0; i--)
                        if (voice.TryPlay(startLines[i])) break;
                    return;
                }
                foreach (string line in startLines)
                    if (!string.IsNullOrEmpty(line)) voice.TryPlay(line);
            }
        }
    }
}
