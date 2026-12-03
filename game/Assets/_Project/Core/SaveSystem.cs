using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace DeepBelow.Core
{
    /// <summary>
    /// save.json в persistentDataPath (TECH §7.1). Пишется на чекпоинтах и при смене зоны, не по таймеру.
    /// </summary>
    public static class SaveSystem
    {
        private const int Version = 1;
        private const string FileName = "save.json";

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>Чекпоинт последней загрузки или сохранения, например "cp_office_desk".</summary>
        public static string Checkpoint { get; private set; }

        /// <summary>Для «Продолжить»: файл есть и прохождение не завершено.</summary>
        public static bool HasSave()
        {
            var data = Read();
            return data != null && !data.finished;
        }

        /// <summary>Сохраняет GameState и чекпоинт.</summary>
        public static void Save(string checkpointId)
        {
            Checkpoint = checkpointId;
            Write(Snapshot(false));
        }

        /// <summary>Финал: следующий запуск предлагает только «Новую игру».</summary>
        public static void MarkFinished()
        {
            Write(Snapshot(true));
        }

        /// <summary>Загружает сейв в GameState. false — сейва нет, он повреждён или завершён.</summary>
        public static bool Load()
        {
            var data = Read();
            if (data == null || data.finished) return false;
            GameState.Restore(data.trust_tier, data.zone, data.flags);
            Checkpoint = data.checkpoint;
            return true;
        }

        /// <summary>Новая игра: сейв удаляется, GameState сбрасывается. Подтверждение спрашивает меню.</summary>
        public static void Clear()
        {
            GameState.Reset();
            Checkpoint = null;
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] не удалён {FilePath} — {e.Message}");
            }
        }

        /// <summary>Сцена зоны по коду из GLOSSARY. null — зона неизвестна.</summary>
        public static string SceneForZone(string zone)
        {
            switch (zone)
            {
                case "z1": return "SC_Zone1_Mine";
                case "z2": return "SC_Zone2_Office";
                case "z3": return "SC_Zone3_Choir";
                default: return null;
            }
        }

        private static SaveData Snapshot(bool finished)
        {
            return new SaveData
            {
                version = Version,
                zone = GameState.Zone,
                checkpoint = Checkpoint,
                trust_tier = GameState.TrustTier,
                flags = new List<string>(GameState.Flags).ToArray(),
                finished = finished,
                saved_at = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:sszzz", CultureInfo.InvariantCulture),
            };
        }

        private static SaveData Read()
        {
            if (!File.Exists(FilePath)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                if (data == null || data.version != Version)
                {
                    Debug.LogError($"[SaveSystem] {FilePath}: неизвестная версия сейва");
                    return null;
                }
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] {FilePath}: не разобран — {e.Message}");
                return null;
            }
        }

        private static void Write(SaveData data)
        {
            // Сначала во временный файл: обрыв записи не должен испортить прежний сейв.
            string tmp = FilePath + ".tmp";
            try
            {
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveSystem] не записан {FilePath} — {e.Message}");
            }
        }

        // Имена полей совпадают с ключами save.json из TECH §7.1.
        [Serializable]
        private class SaveData
        {
            public int version;
            public string zone;
            public string checkpoint;
            public int trust_tier;
            public string[] flags;
            public bool finished;
            public string saved_at;
        }
    }
}
