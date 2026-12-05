using System.Collections;
using System.Collections.Generic;
using DeepBelow.Audio;
using DeepBelow.Core;
using DeepBelow.UI;
using UnityEngine;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Очередь реплик Архива: требования по флагам, порог тира, once, приоритет.
    /// Данные приходят снаружи через Load() (их готовит ContentLoader, ADR-002);
    /// сам с диска ничего не читает. Клипы сопоставляются по имени из массива в инспекторе.
    /// </summary>
    public class VoiceDirector : MonoBehaviour
    {
        [SerializeField] private AudioSource voiceSource;
        [SerializeField] private SubtitleUI subtitles;
        [Tooltip("Музыка, которую приглушаем под речью (необязательно).")]
        [SerializeField] private MusicDirector music;
        [Tooltip("Клипы голоса (id.ogg). Сопоставляются с VoiceLine.clip по имени файла.")]
        [SerializeField] private AudioClip[] clips;
        [Tooltip("ВРЕМЕННО: читать voice_z*.json самому. Выключить, когда ContentLoader начнёт отдавать реплики (REQ-001).")]
        [SerializeField] private bool autoLoadFromStreamingAssets = true;

        private readonly Dictionary<string, VoiceLine> lines = new Dictionary<string, VoiceLine>();
        private readonly Dictionary<string, AudioClip> clipsById = new Dictionary<string, AudioClip>();
        private readonly HashSet<string> played = new HashSet<string>();
        private readonly List<VoiceLine> queue = new List<VoiceLine>();

        private Coroutine routine;
        private VoiceLine current;

        public bool IsPlaying => current != null;

        private void Awake()
        {
            if (autoLoadFromStreamingAssets && lines.Count == 0) Load(LocalContent.LoadVoice());
            if (GetComponent<HeroThoughtCue>() == null) gameObject.AddComponent<HeroThoughtCue>();
        }

        /// <summary>Загрузить реплики. Вызывается один раз на старте (ContentLoader).</summary>
        public void Load(IEnumerable<VoiceLine> data)
        {
            lines.Clear();
            if (data != null)
            {
                foreach (VoiceLine line in data)
                {
                    if (line != null && !string.IsNullOrEmpty(line.id)) lines[line.id] = line;
                }
            }

            clipsById.Clear();
            if (clips == null) return;
            foreach (AudioClip clip in clips)
            {
                if (clip == null) continue;
                clipsById[clip.name] = clip;
                clipsById[clip.name + ".ogg"] = clip;
            }
        }

        /// <summary>
        /// Поставить реплику в очередь. false — неизвестный id, уже играла (once),
        /// тир выше текущего доверия или не выполнены requires.
        /// </summary>
        public bool TryPlay(string id)
        {
            if (string.IsNullOrEmpty(id) || !lines.TryGetValue(id, out VoiceLine line)) return false;
            if (line.once && (played.Contains(id) || queue.Contains(line))) return false;
            if (line.tier > GameState.TrustTier) return false;
            if (!HasRequirements(line)) return false;

            int before = queue.FindIndex(other => other.priority < line.priority);
            if (before < 0) queue.Add(line);
            else queue.Insert(before, line);
            if (routine == null) routine = StartCoroutine(PlayQueue());
            return true;
        }

        /// <summary>Остановить всё: пауза, финал, смена сцены.</summary>
        public void Stop()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
            if (voiceSource != null) voiceSource.Stop();
            queue.Clear();
            current = null;
            if (subtitles != null) subtitles.Hide();
            if (music != null) music.Duck(false);
        }

        private IEnumerator PlayQueue()
        {
            if (music != null) music.Duck(true);
            while (queue.Count > 0)
            {
                current = queue[0];
                queue.RemoveAt(0);

                if (subtitles != null) subtitles.Show(current.text);
                AudioClip clip = ResolveClip(current);
                if (voiceSource != null && clip != null)
                {
                    voiceSource.clip = clip;
                    voiceSource.volume = GameSettings.VoiceVolume;   // ползунок «Голоса»
                    voiceSource.Play();
                }
                if (current.once) played.Add(current.id);

                if (voiceSource != null && clip != null)
                {
                    do { yield return null; }
                    while (AudioListener.pause || voiceSource.isPlaying);
                }
                else yield return new WaitForSeconds(Duration(current, null));

                if (subtitles != null) subtitles.Hide();
                GameEvents.RaiseLineFinished(current.id);
                current = null;
            }
            if (music != null) music.Duck(false);
            routine = null;
        }

        private AudioClip ResolveClip(VoiceLine line)
        {
            if (line == null || string.IsNullOrEmpty(line.clip)) return null;
            return clipsById.TryGetValue(line.clip, out AudioClip clip) ? clip : null;
        }

        private static float Duration(VoiceLine line, AudioClip clip)
        {
            if (clip != null) return clip.length;
            // Без аудио держим субтитр по длине текста, чтобы он не висел и не мигал.
            int length = line.text != null ? line.text.Length : 0;
            return Mathf.Max(1.5f, length * 0.06f);
        }

        private static bool HasRequirements(VoiceLine line)
        {
            if (line.requires == null) return true;
            foreach (string flag in line.requires)
            {
                if (!string.IsNullOrEmpty(flag) && !GameState.HasFlag(flag)) return false;
            }
            return true;
        }
    }
}
