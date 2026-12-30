using TMPro;
using Tomino;
using UnityEngine;
using UnityEngine.SocialPlatforms;

namespace Vocabulary
{
    /// <summary>
    /// Connects the vocabulary quiz system with the Tetris game.
    /// Handles quiz triggering when lines are cleared.
    /// </summary>
    public class VocabularyGameController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Game tetrisGame; // Can be left null - will auto-find
        [SerializeField] private QuizView quizView;
        [SerializeField] private bool enableQuizzes = true;

        private VocabularyScore _vocabularyScore;
        private bool _quizActive = false;
        private Tomino.GameController _gameController;
        private QuizQuestion _currentQuestion;

        public TextMeshProUGUI QuizPanelScore;
        public TextMeshProUGUI GamePanelScore;
        public TextMeshProUGUI AccuracyText;
        private void Awake()
        {
            _vocabularyScore = new VocabularyScore();

            //// Ensure DictionaryManager and QuizManager exist
            //if (DictionaryManager.Instance == null)
            //{
            //    var dictManagerObj = new GameObject("DictionaryManager");
            //    dictManagerObj.AddComponent<DictionaryManager>();
            //}

            if (QuizManager.Instance == null)
            {
                var quizManagerObj = new GameObject("QuizManager");
                quizManagerObj.AddComponent<QuizManager>();
            }
        }

        //[System.Obsolete]
        private void Start()
        {
            UpdatePlayerScore();
            UpdateAccuracy();
            // Find GameController to subscribe to line clear events (after particles)
            _gameController = FindObjectOfType<Tomino.GameController>();
            
            if (_gameController != null)
            {
                // Wait a frame for GameController to initialize
                StartCoroutine(WaitForGameControllerInitialization());
            }
            else
            {
                Debug.LogWarning("VocabularyGameController: Could not find GameController. Quizzes will not work.");
            }
        }

        private void OnEnable()
        {
            AccuracyTracker.AccuracyChanged -= OnAccuracyChanged;
            AccuracyTracker.AccuracyChanged += OnAccuracyChanged;
            AccuracyTracker.RefreshAndNotify();
        }

        private void OnDisable()
        {
            AccuracyTracker.AccuracyChanged -= OnAccuracyChanged;
        }

        private void OnAccuracyChanged(float accuracyPercent, float correctAnswers, float totalQuestions)
        {
            if (AccuracyText != null)
                AccuracyText.text = accuracyPercent.ToString() + "%";
        }

        private System.Collections.IEnumerator WaitForGameControllerInitialization()
        {
            // Wait until GameController is initialized
            yield return null; // Wait one frame

            if (_gameController != null && _gameController.Game != null)
            {
                tetrisGame = _gameController.Game;
                
                // Subscribe to event that fires AFTER particle effects finish
                // Quiz will NOT show immediately on line clear - only after particles
                _gameController.OnLinesClearedAfterParticles += OnLinesClearedAfterParticles;
                Debug.Log("VocabularyGameController: Subscribed to OnLinesClearedAfterParticles (quiz shows after particles).");
            }
            else
            {
                Debug.LogError("VocabularyGameController: GameController or Game is null after waiting.");
            }
        }

        private void OnDestroy()
        {
            if (_gameController != null)
            {
                _gameController.OnLinesClearedAfterParticles -= OnLinesClearedAfterParticles;
            }
        }

        /// <summary>
        /// Called AFTER particle effects finish. Shows quiz panel.
        /// Game is already paused at this point.
        /// </summary>
        private void OnLinesClearedAfterParticles(int linesCount)
        {
            if (!enableQuizzes || _quizActive)
                return;

            if (linesCount > 0)
            {
                Debug.Log($"Particles finished for {linesCount} lines. Now showing quiz...");
                ShowQuiz();
            }
        }

        /// <summary>
        /// Shows a quiz question to the player.
        /// </summary>
        private void ShowQuiz()
        {
            if (quizView == null || QuizManager.Instance == null)
            {
                Debug.LogWarning("QuizView or QuizManager not assigned!");
                return;
            }

            var question = QuizManager.Instance.GenerateQuestion();
            if (question == null)
            {
                Debug.LogWarning("Failed to generate quiz question!");
                return;
            }
            _quizActive = true;
            _currentQuestion = question; // Store current question to track word points
            
            // Panel open sound will be played in QuizView.ShowQuestion
            // Pass both answer callback and continue callback
            quizView.ShowQuestion(question, OnQuizAnswered, OnContinueCallback);
            
        }

        /// <summary>
        /// Handles the player's answer to the quiz.
        /// Just records score - does NOT auto-hide quiz panel.
        /// Quiz stays visible until player clicks Continue button.
        /// </summary>
        private void OnQuizAnswered(bool isCorrect, int xpReward)
        {
            //AchievementManager.RecordQuizAnswer(isCorrect);
            _vocabularyScore.RecordAnswer(isCorrect);
            
            if (isCorrect && xpReward > 0)
            {
                _vocabularyScore.AddXP(xpReward);
                ProgressionRewardManager.AddProgressXp(xpReward);
                Debug.Log($"Correct! +{xpReward} XP (Total: {_vocabularyScore.TotalXP})");

                UpdatePlayerScore();
                
                // Add point to word (handles both Unlocked and Mastered states)
                if (_currentQuestion != null && _currentQuestion.wordData != null)
                {
                    string word = _currentQuestion.wordData.word;
                    bool reachedMastered = WordPointsManager.AddPointToWord(word);
                    
                    if (reachedMastered)
                    {
                        Debug.Log($"Word '{word}' has been mastered! (4 correct answers)");
                    }
                }
            }
            else
            {
                int penalty = 25; // XP to deduct for wrong answer
                _vocabularyScore.DeductXP(penalty);
                Debug.Log($"Incorrect! -{penalty} XP (Total: {_vocabularyScore.TotalXP})");
                
                UpdatePlayerScore();
                
                // Deduct mastered point if word is Mastered
                if (_currentQuestion != null && _currentQuestion.wordData != null)
                {
                    string word = _currentQuestion.wordData.word;
                    bool lostMastered = WordPointsManager.DeductMasteredPoint(word);
                    
                    if (lostMastered)
                    {
                        Debug.Log($"Word '{word}' lost Mastered state due to wrong answer!");
                    }
                }
            }
            
            // Update accuracy after each quiz answer
            UpdateAccuracy();
            
            // Quiz panel stays visible - waiting for player to click Continue
        }
        

        void UpdatePlayerScore()
        {
            QuizPanelScore.text = VocabularyScore.GetScore().ToString();
            GamePanelScore.text = VocabularyScore.GetScore().ToString();
        }
        
        void UpdateAccuracy()
        {
            float totalQuestions = PlayerPrefs.GetFloat("totalQuestions", 0);
            float correctAnswers = PlayerPrefs.GetFloat("correctAnswers", 0);
            
            float accuracyValue = 0f;
            if (totalQuestions > 0)
            {
                accuracyValue = (correctAnswers / totalQuestions) * 100f;
                accuracyValue = Mathf.Round(accuracyValue * 10f) / 10f; // Round to 1 decimal place
            }
            
            if (AccuracyText != null)
            {
                AccuracyText.text = accuracyValue.ToString() + "%";
            }
            
            Debug.Log($"[VocabularyGameController] Accuracy updated: {correctAnswers}/{totalQuestions} = {accuracyValue}%");
        }
        /// <summary>
        /// Called automatically when player clicks Continue button on quiz panel.
        /// This is passed as a callback to QuizView.ShowQuestion().
        /// </summary>
        private void OnContinueCallback()
        {
            Debug.Log("Continue callback triggered - resuming game");
            
            _quizActive = false;
            
            // Resume game (use ResumeGame to also unpause timer)
            if (_gameController != null)
            {
                _gameController.ResumeGame();
                Debug.Log("Game resumed via GameController.ResumeGame()");
            }
            else if (tetrisGame != null)
            {
                tetrisGame.Resume();
                Debug.Log("Game resumed via tetrisGame (fallback)");
            }
            else
            {
                // Last resort - find GameController
                var gc = FindObjectOfType<Tomino.GameController>();
                if (gc != null)
                {
                    gc.ResumeGame();
                    Debug.Log("Game resumed via FindObjectOfType");
                }
                else
                {
                    Debug.LogError("Cannot resume game - no game reference found!");
                }
            }
        }

        /// <summary>
        /// Gets the current vocabulary score.
        /// </summary>
        public VocabularyScore GetVocabularyScore()
        {
            return _vocabularyScore;
        }

        /// <summary>
        /// Resets the vocabulary score (called when starting a new game).
        /// </summary>
        public void ResetVocabularyScore()
        {
            _vocabularyScore?.Reset();
        }
    }
}

