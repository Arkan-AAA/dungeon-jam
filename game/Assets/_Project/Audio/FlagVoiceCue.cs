using System;
using System.Collections.Generic;
using DeepBelow.Core;
using DeepBelow.Enemy;
using DeepBelow.Narrative;
using UnityEngine;

namespace DeepBelow.Audio
{
    /// <summary>
    /// Реплика по флагу: как только сцена ставит флаг, VoiceDirector получает id.
    /// Тексты и клипы живут в JSON, здесь только пары «флаг → реплика».
    /// Реплика ждёт, пока договорит предыдущая и пока Слухач не гонится за игроком.
    /// Если за окно ожидания её так и не взяли (не тот тир доверия, нет requires) — она пропадает,
    /// а не вылетает потом пачкой посреди другой сцены.
    /// </summary>
    public class FlagVoiceCue : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string flag;
            public string voiceId;
        }

        [SerializeField] private VoiceDirector voice;
        [SerializeField] private Entry[] entries;
        [Tooltip("Сколько секунд (без погони и без чужой реплики) реплика пытается сыграть после флага.")]
        [SerializeField] private float window = 6f;

        private readonly HashSet<string> done = new HashSet<string>();
        private readonly Dictionary<string, float> waited = new Dictionary<string, float>();
        private ListenerAI[] listeners;
        private float nextListenerScan;
        private bool wasChasing;

        private void Update()
        {
            if (voice == null || entries == null || EndingManager.ChosenEnding != null) return;
            bool chasing = ListenerChasing();
            if (wasChasing && !chasing) KeepOnlyLatestPending();
            wasChasing = chasing;
            if (voice.IsPlaying || chasing) return;

            foreach (Entry entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.flag) || string.IsNullOrEmpty(entry.voiceId)) continue;
                if (done.Contains(entry.flag) || !GameState.HasFlag(entry.flag)) continue;

                if (voice.TryPlay(entry.voiceId))
                {
                    done.Add(entry.flag);
                    return;   // одна реплика за раз: следующая — когда эта договорит
                }
                waited.TryGetValue(entry.flag, out float t);
                t += Time.deltaTime;
                waited[entry.flag] = t;
                if (t >= window) done.Add(entry.flag);
            }
        }

        /// <summary>После погони — не пачка: из накопившихся реплик остаётся одна, последняя по маршруту.</summary>
        private void KeepOnlyLatestPending()
        {
            Entry keep = null;
            foreach (Entry entry in entries)
                if (entry != null && !string.IsNullOrEmpty(entry.flag) && !done.Contains(entry.flag) && GameState.HasFlag(entry.flag))
                {
                    if (keep != null) done.Add(keep.flag);
                    keep = entry;
                }
        }

        private bool ListenerChasing()
        {
            if (listeners == null || Time.time >= nextListenerScan)
            {
                listeners = FindObjectsByType<ListenerAI>(FindObjectsSortMode.None);
                nextListenerScan = Time.time + 2f;
            }
            foreach (ListenerAI l in listeners)
                if (l != null && l.isActiveAndEnabled && l.State == ListenerState.Chase) return true;
            return false;
        }
    }
}
