using System;
using UnityEngine;

namespace Vocabulary
{
    public static class ProgressionRewardManager
    {
        private const string TotalXpKey = "Vocabulary_TotalXP";
        private const string ProgressXpKey = "Progression_CurrentXp";
        private const string TierIndexKey = "Progression_CurrentTierIndex";

        private static ProgressionRewardDatabaseSO _database;
        public static event Action OnProgressionChanged;

        public static void Initialize(ProgressionRewardDatabaseSO database)
        {
            _database = database;
            NotifyChanged();
        }

        public static int GetCurrentProgressXp()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(ProgressXpKey, 0));
        }

        public static int GetCurrentTierIndex()
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(TierIndexKey, 0));
        }

        public static int GetCurrentTierRequiredXp()
        {
            ProgressionTier tier = GetTier(GetCurrentTierIndex());
            return tier != null ? Mathf.Max(1, tier.requiredProgressXp) : 1;
        }

        public static int GetCurrentTierRewardCoins()
        {
            ProgressionTier tier = GetTier(GetCurrentTierIndex());
            return tier != null ? Mathf.Max(0, tier.rewardCoins) : 0;
        }

        public static string GetCurrentTierRewardLabel()
        {
            ProgressionTier tier = GetTier(GetCurrentTierIndex());
            return tier != null && !string.IsNullOrWhiteSpace(tier.rewardLabel) ? tier.rewardLabel : "";
        }

        public static bool CanClaimCurrentTier()
        {
            return GetCurrentProgressXp() >= GetCurrentTierRequiredXp();
        }

        public static void AddProgressXp(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            int current = GetCurrentProgressXp();
            PlayerPrefs.SetInt(ProgressXpKey, current + amount);
            PlayerPrefs.Save();
            NotifyChanged();
        }

        public static bool TryClaimCurrentTier()
        {
            int required = GetCurrentTierRequiredXp();
            int progress = GetCurrentProgressXp();
            if (progress < required)
            {
                return false;
            }

            int reward = GetCurrentTierRewardCoins();
            if (reward > 0)
            {
                int totalXp = PlayerPrefs.GetInt(TotalXpKey, 0);
                PlayerPrefs.SetInt(TotalXpKey, totalXp + reward);
            }

            PlayerPrefs.SetInt(ProgressXpKey, progress - required);
            PlayerPrefs.SetInt(TierIndexKey, GetCurrentTierIndex() + 1);
            PlayerPrefs.Save();
            NotifyChanged();
            return true;
        }

        private static ProgressionTier GetTier(int index)
        {
            if (_database == null || _database.tiers == null || _database.tiers.Count == 0)
            {
                return null;
            }

            int safeIndex = Mathf.Clamp(index, 0, _database.tiers.Count - 1);
            return _database.tiers[safeIndex];
        }

        private static void NotifyChanged()
        {
            OnProgressionChanged?.Invoke();
        }
    }
}
