using System;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Tracks vocabulary-related scoring (XP from correct quiz answers).
    /// 
    /// HOW IT WORKS:
    /// 1. Created in VocabularyGameController.Awake() - loads saved score from PlayerPrefs
    /// 2. AddXP(int amount): Adds XP points and automatically saves to PlayerPrefs
    /// 3. RecordAnswer(bool isCorrect): Tracks correct/incorrect answers for accuracy calculation (not saved)
    /// 4. Accuracy: Calculated property = (CorrectAnswers / TotalQuestions) * 100
    /// 5. Reset(): Clears all scores and saves to PlayerPrefs
    /// 
    /// PERSISTENCE:
    /// - Only TotalXP (score) is saved to PlayerPrefs when AddXP() is called
    /// - Score is loaded from PlayerPrefs when VocabularyScore is created
    /// - CorrectAnswers and TotalQuestions are NOT saved (reset each session)
    /// - PlayerPrefs key: "Vocabulary_TotalXP"
    /// </summary>
    public class VocabularyScore
    {
        private const string PREFS_KEY_TOTAL_XP = "Vocabulary_TotalXP";
        private const string PREFS_KEY_FIRST_REWARD = "Vocabulary_FirstRewardGiven";
        public int TotalXP { get; private set; }
        public int CorrectAnswers { get; private set; }
        public int TotalQuestions { get; private set; }
        
        public float Accuracy => TotalQuestions > 0 ? (float)CorrectAnswers / TotalQuestions * 100f : 0f;

        public event Action<int> XPAddedEvent; // int: amount of XP added

        /// <summary>
        /// Creates a new VocabularyScore instance and loads saved data from PlayerPrefs.
        /// </summary>
        public VocabularyScore()
        {
            LoadFromPlayerPrefs();
            GiveFirstTimeBonus();
        }

        /// <summary>
        /// Adds XP points to the total score and saves to PlayerPrefs.
        /// </summary>
        /// <param name="amount">Amount of XP to add</param>
        public void AddXP(int amount)
        {
            
            TotalXP += amount;
            SaveToPlayerPrefs();
            XPAddedEvent?.Invoke(amount);
            Debug.Log($"VocabularyScore: Added {amount} XP. Total: {TotalXP}");
        }
        public void DeductXP(int amount)
        {
            if(TotalXP >=25){
            TotalXP -= amount;
            SaveToPlayerPrefs();
            XPAddedEvent?.Invoke(-amount);
            Debug.Log($"VocabularyScore: Deducted {amount} XP. Total: {TotalXP}");
            }
            else
            {
                Debug.Log($"VocabularyScore: Not enough XP to deduct {amount} XP. Total: {TotalXP}");
            }
        }
        private void GiveFirstTimeBonus()
        {
            if (PlayerPrefs.GetInt(PREFS_KEY_FIRST_REWARD, 0) == 0)
            {
                TotalXP += 1000;

                PlayerPrefs.SetInt(PREFS_KEY_FIRST_REWARD, 1);
                SaveToPlayerPrefs();

                XPAddedEvent?.Invoke(1000);

                Debug.Log("VocabularyScore: First time bonus granted (+500 XP)");
            }
        }
        /// <summary>
        /// Records an answer (correct or incorrect) and updates statistics.
        /// Note: This does NOT save to PlayerPrefs - only score (TotalXP) is persisted.
        /// </summary>
        /// <param name="isCorrect">True if the answer was correct</param>
        public void RecordAnswer(bool isCorrect)
        {
            TotalQuestions++;
            if (isCorrect)
            {
                CorrectAnswers++;
            }
            // Note: Not saving to PlayerPrefs - only score is persisted
        }

        /// <summary>
        /// Resets all scores to zero and saves to PlayerPrefs.
        /// </summary>
        public void Reset()
        {
            TotalXP = 0;
            CorrectAnswers = 0;
            TotalQuestions = 0;
            SaveToPlayerPrefs(); // Only saves TotalXP (score)
            Debug.Log("VocabularyScore: Reset all scores to 0");
        }

        /// <summary>
        /// Loads score (TotalXP) from PlayerPrefs.
        /// Called automatically in constructor.
        /// CorrectAnswers and TotalQuestions are reset to 0 each session.
        /// </summary>
        private void LoadFromPlayerPrefs()
        {
            TotalXP = PlayerPrefs.GetInt(PREFS_KEY_TOTAL_XP, 0);
            // Reset session-only stats (not saved)
            CorrectAnswers = 0;
            TotalQuestions = 0;
            
            Debug.Log($"VocabularyScore: Loaded score from PlayerPrefs - Total XP: {TotalXP}");
        }

        /// <summary>
        /// Saves only TotalXP (score) to PlayerPrefs.
        /// Called automatically when AddXP() is called or Reset() is called.
        /// </summary>
        private void SaveToPlayerPrefs()
        {
            PlayerPrefs.SetInt(PREFS_KEY_TOTAL_XP, TotalXP);
            PlayerPrefs.Save(); // Force save to disk
        }

        /// <summary>
        /// Gets the saved score directly from PlayerPrefs.
        /// Can be called without creating a VocabularyScore instance.
        /// </summary>
        /// <returns>The saved TotalXP score from PlayerPrefs, or 0 if not found</returns>
        public static int GetScore()
        {
            return PlayerPrefs.GetInt(PREFS_KEY_TOTAL_XP, 0);
        }

        /// <summary>
        /// Gets the current VocabularyScore instance from VocabularyGameController.
        /// Returns null if VocabularyGameController is not found.
        /// </summary>
        public static VocabularyScore GetInstance()
        {
            var controller = UnityEngine.Object.FindObjectOfType<VocabularyGameController>();
            return controller?.GetVocabularyScore();
        }
    }
}

