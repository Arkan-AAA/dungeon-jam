using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DeepBelow.Narrative
{
    /// <summary>Пара id → текст для подсказок интерфейса (ui.json).</summary>
    [Serializable]
    public class UiTextEntry
    {
        public string id;
        public string text;
    }

    [Serializable]
    public class UiTextList
    {
        public UiTextEntry[] items;
    }

    /// <summary>ui.json в текущей схеме: {"strings": [...]}.</summary>
    [Serializable]
    public class UiStringList
    {
        public UiTextEntry[] strings;
    }

    [Serializable]
    public class EndingTierText
    {
        public int tier;
        public string text;
    }

    [Serializable]
    public class EndingEntry
    {
        public string id;
        public string text;
        public EndingTierText[] tiers;
    }

    [Serializable]
    public class EndingEntryList
    {
        public EndingEntry[] lines;
    }

    /// <summary>
    /// ВРЕМЕННО (до REQ-001/002/004/009): локальное чтение JSON из StreamingAssets,
    /// чтобы VoiceDirector/PromptUI/EndingUI работали без расширения ContentLoader.
    /// Когда ContentLoader научится отдавать эти данные — отключить autoLoad и звать Load().
    /// </summary>
    public static class LocalContent
    {
        private const string Folder = "content";

        public static List<VoiceLine> LoadVoice()
        {
            var result = new List<VoiceLine>();
            foreach (string file in new[] { "voice_z1.json", "voice_z2.json", "voice_z3.json", "voice_hero.json" })
            {
                var data = ReadJson<VoiceLineList>(file, "lines");
                if (data?.lines == null) continue;
                foreach (VoiceLine line in data.lines)
                {
                    if (line != null && !string.IsNullOrEmpty(line.id)) result.Add(line);
                }
            }
            return result;
        }

        /// <summary>Мысли героя: те же VoiceLine, но с флагом и сценой.</summary>
        public static List<VoiceLine> LoadHero()
        {
            var result = new List<VoiceLine>();
            var data = ReadJson<VoiceLineList>("voice_hero.json", "lines");
            if (data?.lines == null) return result;
            foreach (VoiceLine line in data.lines)
                if (line != null && !string.IsNullOrEmpty(line.id)) result.Add(line);
            return result;
        }

        public static Dictionary<string, string> LoadUi()
        {
            var result = new Dictionary<string, string>();

            // Текущая схема: {"strings": [...]}.
            var packed = ReadJson<UiStringList>("ui.json", "strings");
            if (packed?.strings != null)
            {
                foreach (UiTextEntry entry in packed.strings)
                    if (entry != null && !string.IsNullOrEmpty(entry.id)) result[entry.id] = entry.text;
                if (result.Count > 0) return result;
            }

            // Старые схемы: {"items": [...]} и {"entries": [...]}.
            foreach (string field in new[] { "items", "entries" })
            {
                var data = ReadJson<UiTextList>("ui.json", field);
                if (data?.items == null) continue;
                foreach (UiTextEntry entry in data.items)
                    if (entry != null && !string.IsNullOrEmpty(entry.id)) result[entry.id] = entry.text;
                if (result.Count > 0) return result;
            }
            return result;
        }

        public static Dictionary<string, EndingEntry> LoadEndings()
        {
            var result = new Dictionary<string, EndingEntry>();
            var data = ReadJson<EndingEntryList>("endings.json", "lines");
            if (data?.lines == null) return result;
            foreach (EndingEntry entry in data.lines)
            {
                if (entry != null && !string.IsNullOrEmpty(entry.id)) result[entry.id] = entry;
            }
            return result;
        }

        private static T ReadJson<T>(string fileName, string arrayField) where T : class
        {
            string path = Path.Combine(Application.streamingAssetsPath, Folder, fileName);
            if (!File.Exists(path)) return null;
            try
            {
                string json = File.ReadAllText(path).TrimStart();
                // JsonUtility не читает массив верхнего уровня — оборачиваем в поле.
                if (json.StartsWith("[")) json = "{\"" + arrayField + "\":" + json + "}";
                return JsonUtility.FromJson<T>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"[LocalContent] {fileName}: {e.Message}");
                return null;
            }
        }
    }
}
