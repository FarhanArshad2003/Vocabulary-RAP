using System.Collections.Generic;
using UnityEngine;

namespace Vocabulary
{
    [CreateAssetMenu(fileName = "AchievementDatabase", menuName = "Vocabulary/Achievement Database")]
    public class AchievementDatabaseSO : ScriptableObject
    {
        [Header("All Achievements")]
        public List<AchievementDefinitionSO> achievements = new List<AchievementDefinitionSO>();
    }
}
