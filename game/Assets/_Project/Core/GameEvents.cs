using System;

namespace DeepBelow.Core
{
    /// <summary>
    /// Единственный канал связи между системами (ADR-003).
    /// Подписаться может кто угодно, вызвать событие — только код сборки через Raise*.
    /// </summary>
    public static class GameEvents
    {
        public static event Action<int> TrustChanged;
        public static event Action<string> FlagSet;
        public static event Action<string> ZoneEntered;
        public static event Action<string> LineFinished;
        public static event Action<string> PlayerCaught;

        internal static void RaiseTrustChanged(int tier) => TrustChanged?.Invoke(tier);
        internal static void RaiseFlagSet(string id) => FlagSet?.Invoke(id);
        internal static void RaiseZoneEntered(string zone) => ZoneEntered?.Invoke(zone);
        internal static void RaiseLineFinished(string lineId) => LineFinished?.Invoke(lineId);
        internal static void RaisePlayerCaught(string checkpointId) => PlayerCaught?.Invoke(checkpointId);
    }
}
