using System.Collections.Generic;
using UnityEngine;

namespace Vocabulary
{
    [System.Serializable]
    public class ProgressionTier
    {
        [Min(1)] public int requiredProgressXp = 200;
        [Min(0)] public int rewardCoins = 100;
        public string rewardLabel = "";
    }

    [CreateAssetMenu(fileName = "ProgressionRewardDatabase", menuName = "Vocabulary/Progression Reward Database")]
    public class ProgressionRewardDatabaseSO : ScriptableObject
    {
        public List<ProgressionTier> tiers = new List<ProgressionTier>();
    }
}
