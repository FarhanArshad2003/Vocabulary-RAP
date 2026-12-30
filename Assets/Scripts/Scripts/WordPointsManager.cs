using System;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Manages points for words in gameplay quizzes.
    /// Tracks points per word and updates state to Mastered when reaching 4 points.
    /// Also tracks "Mastered Points" - secret points that continue after Mastered state.
    /// If mastered points go to 0, word reverts to Unlocked state.
    /// </summary>
    public static class WordPointsManager
    {
        private const string POINTS_PREFIX = "WordPoints_";
        private const string MASTERED_POINTS_PREFIX = "MasteredPoints_";
        private const int POINTS_FOR_MASTERED = 4;
        private const int INITIAL_MASTERED_POINTS = 1;

        /// <summary>
        /// Event fired when a word's state changes (Unlocked→Mastered or Mastered→Unlocked).
        /// Parameters: word name, new state (3=Mastered, 2=Unlocked)
        /// </summary>
        public static event Action<string, int> OnWordStateChanged;

        /// <summary>
        /// Gets the current points for a word (before Mastered state).
        /// </summary>
        public static int GetWordPoints(string word)
        {
            if (string.IsNullOrEmpty(word))
                return 0;

            string key = POINTS_PREFIX + word;
            return PlayerPrefs.GetInt(key, 0);
        }

        /// <summary>
        /// Gets the current mastered points for a word (after Mastered state).
        /// </summary>
        public static int GetMasteredPoints(string word)
        {
            if (string.IsNullOrEmpty(word))
                return 0;

            string key = MASTERED_POINTS_PREFIX + word;
            return PlayerPrefs.GetInt(key, 0);
        }

        /// <summary>
        /// Checks if a word is in Mastered state.
        /// </summary>
        public static bool IsWordMastered(string word)
        {
            if (string.IsNullOrEmpty(word))
                return false;

            string stateKey = "WordState_" + word;
            int state = PlayerPrefs.GetInt(stateKey, 0);
            return state == 3; // WordState.Mastered = 3
        }

        /// <summary>
        /// Adds a point to a word (when answered correctly in gameplay/WordLab quiz).
        /// If word is already Mastered, adds to mastered points instead.
        /// Returns true if word reached Mastered state (4 points).
        /// </summary>
        public static bool AddPointToWord(string word)
        {
            if (string.IsNullOrEmpty(word))
                return false;

            // Check if word is already Mastered
            if (IsWordMastered(word))
            {
                // Add to mastered points (secret score)
                AddMasteredPoint(word);
                return false; // Already mastered, so don't return true for "just reached mastered"
            }

            string key = POINTS_PREFIX + word;
            int currentPoints = PlayerPrefs.GetInt(key, 0);
            currentPoints++;
            
            PlayerPrefs.SetInt(key, currentPoints);
            PlayerPrefs.Save();

            Debug.Log($"WordPointsManager: Added point to '{word}'. Points: {currentPoints}/{POINTS_FOR_MASTERED}");

            // Check if word reached Mastered state
            if (currentPoints >= POINTS_FOR_MASTERED)
            {
                // Update word state to Mastered (WordState.Mastered = 3)
                string stateKey = "WordState_" + word;
                PlayerPrefs.SetInt(stateKey, 3); // Mastered state value
                
                // Initialize mastered points to 1
                string masteredKey = MASTERED_POINTS_PREFIX + word;
                PlayerPrefs.SetInt(masteredKey, INITIAL_MASTERED_POINTS);
                
                PlayerPrefs.Save();
                
                Debug.Log($"WordPointsManager: Word '{word}' reached Mastered state! Mastered points set to {INITIAL_MASTERED_POINTS}");
                
                // Fire event to update UI
                OnWordStateChanged?.Invoke(word, 3); // 3 = Mastered
                AchievementManager.RefreshMilestoneAchievementsFromWordStates();
                ChallengeManager.RefreshWordStateChallenges();
                
                return true;
            }

            return false;
        }

        /// <summary>
        /// Adds a mastered point to a word that is already in Mastered state.
        /// </summary>
        public static void AddMasteredPoint(string word)
        {
            if (string.IsNullOrEmpty(word))
                return;

            string key = MASTERED_POINTS_PREFIX + word;
            int currentPoints = PlayerPrefs.GetInt(key, INITIAL_MASTERED_POINTS);
            currentPoints++;
            
            PlayerPrefs.SetInt(key, currentPoints);
            PlayerPrefs.Save();

            Debug.Log($"WordPointsManager: Added mastered point to '{word}'. Mastered Points: {currentPoints}");
        }

        /// <summary>
        /// Deducts a mastered point from a word (when answered incorrectly).
        /// If mastered points reach 0, reverts word to Unlocked state.
        /// Returns true if word was reverted to Unlocked.
        /// </summary>
        public static bool DeductMasteredPoint(string word)
        {
            if (string.IsNullOrEmpty(word))
                return false;

            // Only deduct if word is Mastered
            if (!IsWordMastered(word))
                return false;

            string key = MASTERED_POINTS_PREFIX + word;
            int currentPoints = PlayerPrefs.GetInt(key, INITIAL_MASTERED_POINTS);
            currentPoints--;
            
            PlayerPrefs.SetInt(key, currentPoints);
            PlayerPrefs.Save();

            Debug.Log($"WordPointsManager: Deducted mastered point from '{word}'. Mastered Points: {currentPoints}");

            // Check if mastered points reached 0 - revert to Unlocked
            if (currentPoints <= 0)
            {
                // Revert word state to Unlocked (WordState.Unlocked = 2)
                string stateKey = "WordState_" + word;
                PlayerPrefs.SetInt(stateKey, 2); // Unlocked state value
                
                // Reset mastered points
                PlayerPrefs.SetInt(key, 0);
                
                // Reset regular points to allow re-mastering (set to 3 so one more correct = mastered again)
                string pointsKey = POINTS_PREFIX + word;
                PlayerPrefs.SetInt(pointsKey, POINTS_FOR_MASTERED - 3);
                
                PlayerPrefs.Save();
                
                Debug.Log($"WordPointsManager: Word '{word}' lost Mastered state! Reverted to Unlocked.");
                
                // Fire event to update UI
                OnWordStateChanged?.Invoke(word, 2); // 2 = Unlocked
                AchievementManager.RefreshMilestoneAchievementsFromWordStates();
                ChallengeManager.RefreshWordStateChallenges();
                
                return true;
            }

            return false;
        }

        /// <summary>
        /// Resets points for a word (for testing/debugging).
        /// </summary>
        public static void ResetWordPoints(string word)
        {
            if (string.IsNullOrEmpty(word))
                return;

            string key = POINTS_PREFIX + word;
            PlayerPrefs.DeleteKey(key);
            
            string masteredKey = MASTERED_POINTS_PREFIX + word;
            PlayerPrefs.DeleteKey(masteredKey);
            
            PlayerPrefs.Save();
        }
    }
}
