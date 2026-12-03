using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DeepBelow.Core
{
    /// <summary>
    /// Читает контент из StreamingAssets/content один раз на SC_Boot (ADR-002).
    /// Пока загружается только flags.json; остальные файлы добавляются вместе с их потребителями.
    /// </summary>
    public static class ContentLoader
    {
        private const string ContentFolder = "content";
        private const string FlagsFile = "flags.json";

        /// <summary>Допустимые флаги из flags.json. Пустое множество, если файл не загрузился.</summary>
        public static HashSet<string> Flags { get; private set; } = new HashSet<string>();

        public static void LoadAll()
        {
            Flags = LoadFlags();
        }

        private static HashSet<string> LoadFlags()
        {
            var result = new HashSet<string>();
            if (!TryReadText(FlagsFile, out string json)) return result;

            // validate_content.py принимает и голый массив, и объект {"flags": [...]}.
            // JsonUtility не читает массив верхнего уровня, поэтому оборачиваем его.
            string trimmed = json.TrimStart();
            if (trimmed.StartsWith("[")) json = "{\"flags\":" + json + "}";

            try
            {
                var data = JsonUtility.FromJson<FlagsData>(json);
                if (data?.flags == null)
                {
                    Debug.LogError($"[ContentLoader] {FlagsFile}: нет списка flags");
                    return result;
                }
                foreach (string id in data.flags)
                {
                    if (!string.IsNullOrEmpty(id)) result.Add(id);
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ContentLoader] {FlagsFile}: не разобран JSON — {e.Message}");
            }
            return result;
        }

        private static bool TryReadText(string fileName, out string text)
        {
            text = null;
            string path = Path.Combine(Application.streamingAssetsPath, ContentFolder, fileName);
            if (!File.Exists(path))
            {
                Debug.LogError($"[ContentLoader] нет файла {path}");
                return false;
            }
            try
            {
                text = File.ReadAllText(path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ContentLoader] не прочитан {path} — {e.Message}");
                return false;
            }
        }

        [Serializable]
        private class FlagsData
        {
            public string[] flags;
        }
    }
}
