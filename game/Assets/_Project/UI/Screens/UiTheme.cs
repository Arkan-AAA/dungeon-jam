using UnityEngine;

namespace DeepBelow.UI
{
    /// <summary>
    /// Оформление меню, паузы, настроек и интро: шрифты, фоны, музыка, звуки интерфейса.
    /// Один ассет на проект: Assets/_Project/Resources/UiTheme.asset (грузится через Resources).
    /// Цвета — палитра брифа: база #14131A, тёплый #E8A33A, кристалл #7C4DFF.
    /// </summary>
    [CreateAssetMenu(menuName = "DeepBelow/UI Theme", fileName = "UiTheme")]
    public class UiTheme : ScriptableObject
    {
        [Header("Шрифты")]
        public Font sans;
        public Font serifLight;
        public Font serif;

        [Header("Фоны")]
        [Tooltip("Главное меню: копёр зимой (кадр пролога 1).")]
        public Texture menuBackground;
        [Tooltip("Настройки и титры: комната с телефоном (кадр пролога 5).")]
        public Texture settingsBackground;

        [Header("Звук")]
        public AudioClip menuMusic;
        public AudioClip hover;
        public AudioClip click;

        public static readonly Color Base = new Color32(0x14, 0x13, 0x1A, 0xFF);
        public static readonly Color Amber = new Color32(0xE8, 0xA3, 0x3A, 0xFF);
        public static readonly Color Violet = new Color32(0x7C, 0x4D, 0xFF, 0xFF);
        public static readonly Color Bone = new Color32(0xE2, 0xDA, 0xCC, 0xFF);
        public static readonly Color Dim = new Color32(0x8C, 0x86, 0x7E, 0xFF);
        public static readonly Color Disabled = new Color32(0x50, 0x4C, 0x48, 0xFF);

        private static UiTheme cached;

        /// <summary>Тема из Resources. Нет ассета — пустая тема со встроенным шрифтом, чтобы меню не падало.</summary>
        public static UiTheme Load()
        {
            if (cached != null) return cached;
            cached = Resources.Load<UiTheme>("UiTheme");
            if (cached == null)
            {
                Debug.LogError("[UiTheme] нет Assets/_Project/Resources/UiTheme.asset");
                cached = CreateInstance<UiTheme>();
            }
            var fallback = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (cached.sans == null) cached.sans = fallback;
            if (cached.serifLight == null) cached.serifLight = cached.serif != null ? cached.serif : cached.sans;
            if (cached.serif == null) cached.serif = cached.serifLight;
            return cached;
        }
    }
}
