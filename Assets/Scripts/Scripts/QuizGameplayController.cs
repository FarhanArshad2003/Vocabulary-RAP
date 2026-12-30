using TMPro;
using Tomino;
using Tomino.Model;
using UnityEngine;
using UnityEngine.UI;

namespace Vocabulary
{
    /// <summary>
    /// Handles gameplay quizzes that only use Unlocked/Mastered words.
    /// Shows quiz when lines are destroyed, tracks word points, and updates to Mastered state.
    /// </summary>
    public class QuizGameplayController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Game tetrisGame;
        [SerializeField] private QuizView quizView;
        [SerializeField] private bool enableQuizzes = true;

        [Header("Quiz Panel")]
        [Tooltip("The quiz panel GameObject (parent of Not Enough Words panel)")]
        [SerializeField] private GameObject quizPanel;

        [Header("Not Enough Words Panel")]
        [Tooltip("Panel shown when no unlocked words are available (child of quiz panel)")]
        [SerializeField] private GameObject notEnoughWordsPanel;
        [Tooltip("OK button in not enough words panel")]
        [SerializeField] private Button notEnoughWordsOkButton;
        [Tooltip("Text in not enough words panel")]
        [SerializeField] private TextMeshProUGUI notEnoughWordsText;

        [Header("Score Display")]
        public TextMeshProUGUI QuizPanelScore;
        public TextMeshProUGUI GamePanelScore;
        
        [Header("Accuracy Display")]
        public TextMeshProUGUI AccuracyText;
        public TextMeshProUGUI AccuracyTextForQuiz;

        private VocabularyScore _vocabularyScore;
        private bool _quizActive = false;
        private Tomino.GameController _gameController;
        private QuizQuestion _currentQuestion;
        private bool _currentQuestionIsFromDiscovered = false; // Track if current question uses Discovered words
        
        // Track recently asked questions to prevent repetition
        private System.Collections.Generic.List<string> _recentQuestions = new System.Collections.Generic.List<string>();
        private const int MAX_RECENT_QUESTIONS = 10; // Keep track of last 10 questions

        private void Awake()
        {
            _vocabularyScore = new VocabularyScore();

            if (QuizManager.Instance == null)
            {
                var quizManagerObj = new GameObject("QuizManager");
                quizManagerObj.AddComponent<QuizManager>();
            }
        }

        private void Start()
        {
            UpdatePlayerScore();
            UpdateAccuracy(); // Update accuracy at start of gameplay
            
            // Find GameController to subscribe to line clear events
            _gameController = FindObjectOfType<Tomino.GameController>();
            
            if (_gameController != null)
            {
                StartCoroutine(WaitForGameControllerInitialization());
            }
            else
            {
                Debug.LogWarning("QuizGameplayController: Could not find GameController. Quizzes will not work.");
            }

            // Setup not enough words panel
            SetupNotEnoughWordsPanel();
        }
        private void LateUpdate(){
            UpdateAccuracy();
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
            if (AccuracyTextForQuiz != null)
                AccuracyTextForQuiz.text = accuracyPercent.ToString() + "%";
        }
        private void SetupNotEnoughWordsPanel()
        {
            // Auto-find quiz panel if not assigned
            if (quizPanel == null)
            {
                // First try: parent of not enough words panel
                if (notEnoughWordsPanel != null)
                {
                    quizPanel = notEnoughWordsPanel.transform.parent?.gameObject;
                }
                
                // Second try: get from QuizView using reflection
                if (quizPanel == null && quizView != null)
                {
                    var panelField = quizView.GetType().GetField("quizPanel", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (panelField != null)
                    {
                        quizPanel = panelField.GetValue(quizView) as GameObject;
                    }
                }
            }

            // Ensure quiz panel is initially inactive
            if (quizPanel != null)
            {
                quizPanel.SetActive(false);
            }

            // Ensure not enough words panel is initially inactive
            if (notEnoughWordsPanel != null)
            {
                notEnoughWordsPanel.SetActive(false);
            }

            if (notEnoughWordsOkButton != null)
            {
                notEnoughWordsOkButton.onClick.RemoveAllListeners();
                notEnoughWordsOkButton.onClick.AddListener(OnNotEnoughWordsOkClicked);
            }

            if (notEnoughWordsText != null)
            {
                notEnoughWordsText.text = "Not Enough Words Unlocked!\n\nPlease unlock more words in Word Lab to play quizzes.";
            }
        }

        private System.Collections.IEnumerator WaitForGameControllerInitialization()
        {
            yield return null; // Wait one frame

            if (_gameController != null && _gameController.Game != null)
            {
                tetrisGame = _gameController.Game;
                
                // Subscribe to event that fires AFTER particle effects finish
                _gameController.OnLinesClearedAfterParticles += OnLinesClearedAfterParticles;
                Debug.Log("QuizGameplayController: Subscribed to OnLinesClearedAfterParticles");
            }
            else
            {
                Debug.LogError("QuizGameplayController: GameController or Game is null after waiting.");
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
        /// Shows a quiz question based on toggle setting:
        /// - Toggle ON: Random quizzes from BOTH Discovered AND Unlocked/Mastered words combined
        /// - Toggle OFF: Only Unlocked/Mastered words
        /// </summary>
        private void ShowQuiz()
        {
            if (quizView == null || QuizManager.Instance == null)
            {
                Debug.LogWarning("QuizView or QuizManager not assigned!");
                ResumeGame();
                return;
            }

            // Check if "Use Discover words" setting is enabled
            bool canUseDiscovered = Settings.UseDiscoveredWords;
            
            // Get word counts
            var unlockedWords = DictionaryManager.Instance.GetUnlockedAndMasteredWords();
            int unlockedCount = unlockedWords != null ? unlockedWords.Count : 0;
            
            var discoveredWords = DictionaryManager.Instance.GetDiscoveredWords();
            int discoveredCount = discoveredWords != null ? discoveredWords.Count : 0;
            
            bool hasUnlockedWords = unlockedCount >= 1;
            bool hasDiscoveredWords = discoveredCount >= 1;
            
            if (canUseDiscovered)
            {
                // Toggle is ON: Use BOTH Discovered AND Unlocked words (combined pool)
                int totalAvailable = unlockedCount + discoveredCount;
                
                if (totalAvailable < 1)
                {
                    Debug.Log($"QuizGameplayController: No words available (Unlocked: {unlockedCount}, Discovered: {discoveredCount}). Continuing game without quiz.");
                    ResumeGame();
                    return;
                }
                
                Debug.Log($"QuizGameplayController: 'Use Discover words' is ON. Combined pool: {unlockedCount} Unlocked + {discoveredCount} Discovered = {totalAvailable} total words");
            }
            else
            {
                // Toggle is OFF: Only use Unlocked/Mastered words
                if (!hasUnlockedWords)
                {
                    Debug.Log($"QuizGameplayController: Not enough Unlocked/Mastered words ({unlockedCount} < 1) and 'Use Discover words' is disabled. Continuing game without quiz.");
                    ResumeGame();
                    return;
                }
                
                Debug.Log($"QuizGameplayController: Using Unlocked/Mastered words only ({unlockedCount} available)");
            }

            // Generate question
            QuizQuestion question = null;
            int attempts = 0;
            const int maxAttempts = 20; // Prevent infinite loop
            
            while (question == null && attempts < maxAttempts)
            {
                QuizQuestion candidate = null;
                
                if (canUseDiscovered && hasDiscoveredWords && hasUnlockedWords)
                {
                    // Both pools available - randomly pick which pool to use
                    // Weight the random selection based on pool sizes for fair distribution
                    int totalWords = unlockedCount + discoveredCount;
                    bool useDiscoveredThisTime = UnityEngine.Random.Range(0, totalWords) < discoveredCount;
                    
                    if (useDiscoveredThisTime)
                    {
                        candidate = QuizManager.Instance.GenerateQuestionFromDiscoveredWords();
                        _currentQuestionIsFromDiscovered = true;
                    }
                    else
                    {
                        candidate = QuizManager.Instance.GenerateQuestionFromUnlockedWords();
                        _currentQuestionIsFromDiscovered = false;
                    }
                }
                else if (canUseDiscovered && hasDiscoveredWords)
                {
                    // Only Discovered words available
                    candidate = QuizManager.Instance.GenerateQuestionFromDiscoveredWords();
                    _currentQuestionIsFromDiscovered = true;
                }
                else if (hasUnlockedWords)
                {
                    // Only Unlocked words available (or toggle is OFF)
                    candidate = QuizManager.Instance.GenerateQuestionFromUnlockedWords();
                    _currentQuestionIsFromDiscovered = false;
                }
                
                if (candidate != null)
                {
                    // Create a unique identifier for this question (word + question type)
                    string questionId = $"{candidate.wordData?.word}_{candidate.questionText}";
                    
                    // Check if we've asked this question recently
                    if (!_recentQuestions.Contains(questionId))
                    {
                        question = candidate;
                        // Add to recent questions list
                        _recentQuestions.Add(questionId);
                        // Keep list size manageable
                        if (_recentQuestions.Count > MAX_RECENT_QUESTIONS)
                        {
                            _recentQuestions.RemoveAt(0);
                        }
                        break;
                    }
                }
                attempts++;
            }
            
            if (question == null)
            {
                Debug.LogWarning("Failed to generate unique quiz question!");
                // Clear recent questions if we can't find a unique one (all questions exhausted)
                _recentQuestions.Clear();
                ResumeGame();
                return;
            }

            _quizActive = true;
            _currentQuestion = question; // Store current question to track word points
            
            // Show quiz with gameplay mode enabled (auto-close after answer)
            // Note: totalQuestions is incremented in QuizView.ShowQuestion()
            quizView.ShowQuestion(question, OnQuizAnswered, OnContinueCallback, isGameplayMode: true);
        }

        /// <summary>
        /// Shows the "Not Enough Words" panel.
        /// First activates the quiz panel (parent), then shows the not enough words panel (child).
        /// </summary>
        private void ShowNotEnoughWordsPanel()
        {
            // First activate the quiz panel (parent)
            if (quizPanel != null)
            {
                quizPanel.SetActive(true);
            }

            // Then show the not enough words panel (child)
            if (notEnoughWordsPanel != null)
            {
                notEnoughWordsPanel.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen();
            }
        }

        /// <summary>
        /// Called when OK button is clicked in "Not Enough Words" panel.
        /// Hides both the not enough words panel and the quiz panel (parent).
        /// </summary>
        private void OnNotEnoughWordsOkClicked()
        {
            // Hide the not enough words panel first (child)
            if (notEnoughWordsPanel != null)
            {
                notEnoughWordsPanel.SetActive(false);
                AudioManager.Instance?.PlayPanelClose();
            }

            // Then hide the quiz panel (parent)
            if (quizPanel != null)
            {
                quizPanel.SetActive(false);
            }

            ResumeGame();
        }

        /// <summary>
        /// Handles the player's answer to the quiz.
        /// Adds points to word and updates state to Mastered if needed.
        /// Note: Points are only added to Unlocked/Mastered words, not Discovered words.
        /// </summary>
        private void OnQuizAnswered(bool isCorrect, int xpReward)
        {
            //AchievementManager.RecordQuizAnswer(isCorrect);
            ChallengeManager.RecordQuestionResult(isCorrect, false);
            _vocabularyScore.RecordAnswer(isCorrect);

            if (isCorrect && xpReward > 0)
            {
                _vocabularyScore.AddXP(xpReward);
                ProgressionRewardManager.AddProgressXp(xpReward);
                Debug.Log($"Correct! +{xpReward} XP (Total: {_vocabularyScore.TotalXP})");

                UpdatePlayerScore();

                // Add point to the word ONLY if it's from Unlocked/Mastered words (not Discovered)
                if (!_currentQuestionIsFromDiscovered && _currentQuestion != null && _currentQuestion.wordData != null)
                {
                    string word = _currentQuestion.wordData.word;
                    bool reachedMastered = WordPointsManager.AddPointToWord(word);
                    
                    if (reachedMastered)
                    {
                        Debug.Log($"Word '{word}' has been mastered! (4 correct answers in gameplay)");
                    }
                }
                else if (_currentQuestionIsFromDiscovered)
                {
                    Debug.Log("Correct answer, but word is Discovered (not Unlocked), so no points added to word. Only XP added.");
                }
            }
            else
            {
                int penalty = 25; // XP to deduct for wrong answer
                _vocabularyScore.DeductXP(penalty);
                Debug.Log($"Incorrect! -{penalty} XP (Total: {_vocabularyScore.TotalXP})");
                
                UpdatePlayerScore();
                
                // Deduct mastered point if word is Mastered (not from Discovered words)
                if (!_currentQuestionIsFromDiscovered && _currentQuestion != null && _currentQuestion.wordData != null)
                {
                    string word = _currentQuestion.wordData.word;
                    bool lostMastered = WordPointsManager.DeductMasteredPoint(word);
                    
                    if (lostMastered)
                    {
                        Debug.Log($"Word '{word}' lost Mastered state due to wrong answer!");
                    }
                }
            }
            
            // Update accuracy after each quiz
            UpdateAccuracy();
        }

        /// <summary>
        /// Called when Continue button is clicked.
        /// </summary>
        private void OnContinueCallback()
        {
            Debug.Log("Continue callback triggered - resuming game");
            
            _quizActive = false;
            _currentQuestion = null; // Clear current question
            _currentQuestionIsFromDiscovered = false; // Reset flag
            ResumeGame();
        }

        /// <summary>
        /// Resumes the game.
        /// </summary>
        private void ResumeGame()
        {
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

        void UpdatePlayerScore()
        {
            if (QuizPanelScore != null)
                QuizPanelScore.text = VocabularyScore.GetScore().ToString();
            if (GamePanelScore != null)
                GamePanelScore.text = VocabularyScore.GetScore().ToString();
        }

        void UpdateAccuracy()
        {
            float correctAnswers = PlayerPrefs.GetFloat("correctAnswers", 0);
            float totalQuestions = PlayerPrefs.GetFloat("totalQuestions", 0);
            
            float accuracy = 0f;
            if (totalQuestions > 0)
            {
                accuracy = (correctAnswers / totalQuestions) * 100f;
                accuracy = Mathf.Round(accuracy * 10f) / 10f; // Round to 1 decimal place
            }
            
            if (AccuracyText != null)
            {
                AccuracyText.text = accuracy.ToString() + "%";
                AccuracyTextForQuiz.text = accuracy.ToString() + "%";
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

