using System.Collections;
using System.Collections.Generic;
using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Audio
{
    /// <summary>
    /// Музыка и амбиент по id (ADR-015): кроссфейд между двумя AudioSource, петли,
    /// приглушение под речью. Клипы — массив в инспекторе (id трека = имя клипа).
    /// Сами треки приходят из Google Flow (TASK-062); здесь только воспроизведение и микс,
    /// новых аудиофайлов код не создаёт.
    /// </summary>
    public class MusicDirector : MonoBehaviour
    {
        [SerializeField] private AudioSource primary;
        [SerializeField] private AudioSource secondary;
        [SerializeField] private AudioClip[] tracks;
        [SerializeField] private float defaultFade = 2f;
        [Tooltip("Приглушение музыки под речью, дБ (STORY §13: минус 6).")]
        [SerializeField] private float duckDb = 6f;

        private readonly Dictionary<string, AudioClip> byId = new Dictionary<string, AudioClip>();
        private Coroutine fadeRoutine;
        private float baseVolume = 1f;
        private bool ducked;
        private string playingId;

        public string PlayingId => playingId;

        /// <summary>Есть ли трек с таким id (чтобы не звать Play впустую и не сыпать ошибками).</summary>
        public bool HasTrack(string id) => !string.IsNullOrEmpty(id) && byId.ContainsKey(id);

        private float DuckFactor => Mathf.Pow(10f, -duckDb * (ducked ? 1f : 0f) / 20f);
        private float TargetVolume => baseVolume * DuckFactor * GameSettings.MusicVolume;

        private void OnEnable() => GameSettings.Changed += ApplySettings;
        private void OnDisable() => GameSettings.Changed -= ApplySettings;

        /// <summary>Ползунок «Музыка» в настройках: применить сразу, если нет кроссфейда.</summary>
        private void ApplySettings()
        {
            if (primary != null && fadeRoutine == null) primary.volume = TargetVolume;
        }

        private void Awake()
        {
            if (primary == null) primary = GetComponent<AudioSource>();
            if (primary != null)
            {
                primary.loop = true;
                primary.playOnAwake = false;
                baseVolume = primary.volume;
            }
            if (secondary != null)
            {
                secondary.loop = true;
                secondary.playOnAwake = false;
                secondary.volume = 0f;
            }
            if (tracks == null) return;
            foreach (AudioClip clip in tracks)
            {
                if (clip != null) byId[clip.name] = clip;
            }
        }

        /// <summary>Сменить трек с кроссфейдом. Пустой id или fade ≤ 0 — мгновенно.</summary>
        public void Play(string id, float fade = -1f)
        {
            if (!byId.TryGetValue(id, out AudioClip clip))
            {
                Debug.LogError($"[MusicDirector] нет трека '{id}'");
                return;
            }
            if (playingId == id && primary != null && primary.isPlaying) return;
            playingId = id;

            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }

            float duration = fade < 0f ? defaultFade : fade;
            if (primary == null || secondary == null || duration <= 0f)
            {
                if (primary != null)
                {
                    primary.clip = clip;
                    primary.volume = TargetVolume;
                    primary.Play();
                }
                return;
            }
            fadeRoutine = StartCoroutine(Crossfade(clip, duration));
        }

        public void Stop(float fade = -1f)
        {
            playingId = null;
            if (fadeRoutine != null)
            {
                StopCoroutine(fadeRoutine);
                fadeRoutine = null;
            }
            if (primary != null) primary.Stop();
            if (secondary != null) secondary.Stop();
        }

        public void SetVolume(float volume)
        {
            baseVolume = Mathf.Clamp01(volume);
            if (primary != null && fadeRoutine == null) primary.volume = TargetVolume;
        }

        /// <summary>Приглушить/вернуть музыку под речью (вызывает VoiceDirector).</summary>
        public void Duck(bool on)
        {
            if (ducked == on) return;
            ducked = on;
            if (primary != null && fadeRoutine == null) primary.volume = TargetVolume;
        }

        private IEnumerator Crossfade(AudioClip clip, float duration)
        {
            secondary.clip = clip;
            secondary.volume = 0f;
            secondary.Play();

            float startPrimary = primary.volume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(elapsed / duration);
                primary.volume = Mathf.Lerp(startPrimary, 0f, k);
                secondary.volume = Mathf.Lerp(0f, TargetVolume, k);
                yield return null;
            }

            primary.Stop();
            AudioSource tmp = primary;
            primary = secondary;
            secondary = tmp;
            secondary.volume = 0f;
            primary.volume = TargetVolume;
            fadeRoutine = null;
        }
    }
}
