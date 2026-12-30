using System.Collections.Generic;
using UnityEngine;

namespace Vocabulary
{
    [CreateAssetMenu(fileName = "ChallengeDatabase", menuName = "Vocabulary/Challenge Database")]
    public class ChallengeDatabaseSO : ScriptableObject
    {
        [Header("Display")]
        [Min(1)] public int visibleDailyCount = 3;
        [Min(1)] public int visibleWeeklyCount = 3;
        public bool randomOrder = false;

        [Header("All Challenges")]
        public List<ChallengeDefinitionSO> challenges = new List<ChallengeDefinitionSO>();
    }
}
