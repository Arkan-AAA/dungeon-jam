using System;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Одна реплика Архива. Поля совпадают со схемой TECH §4 / voice_z*.json.
    /// Класс только данных: текстов игры в коде нет, они приходят из JSON.
    /// </summary>
    [Serializable]
    public class VoiceLine
    {
        public string id;
        public int tier = 1;
        public string text;
        public string clip;
        public string flag;
        public string after;
        public string scene;
        public float delay;
        public string[] requires;
        public bool once = true;
        public int priority = 5;
    }

    /// <summary>Обёртка для JsonUtility: верхнеуровневый массив он не читает.</summary>
    [Serializable]
    public class VoiceLineList
    {
        public VoiceLine[] lines;
    }
}
