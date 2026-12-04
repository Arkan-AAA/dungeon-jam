using DeepBelow.Core;
using UnityEngine;

namespace DeepBelow.Narrative
{
    /// <summary>
    /// Считает доверие по шагам на голос и прочтению журнала (GLOSSARY, «Доверие»).
    /// Тир 2 — два шага на голос, тир 3 — журнал и три шага. Доверие только растёт.
    /// Слушает GameEvents.FlagSet, пишет GameState.TrustTier.
    /// </summary>
    public class TrustSystem : MonoBehaviour
    {
        private const string JournalFlag = "read_journal";
        private const string FollowPrefix = "followed_voice_";
        private const int Tier2Steps = 2;
        private const int Tier3Steps = 3;
        private const int MaxFollowed = 3;

        private int followedSteps;
        private bool journalRead;

        private void OnEnable()
        {
            // После загрузки сейва флаги уже стоят, события не публикуются — пересчитываем сами.
            journalRead = GameState.HasFlag(JournalFlag);
            followedSteps = CountFollowed();
            Apply();
            GameEvents.FlagSet += OnFlagSet;
        }

        private void OnDisable()
        {
            GameEvents.FlagSet -= OnFlagSet;
        }

        private void OnFlagSet(string id)
        {
            if (id == JournalFlag)
            {
                journalRead = true;
            }
            else if (!string.IsNullOrEmpty(id) && id.StartsWith(FollowPrefix))
            {
                followedSteps = CountFollowed();
            }
            else
            {
                return;
            }
            Apply();
        }

        private void Apply()
        {
            int target = 1;
            if (journalRead && followedSteps >= Tier3Steps) target = 3;
            else if (followedSteps >= Tier2Steps) target = 2;

            if (target > GameState.TrustTier) GameState.TrustTier = target;
        }

        private static int CountFollowed()
        {
            int count = 0;
            for (int i = 1; i <= MaxFollowed; i++)
            {
                if (GameState.HasFlag(FollowPrefix + i)) count++;
            }
            return count;
        }
    }
}
