using UnityEngine;

namespace Vocabulary
{
    public enum AchievementMetric
    {
        UnlockWords = 0,
        MasterWords = 1,
        CorrectStreak = 2,
        AnswersWithoutGameOver = 3,
        UsePower = 4
    }

    [CreateAssetMenu(fileName = "AchievementDefinition", menuName = "Vocabulary/Achievement Definition")]
    public class AchievementDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string achievementId = "achievement_unlock_5_words";
        public string achievementTitle = "Achievement";
        [TextArea] public string achievementDescription = "Unlock 5 words";

        [Header("Rules")]
        public AchievementMetric metric = AchievementMetric.UnlockWords;
        [Min(1)] public int targetValue = 5;

        [Header("Reward")]
        public int rewardCoins = 0;
    }
}
