using System.Collections.Generic;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Мысли героя: слушает флаги сцены и завершения реплик Архива, ставит мысли
    /// в очередь VoiceDirector. Между любыми репликами держит паузу, чтобы мысли
    /// не сыпались пачкой, а шли по месту и по смыслу.
    /// Реплики с after ждут конкретную реплику Архива; с flag — флаг и delay.
    /// </summary>
    public class HeroThoughtCue : MonoBehaviour
    {
        private const float Gap = 4f;

        private VoiceDirector voice;
        private List<VoiceLine> lines = new List<VoiceLine>();
        private readonly HashSet<string> done = new HashSet<string>();
        private readonly Dictionary<string, float> finishedAt = new Dictionary<string, float>();
        private readonly Dictionary<string, float> flagSeen = new Dictionary<string, float>();
        private float nextAllowed;

        private void Awake()
        {
            voice = GetComponent<VoiceDirector>();
            lines = LocalContent.LoadHero();
        }

        private void OnEnable() => GameEvents.LineFinished += OnLineFinished;

        private void OnDisable() => GameEvents.LineFinished -= OnLineFinished;

        private void OnLineFinished(string id)
        {
            if (!string.IsNullOrEmpty(id)) finishedAt[id] = Time.time;
            // Ответ на голос Архива — быстрее; между мыслями героя — полный Gap.
            float gap = !string.IsNullOrEmpty(id) && id.StartsWith("hero_") ? Gap : 1.5f;
            nextAllowed = Mathf.Max(nextAllowed, Time.time + gap);
        }

        private void Update()
        {
            if (voice == null || voice.IsPlaying) return;

            string scene = SceneManager.GetActiveScene().name;
            foreach (VoiceLine line in lines)
            {
                if (line == null || string.IsNullOrEmpty(line.id) || done.Contains(line.id)) continue;
                if (!string.IsNullOrEmpty(line.scene) && line.scene != scene) continue;
                if (!IsReady(line)) continue;
                if (!voice.TryPlay(line.id)) continue;

                done.Add(line.id);
                return;
            }
        }

        private bool IsReady(VoiceLine line)
        {
            if (!string.IsNullOrEmpty(line.after))
                return finishedAt.TryGetValue(line.after, out float finished)
                       && Time.time - finished >= Mathf.Max(0f, line.delay);
            if (string.IsNullOrEmpty(line.flag)) return false;
            if (Time.time < nextAllowed) return false;
            if (!GameState.HasFlag(line.flag)) return false;

            if (!flagSeen.TryGetValue(line.id, out float seen))
            {
                flagSeen[line.id] = Time.time;
                seen = Time.time;
            }
            return Time.time - seen >= Mathf.Max(0f, line.delay);
        }
    }
}
