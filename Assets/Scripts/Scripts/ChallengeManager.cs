using System;
using System.Collections.Generic;
using UnityEngine;

namespace Vocabulary
{
    public static class ChallengeManager
    {
        private const string TotalXpKey = "Vocabulary_TotalXP";
        private const string WordStatePrefix = "WordState_";
        private const int UnlockedStateValue = 2;
        private const int MasteredStateValue = 3;

        private const string ActivePeriodStartPrefix = "Challenge_ActivePeriodStart_";
        private const string CyclePagePrefix = "Challenge_CyclePage_";
        private const string ChallengeProgressPrefix = "Challenge_Progress_";
        private const string ChallengeClaimedPrefix = "Challenge_Claimed_";
        private const string BaseUnlockedCountPrefix = "Challenge_BaseUnlocked_";
        private const string BaseMasteredCountPrefix = "Challenge_BaseMastered_";
        private const string CorrectStreakPrefix = "Challenge_CorrectStreak_";
        private const string SurvivalStreakPrefix = "Challenge_SurvivalStreak_";
        private const string WrongShotCountPrefix = "Challenge_WrongShotCount_";
        private const string TotalAnswersCountPrefix = "Challenge_TotalAnswersCount_";
        private const string CorrectAnswersCountPrefix = "Challenge_CorrectAnswersCount_";

        private static ChallengeDatabaseSO _database;
        private static readonly List<ChallengeDefinitionSO> _dailyChallenges = new List<ChallengeDefinitionSO>();
        private static readonly List<ChallengeDefinitionSO> _weeklyChallenges = new List<ChallengeDefinitionSO>();
        private static readonly Dictionary<ChallengeFrequency, long> _activePeriodStarts = new Dictionary<ChallengeFrequency, long>();

        public static event Action OnChallengesChanged;

        public static IReadOnlyList<ChallengeDefinitionSO> DailyChallenges => _dailyChallenges;
        public static IReadOnlyList<ChallengeDefinitionSO> WeeklyChallenges => _weeklyChallenges;

        public static IReadOnlyList<ChallengeDefinitionSO> GetVisibleChallenges(ChallengeFrequency frequency)
        {
            List<ChallengeDefinitionSO> source = frequency == ChallengeFrequency.Daily ? _dailyChallenges : _weeklyChallenges;
            int visibleCount = GetVisibleCount(frequency);
            if (source.Count <= visibleCount)
            {
                return source;
            }

            List<ChallengeDefinitionSO> visible = new List<ChallengeDefinitionSO>();
            List<int> indexes = GetVisibleIndexes(frequency, source.Count, visibleCount);
            for (int i = 0; i < indexes.Count; i++)
            {
                visible.Add(source[indexes[i]]);
            }

            return visible;
        }

        public static void Initialize(ChallengeDatabaseSO database)
        {
            _database = database;
            BuildChallengeLists();
            EnsurePeriods();
            RecalculateWordBasedProgress();
            NotifyChanged();
        }

        public static void TickPeriodRefresh()
        {
            bool periodChanged = EnsurePeriods();
            if (!periodChanged)
            {
                return;
            }

            RecalculateWordBasedProgress();
            PlayerPrefs.Save();
            NotifyChanged();
        }

        public static void RecordQuestionResult(bool isCorrect, bool countsAsWithoutGameOverAnswer)
        {
            bool anyChanged = false;
            long dailyStart = GetPeriodStart(ChallengeFrequency.Daily);
            long weeklyStart = GetPeriodStart(ChallengeFrequency.Weekly);
            string dailyToken = GetPeriodToken(ChallengeFrequency.Daily, dailyStart);
            string weeklyToken = GetPeriodToken(ChallengeFrequency.Weekly, weeklyStart);

            anyChanged |= IncrementCounter(TotalAnswersCountPrefix, dailyToken, 1);
            anyChanged |= IncrementCounter(TotalAnswersCountPrefix, weeklyToken, 1);

            if (isCorrect)
            {
                anyChanged |= IncrementCounter(CorrectAnswersCountPrefix, dailyToken, 1);
                anyChanged |= IncrementCounter(CorrectAnswersCountPrefix, weeklyToken, 1);

                anyChanged |= IncrementCounter(CorrectStreakPrefix, dailyToken, 1);
                anyChanged |= IncrementCounter(CorrectStreakPrefix, weeklyToken, 1);
            }
            else
            {
                anyChanged |= SetCounter(CorrectStreakPrefix, dailyToken, 0);
                anyChanged |= SetCounter(CorrectStreakPrefix, weeklyToken, 0);
            }

            if (countsAsWithoutGameOverAnswer)
            {
                anyChanged |= IncrementCounter(SurvivalStreakPrefix, dailyToken, 1);
                anyChanged |= IncrementCounter(SurvivalStreakPrefix, weeklyToken, 1);
            }

            RecalculateProgressFromCounters();
            if (anyChanged)
            {
                PlayerPrefs.Save();
            }
        }

        public static void RecordWrongAnswerShot()
        {
            long dailyStart = GetPeriodStart(ChallengeFrequency.Daily);
            long weeklyStart = GetPeriodStart(ChallengeFrequency.Weekly);
            string dailyToken = GetPeriodToken(ChallengeFrequency.Daily, dailyStart);
            string weeklyToken = GetPeriodToken(ChallengeFrequency.Weekly, weeklyStart);

            bool changed = false;
            changed |= IncrementCounter(WrongShotCountPrefix, dailyToken, 1);
            changed |= IncrementCounter(WrongShotCountPrefix, weeklyToken, 1);
            RecalculateProgressFromCounters();
            if (changed)
            {
                PlayerPrefs.Save();
            }
        }

        public static void RecordGameOver()
        {
            long dailyStart = GetPeriodStart(ChallengeFrequency.Daily);
            long weeklyStart = GetPeriodStart(ChallengeFrequency.Weekly);
            string dailyToken = GetPeriodToken(ChallengeFrequency.Daily, dailyStart);
            string weeklyToken = GetPeriodToken(ChallengeFrequency.Weekly, weeklyStart);
            bool changed = false;
            changed |= SetCounter(SurvivalStreakPrefix, dailyToken, 0);
            changed |= SetCounter(SurvivalStreakPrefix, weeklyToken, 0);
            RecalculateProgressFromCounters();
            if (changed)
            {
                PlayerPrefs.Save();
            }
        }

        public static void RefreshWordStateChallenges()
        {
            RecalculateWordBasedProgress();
            PlayerPrefs.Save();
        }

        public static int GetCurrentProgress(ChallengeDefinitionSO challenge)
        {
            if (challenge == null)
            {
                return 0;
            }

            long periodStart = GetPeriodStart(challenge.frequency);
            return PlayerPrefs.GetInt(GetProgressKey(challenge.challengeId, challenge.frequency, periodStart), 0);
        }

        public static bool IsCompleted(ChallengeDefinitionSO challenge)
        {
            if (challenge == null)
            {
                return false;
            }

            int target = Mathf.Max(1, challenge.targetValue);
            return GetCurrentProgress(challenge) >= target;
        }

        public static bool IsClaimed(ChallengeDefinitionSO challenge)
        {
            if (challenge == null)
            {
                return false;
            }

            long periodStart = GetPeriodStart(challenge.frequency);
            return PlayerPrefs.GetInt(GetClaimedKey(challenge.challengeId, challenge.frequency, periodStart), 0) == 1;
        }

        public static bool TryClaimReward(ChallengeDefinitionSO challenge, int rewardAmount)
        {
            if (challenge == null || !IsCompleted(challenge) || IsClaimed(challenge))
            {
                return false;
            }

            if (rewardAmount > 0)
            {
                int totalXp = PlayerPrefs.GetInt(TotalXpKey, 0);
                PlayerPrefs.SetInt(TotalXpKey, totalXp + rewardAmount);
            }

            long periodStart = GetPeriodStart(challenge.frequency);
            PlayerPrefs.SetInt(GetClaimedKey(challenge.challengeId, challenge.frequency, periodStart), 1);
            PlayerPrefs.Save();
            NotifyChanged();
            return true;
        }

        private static void BuildChallengeLists()
        {
            _dailyChallenges.Clear();
            _weeklyChallenges.Clear();

            if (_database == null || _database.challenges == null)
            {
                return;
            }

            for (int i = 0; i < _database.challenges.Count; i++)
            {
                ChallengeDefinitionSO challenge = _database.challenges[i];
                if (challenge == null || string.IsNullOrWhiteSpace(challenge.challengeId))
                {
                    continue;
                }

                if (challenge.frequency == ChallengeFrequency.Daily)
                {
                    _dailyChallenges.Add(challenge);
                }
                else
                {
                    _weeklyChallenges.Add(challenge);
                }
            }
        }

        private static bool EnsurePeriods()
        {
            bool changed = false;
            changed |= EnsurePeriod(ChallengeFrequency.Daily, TimeSpan.FromDays(1));
            changed |= EnsurePeriod(ChallengeFrequency.Weekly, TimeSpan.FromDays(7));
            return changed;
        }

        private static bool EnsurePeriod(ChallengeFrequency frequency, TimeSpan duration)
        {
            string startKey = ActivePeriodStartPrefix + (int)frequency;
            long nowTicks = DateTime.UtcNow.Ticks;
            long storedStart = 0;
            long.TryParse(PlayerPrefs.GetString(startKey, "0"), out storedStart);

            bool needsNewPeriod = storedStart <= 0 || (new DateTime(nowTicks) - new DateTime(storedStart)) >= duration;
            if (needsNewPeriod)
            {
                storedStart = nowTicks;
                PlayerPrefs.SetString(startKey, storedStart.ToString());
                AdvanceCyclePage(frequency);
                InitializePeriodBaselines(frequency, storedStart);
            }

            bool changed = !_activePeriodStarts.ContainsKey(frequency) || _activePeriodStarts[frequency] != storedStart;
            _activePeriodStarts[frequency] = storedStart;
            return changed;
        }

        private static void InitializePeriodBaselines(ChallengeFrequency frequency, long periodStart)
        {
            string periodToken = GetPeriodToken(frequency, periodStart);
            GetWordStateCounts(out int unlockedCount, out int masteredCount);
            PlayerPrefs.SetInt(BaseUnlockedCountPrefix + periodToken, unlockedCount);
            PlayerPrefs.SetInt(BaseMasteredCountPrefix + periodToken, masteredCount);
            PlayerPrefs.SetInt(CorrectStreakPrefix + periodToken, 0);
            PlayerPrefs.SetInt(SurvivalStreakPrefix + periodToken, 0);
            PlayerPrefs.SetInt(WrongShotCountPrefix + periodToken, 0);
            PlayerPrefs.SetInt(TotalAnswersCountPrefix + periodToken, 0);
            PlayerPrefs.SetInt(CorrectAnswersCountPrefix + periodToken, 0);
        }

        private static void RecalculateProgressFromCounters()
        {
            UpdateAllChallengeProgresses();
            NotifyChanged();
        }

        private static void RecalculateWordBasedProgress()
        {
            UpdateAllChallengeProgresses();
            NotifyChanged();
        }

        private static void UpdateAllChallengeProgresses()
        {
            for (int i = 0; i < _dailyChallenges.Count; i++)
            {
                UpdateChallengeProgress(_dailyChallenges[i]);
            }

            for (int i = 0; i < _weeklyChallenges.Count; i++)
            {
                UpdateChallengeProgress(_weeklyChallenges[i]);
            }
        }

        private static void UpdateChallengeProgress(ChallengeDefinitionSO challenge)
        {
            if (challenge == null)
            {
                return;
            }

            long periodStart = GetPeriodStart(challenge.frequency);
            int progressValue = CalculateProgress(challenge, challenge.frequency, periodStart);
            SetProgress(challenge.challengeId, challenge.frequency, periodStart, progressValue);
        }

        private static int CalculateProgress(ChallengeDefinitionSO challenge, ChallengeFrequency frequency, long periodStart)
        {
            string periodToken = GetPeriodToken(frequency, periodStart);
            switch (challenge.metric)
            {
                case ChallengeMetric.CorrectAnswers:
                    return PlayerPrefs.GetInt(CorrectAnswersCountPrefix + periodToken, 0);
                case ChallengeMetric.CorrectStreak:
                    return PlayerPrefs.GetInt(CorrectStreakPrefix + periodToken, 0);
                case ChallengeMetric.WrongAnswersShot:
                    return PlayerPrefs.GetInt(WrongShotCountPrefix + periodToken, 0);
                case ChallengeMetric.TotalAnswers:
                    return PlayerPrefs.GetInt(TotalAnswersCountPrefix + periodToken, 0);
                case ChallengeMetric.AnswersWithoutGameOver:
                    return PlayerPrefs.GetInt(SurvivalStreakPrefix + periodToken, 0);
                case ChallengeMetric.UnlockWords:
                    return GetUnlockedDelta(frequency, periodStart);
                case ChallengeMetric.MasterWords:
                    return GetMasteredDelta(frequency, periodStart);
                case ChallengeMetric.UnlockPlusMasterTotal:
                    return GetUnlockedDelta(frequency, periodStart) + GetMasteredDelta(frequency, periodStart);
                default:
                    return 0;
            }
        }

        private static int GetUnlockedDelta(ChallengeFrequency frequency, long periodStart)
        {
            string periodToken = GetPeriodToken(frequency, periodStart);
            GetWordStateCounts(out int currentUnlocked, out _);
            int baseUnlocked = PlayerPrefs.GetInt(BaseUnlockedCountPrefix + periodToken, currentUnlocked);
            return Mathf.Max(0, currentUnlocked - baseUnlocked);
        }

        private static int GetMasteredDelta(ChallengeFrequency frequency, long periodStart)
        {
            string periodToken = GetPeriodToken(frequency, periodStart);
            GetWordStateCounts(out _, out int currentMastered);
            int baseMastered = PlayerPrefs.GetInt(BaseMasteredCountPrefix + periodToken, currentMastered);
            return Mathf.Max(0, currentMastered - baseMastered);
        }

        private static void GetWordStateCounts(out int unlockedCount, out int masteredCount)
        {
            unlockedCount = 0;
            masteredCount = 0;

            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                return;
            }

            List<WordData> words = DictionaryManager.Instance.GetAllWords();
            if (words == null)
            {
                return;
            }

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
        }

        private static bool IncrementCounter(string counterPrefix, string periodToken, int amount)
        {
            string key = counterPrefix + periodToken;
            int current = PlayerPrefs.GetInt(key, 0);
            int updated = current + amount;
            if (updated == current)
            {
                return false;
            }

            PlayerPrefs.SetInt(key, updated);
            return true;
        }

        private static bool SetCounter(string counterPrefix, string periodToken, int value)
        {
            string key = counterPrefix + periodToken;
            int current = PlayerPrefs.GetInt(key, 0);
            if (current == value)
            {
                return false;
            }

            PlayerPrefs.SetInt(key, value);
            return true;
        }

        private static void SetProgress(string challengeId, ChallengeFrequency frequency, long periodStart, int progressValue)
        {
            string progressKey = GetProgressKey(challengeId, frequency, periodStart);
            int current = PlayerPrefs.GetInt(progressKey, 0);
            if (current == progressValue)
            {
                return;
            }

            PlayerPrefs.SetInt(progressKey, progressValue);
        }

        private static long GetPeriodStart(ChallengeFrequency frequency)
        {
            EnsurePeriods();
            return _activePeriodStarts[frequency];
        }

        private static string GetProgressKey(string challengeId, ChallengeFrequency frequency, long periodStart)
        {
            return ChallengeProgressPrefix + challengeId + "_" + (int)frequency + "_" + periodStart;
        }

        private static string GetClaimedKey(string challengeId, ChallengeFrequency frequency, long periodStart)
        {
            return ChallengeClaimedPrefix + challengeId + "_" + (int)frequency + "_" + periodStart;
        }

        private static string GetPeriodToken(ChallengeFrequency frequency, long periodStart)
        {
            return ((int)frequency).ToString() + "_" + periodStart;
        }

        private static int GetVisibleCount(ChallengeFrequency frequency)
        {
            if (_database == null)
            {
                return 3;
            }

            if (frequency == ChallengeFrequency.Daily)
            {
                return Mathf.Max(1, _database.visibleDailyCount);
            }

            return Mathf.Max(1, _database.visibleWeeklyCount);
        }

        private static List<int> GetVisibleIndexes(ChallengeFrequency frequency, int totalCount, int visibleCount)
        {
            List<int> result = new List<int>();
            if (totalCount <= 0 || visibleCount <= 0)
            {
                return result;
            }

            visibleCount = Mathf.Min(visibleCount, totalCount);
            if (_database != null && _database.randomOrder)
            {
                return BuildRandomIndexesForPeriod(frequency, totalCount, visibleCount);
            }

            int cyclePage = GetCyclePage(frequency);
            int pageCount = Mathf.CeilToInt((float)totalCount / visibleCount);
            int normalizedPage = pageCount > 0 ? Mathf.Abs(cyclePage) % pageCount : 0;
            int startIndex = normalizedPage * visibleCount;

            for (int i = 0; i < visibleCount; i++)
            {
                int index = (startIndex + i) % totalCount;
                result.Add(index);
            }

            return result;
        }

        private static List<int> BuildRandomIndexesForPeriod(ChallengeFrequency frequency, int totalCount, int visibleCount)
        {
            List<int> pool = new List<int>();
            for (int i = 0; i < totalCount; i++)
            {
                pool.Add(i);
            }

            long periodStart = GetPeriodStart(frequency);
            int seed = unchecked((int)(periodStart ^ ((long)frequency << 32)));
            System.Random random = new System.Random(seed);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                int temp = pool[i];
                pool[i] = pool[j];
                pool[j] = temp;
            }

            List<int> result = new List<int>();
            for (int i = 0; i < visibleCount; i++)
            {
                result.Add(pool[i]);
            }

            return result;
        }

        private static void AdvanceCyclePage(ChallengeFrequency frequency)
        {
            string key = CyclePagePrefix + (int)frequency;
            int current = PlayerPrefs.GetInt(key, -1);
            PlayerPrefs.SetInt(key, current + 1);
        }

        private static int GetCyclePage(ChallengeFrequency frequency)
        {
            string key = CyclePagePrefix + (int)frequency;
            return PlayerPrefs.GetInt(key, 0);
        }

        private static void NotifyChanged()
        {
            OnChallengesChanged?.Invoke();
        }
    }
}
