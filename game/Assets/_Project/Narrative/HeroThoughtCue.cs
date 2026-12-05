using System.Collections;
using System.Collections.Generic;
using DeepBelow.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Мысли героя: слушает флаги сцены и ставит реплики рассказчика в очередь VoiceDirector.
    /// Сама появляется рядом с VoiceDirector, поэтому сцены не нужно разводить руками.
    /// Реплики без флага играют на старте своей сцены (scene в voice_hero.json).
    /// </summary>
    public class HeroThoughtCue : MonoBehaviour
    {
        private VoiceDirector voice;
        private List<VoiceLine> lines = new List<VoiceLine>();
        private readonly HashSet<string> done = new HashSet<string>();
        private bool started;

        private void Awake()
        {
            voice = GetComponent<VoiceDirector>();
            lines = LocalContent.LoadHero();
        }

        private void Update()
        {
            if (voice == null || voice.IsPlaying) return;
            if (!started)
            {
                started = true;
                StartCoroutine(StartScene());
            }

            string scene = SceneManager.GetActiveScene().name;
            foreach (VoiceLine line in lines)
            {
                if (string.IsNullOrEmpty(line.flag) || done.Contains(line.id)) continue;
                if (!string.IsNullOrEmpty(line.scene) && line.scene != scene) continue;
                if (!GameState.HasFlag(line.flag)) continue;
                if (voice.TryPlay(line.id))
                {
                    done.Add(line.id);
                    return;
                }
            }
        }

        private IEnumerator StartScene()
        {
            yield return new WaitForSeconds(2.5f);
            string scene = SceneManager.GetActiveScene().name;
            foreach (VoiceLine line in lines)
            {
                if (!string.IsNullOrEmpty(line.flag) || done.Contains(line.id)) continue;
                if (!string.IsNullOrEmpty(line.scene) && line.scene != scene) continue;
                if (voice.TryPlay(line.id)) done.Add(line.id);
                yield break;
            }
        }
    }
}
