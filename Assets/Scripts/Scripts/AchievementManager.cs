using System;
using System.Collections.Generic;
using UnityEngine;
using Vocabulary;

public static class AchievementManager
{
    private const string MissionCompletedPrefix = "Achievement_MissionCompleted_";
    private const string MissionClaimedPrefix = "Achievement_MissionClaimed_";
    private const string CorrectStreakKey = "Achievement_CorrectStreak";
    private const string SurvivalAnswersKey = "Achievement_SurvivalAnswers";
    private const string PowerUsedCountKey = "Achievement_PowerUsedCount";
    private const string TotalXpKey = "Vocabulary_TotalXP";
    private const string WordStatePrefix = "WordState_";
    private const int UnlockedStateValue = 2;
    private const int MasteredStateValue = 3;

    public static event Action OnAchievementsChanged;

    private static AchievementDatabaseSO _database;
    private static readonly List<AchievementDefinitionSO> _orderedMissions = new List<AchievementDefinitionSO>();

    public static IReadOnlyList<AchievementDefinitionSO> OrderedMissions => _orderedMissions;

    public static void Initialize(AchievementDatabaseSO database)
    {
        _database = database;
        BuildMissionList();
        RefreshMilestoneAchievementsFromWordStates();
        NotifyChanged();
    }

    public static bool IsMissionCompleted(AchievementDefinitionSO mission)
    {
        if (!IsValidMission(mission))
        {
            return false;
        }

        return PlayerPrefs.GetInt(MissionCompletedPrefix + mission.achievementId, 0) == 1;
    }

    public static bool IsMissionClaimed(AchievementDefinitionSO mission)
    {
        if (!IsValidMission(mission))
        {
            return false;
        }

        return PlayerPrefs.GetInt(MissionClaimedPrefix + mission.achievementId, 0) == 1;
    }

    public static bool TryClaimReward(AchievementDefinitionSO mission, int rewardAmount)
    {
        if (!IsValidMission(mission) || !IsMissionCompleted(mission) || IsMissionClaimed(mission))
        {
            return false;
        }

        if (rewardAmount > 0)
        {
            int totalXp = PlayerPrefs.GetInt(TotalXpKey, 0);
            totalXp += rewardAmount;
            PlayerPrefs.SetInt(TotalXpKey, totalXp);
        }

        PlayerPrefs.SetInt(MissionClaimedPrefix + mission.achievementId, 1);
        PlayerPrefs.Save();
        NotifyChanged();
        return true;
    }

    public static int GetMissionTargetProgress(AchievementDefinitionSO mission)
    {
        if (!IsValidMission(mission))
        {
            return 1;
        }

        return Mathf.Max(1, mission.targetValue);
    }

    public static int GetMissionCurrentProgress(AchievementDefinitionSO mission)
    {
        if (!IsValidMission(mission))
        {
            return 0;
        }

        switch (mission.metric)
        {
            case AchievementMetric.UnlockWords:
                return GetUnlockedWordCount();

            case AchievementMetric.MasterWords:
                return GetMasteredWordCount();

            case AchievementMetric.CorrectStreak:
                return PlayerPrefs.GetInt(CorrectStreakKey, 0);

            case AchievementMetric.AnswersWithoutGameOver:
                return PlayerPrefs.GetInt(SurvivalAnswersKey, 0);

            case AchievementMetric.UsePower:
                return PlayerPrefs.GetInt(PowerUsedCountKey, 0);

            default:
                return 0;
        }
    }

    public static void RefreshMilestoneAchievementsFromWordStates()
    {
        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            return;
        }

        int unlockedCount = 0;
        int masteredCount = 0;

        List<WordData> words = DictionaryManager.Instance.GetAllWords();
        for (int i = 0; i < words.Count; i++)
        {
            WordData word = words[i];
            if (word == null || string.IsNullOrWhiteSpace(word.word))
            {
                continue;
            }

            int state = PlayerPrefs.GetInt(WordStatePrefix + word.word, 0);
            if (state == UnlockedStateValue || state == MasteredStateValue)
            {
                unlockedCount++;
            }

            if (state == MasteredStateValue)
            {
                masteredCount++;
            }
        }

        bool anyChanged = false;
        for (int i = 0; i < _orderedMissions.Count; i++)
        {
            AchievementDefinitionSO mission = _orderedMissions[i];
            if (mission == null)
            {
                continue;
            }

            bool reached = false;
            int target = Mathf.Max(1, mission.targetValue);
            switch (mission.metric)
            {
                case AchievementMetric.UnlockWords:
                    reached = unlockedCount >= target;
                    break;
                case AchievementMetric.MasterWords:
                    reached = masteredCount >= target;
                    break;
                case AchievementMetric.CorrectStreak:
                    reached = PlayerPrefs.GetInt(CorrectStreakKey, 0) >= target;
                    break;
                case AchievementMetric.AnswersWithoutGameOver:
                    reached = PlayerPrefs.GetInt(SurvivalAnswersKey, 0) >= target;
                    break;
                case AchievementMetric.UsePower:
                    reached = PlayerPrefs.GetInt(PowerUsedCountKey, 0) >= target;
                    break;
            }

            anyChanged |= SetCompletedIfReached(mission, reached);
        }

        if (anyChanged)
        {
            PlayerPrefs.Save();
            NotifyChanged();
        }
    }

    public static void RecordQuizAnswer(bool isCorrect)
    {
        int streak = isCorrect ? PlayerPrefs.GetInt(CorrectStreakKey, 0) + 1 : 0;
        PlayerPrefs.SetInt(CorrectStreakKey, streak);

        bool anyChanged = false;
        for (int i = 0; i < _orderedMissions.Count; i++)
        {
            AchievementDefinitionSO mission = _orderedMissions[i];
            if (mission == null || mission.metric != AchievementMetric.CorrectStreak)
            {
                continue;
            }

            anyChanged |= SetCompletedIfReached(mission, streak >= Mathf.Max(1, mission.targetValue));
        }

        if (anyChanged)
        {
            PlayerPrefs.Save();
            NotifyChanged();
        }
    }

    public static void ResetCorrectStreak()
    {
        PlayerPrefs.SetInt(CorrectStreakKey, 0);
    }

    public static void RecordSpaceShooterAnswerWithoutGameOver()
    {
        int count = PlayerPrefs.GetInt(SurvivalAnswersKey, 0) + 1;
        PlayerPrefs.SetInt(SurvivalAnswersKey, count);

        bool changed = false;
        for (int i = 0; i < _orderedMissions.Count; i++)
        {
            AchievementDefinitionSO mission = _orderedMissions[i];
            if (mission == null || mission.metric != AchievementMetric.AnswersWithoutGameOver)
            {
                continue;
            }

            changed |= SetCompletedIfReached(mission, count >= Mathf.Max(1, mission.targetValue));
        }

        if (changed)
        {
            PlayerPrefs.Save();
            NotifyChanged();
        }
    }

    public static void RecordSpaceShooterGameOver()
    {
        PlayerPrefs.SetInt(SurvivalAnswersKey, 0);
    }

    public static void RecordPowerUsed()
    {
        int usedCount = PlayerPrefs.GetInt(PowerUsedCountKey, 0) + 1;
        PlayerPrefs.SetInt(PowerUsedCountKey, usedCount);

        bool changed = false;
        for (int i = 0; i < _orderedMissions.Count; i++)
        {
            AchievementDefinitionSO mission = _orderedMissions[i];
            if (mission == null || mission.metric != AchievementMetric.UsePower)
            {
                continue;
            }

            changed |= SetCompletedIfReached(mission, usedCount >= Mathf.Max(1, mission.targetValue));
        }

        if (changed)
        {
            PlayerPrefs.Save();
            NotifyChanged();
        }
    }

    private static void BuildMissionList()
    {
        _orderedMissions.Clear();
        if (_database == null || _database.achievements == null)
        {
            return;
        }

        for (int i = 0; i < _database.achievements.Count; i++)
        {
            AchievementDefinitionSO mission = _database.achievements[i];
            if (!IsValidMission(mission))
            {
                continue;
            }

            _orderedMissions.Add(mission);
        }
    }

    private static bool SetCompletedIfReached(AchievementDefinitionSO mission, bool reached)
    {
        if (!IsValidMission(mission) || !reached || IsMissionCompleted(mission))
        {
            return false;
        }

        PlayerPrefs.SetInt(MissionCompletedPrefix + mission.achievementId, 1);
        return true;
    }

    private static bool IsValidMission(AchievementDefinitionSO mission)
    {
        return mission != null && !string.IsNullOrWhiteSpace(mission.achievementId);
    }

    private static void NotifyChanged()
    {
        OnAchievementsChanged?.Invoke();
    }

    private static int GetUnlockedWordCount()
    {
        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            return 0;
        }

        int unlockedCount = 0;
        List<WordData> words = DictionaryManager.Instance.GetAllWords();
        for (int i = 0; i < words.Count; i++)
        {
            WordData word = words[i];
            if (word == null || string.IsNullOrWhiteSpace(word.word))
            {
                continue;
            }

            int state = PlayerPrefs.GetInt(WordStatePrefix + word.word, 0);
            if (state == UnlockedStateValue || state == MasteredStateValue)
            {
                unlockedCount++;
            }
        }

        return unlockedCount;
    }

    private static int GetMasteredWordCount()
    {
        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            return 0;
        }

        int masteredCount = 0;
        List<WordData> words = DictionaryManager.Instance.GetAllWords();
        for (int i = 0; i < words.Count; i++)
        {
            WordData word = words[i];
            if (word == null || string.IsNullOrWhiteSpace(word.word))
            {
                continue;
            }

            int state = PlayerPrefs.GetInt(WordStatePrefix + word.word, 0);
            if (state == MasteredStateValue)
            {
                masteredCount++;
            }
        }

        return masteredCount;
    }
}
