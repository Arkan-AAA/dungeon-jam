using System.Collections.Generic;

namespace DeepBelow.Core
{
    /// <summary>
    /// Состояние прохождения. Единственный способ передать данные между сценами (TECH §6).
    /// </summary>
    public static class GameState
    {
        private const int MinTier = 1;
        private const int MaxTier = 3;

        private static readonly HashSet<string> flags = new HashSet<string>();
        private static int trustTier = MinTier;
        private static string zone;

        /// <summary>Тир доверия 1..3. Событие только при реальном изменении.</summary>
        public static int TrustTier
        {
            get => trustTier;
            set
            {
                // Тир вне диапазона — ошибка вызывающего; зажимаем, чтобы голос не остался без реплик.
                int clamped = value < MinTier ? MinTier : value > MaxTier ? MaxTier : value;
                if (clamped == trustTier) return;
                trustTier = clamped;
                GameEvents.RaiseTrustChanged(trustTier);
            }
        }

        /// <summary>Текущая зона: "z1" | "z2" | "z3". Событие только при смене зоны.</summary>
        public static string Zone
        {
            get => zone;
            set
            {
                if (zone == value) return;
                zone = value;
                if (!string.IsNullOrEmpty(zone)) GameEvents.RaiseZoneEntered(zone);
            }
        }

        public static bool HasFlag(string id) => !string.IsNullOrEmpty(id) && flags.Contains(id);

        /// <summary>Ставит флаг. Повторная установка событие не публикует.</summary>
        public static void SetFlag(string id)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (flags.Add(id)) GameEvents.RaiseFlagSet(id);
        }

        /// <summary>Поставленные флаги — для SaveSystem.</summary>
        internal static IEnumerable<string> Flags => flags;

        /// <summary>Восстановление из сейва. События не публикуются: это не игровые изменения.</summary>
        internal static void Restore(int tier, string savedZone, IEnumerable<string> savedFlags)
        {
            Reset();
            trustTier = tier < MinTier ? MinTier : tier > MaxTier ? MaxTier : tier;
            zone = string.IsNullOrEmpty(savedZone) ? null : savedZone;
            if (savedFlags == null) return;
            foreach (string id in savedFlags)
            {
                if (!string.IsNullOrEmpty(id)) flags.Add(id);
            }
        }

        /// <summary>Новая игра: флаги пусты, тир 1, зоны нет. События не публикуются.</summary>
        public static void Reset()
        {
            flags.Clear();
            trustTier = MinTier;
            zone = null;
        }
    }
}
