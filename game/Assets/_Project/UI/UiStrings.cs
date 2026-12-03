using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>Строки интерфейса (ключи ui_*) из StreamingAssets/content/ui.json. Нет ключа — вернётся сам ключ.</summary>
    public static class UiStrings
    {
        private static Dictionary<string, string> strings;

        [Serializable] private class Entry { public string id; public string text; }
        [Serializable] private class FileData { public Entry[] strings; }

        public static string Get(string id) => TryGet(id, out string text) ? text : id ?? string.Empty;

        public static bool TryGet(string id, out string text)
        {
            text = null;
            if (string.IsNullOrEmpty(id)) return false;
            if (strings == null) Load();
            return strings.TryGetValue(id, out text);
        }

        private static void Load()
        {
            strings = new Dictionary<string, string>();
            string path = Path.Combine(Application.streamingAssetsPath, "content", "ui.json");
            if (!File.Exists(path))
            {
                Debug.LogError($"[UiStrings] нет файла {path}");
                return;
            }
            try
            {
                var data = JsonUtility.FromJson<FileData>(File.ReadAllText(path));
                if (data?.strings == null) return;
                foreach (var e in data.strings)
                    if (!string.IsNullOrEmpty(e.id)) strings[e.id] = e.text ?? string.Empty;
            }
            catch (Exception e)
            {
                Debug.LogError($"[UiStrings] ui.json: {e.Message}");
            }
        }
    }
}
