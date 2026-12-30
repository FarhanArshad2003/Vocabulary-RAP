using UnityEngine;

namespace Vocabulary
{
    public enum ChallengeFrequency
    {
        Daily = 0,
        Weekly = 1
    }

    public enum ChallengeMetric
    {
        CorrectAnswers = 0,
        CorrectStreak = 1,
        UnlockWords = 2,
        MasterWords = 3,
        WrongAnswersShot = 4,
        TotalAnswers = 5,
        AnswersWithoutGameOver = 6,
        UnlockPlusMasterTotal = 7
    }

    [CreateAssetMenu(fileName = "ChallengeDefinition", menuName = "Vocabulary/Challenge Definition")]
    public class ChallengeDefinitionSO : ScriptableObject
    {
        [Header("Identity")]
        public string challengeId = "daily_answer_5_correct";
        public string challengeTitle = "Daily";
        [TextArea] public string challengeDescription = "Answer 5 questions correctly";

        [Header("Rules")]
        public ChallengeFrequency frequency = ChallengeFrequency.Daily;
        public ChallengeMetric metric = ChallengeMetric.CorrectAnswers;
        public int targetValue = 5;

        [Header("Reward")]
        public int rewardCoins = 50;
    }
}
