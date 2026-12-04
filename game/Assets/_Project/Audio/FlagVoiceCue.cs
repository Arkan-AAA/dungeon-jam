using System;
using System.Collections.Generic;
using DeepBelow.Core;
using DeepBelow.Narrative;
using UnityEngine;

namespace DeepBelow.Audio
{
    /// <summary>
    /// Реплика по флагу: как только сцена ставит флаг, VoiceDirector получает id.
    /// Тексты и клипы живут в JSON, здесь только пары «флаг → реплика».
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

        private readonly HashSet<string> played = new HashSet<string>();

        private void Update()
        {
            if (voice == null || entries == null || EndingManager.ChosenEnding != null) return;
            foreach (Entry entry in entries)
            {
                if (entry == null || string.IsNullOrEmpty(entry.flag) || string.IsNullOrEmpty(entry.voiceId)) continue;
                if (played.Contains(entry.flag) || !GameState.HasFlag(entry.flag)) continue;
                if (!voice.TryPlay(entry.voiceId)) continue;
                played.Add(entry.flag);
            }
        }
    }
}
