using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Text = UnityEngine.UI.Text;

namespace Vocabulary
{
    /// <summary>
    /// UI overlay for displaying vocabulary quizzes.
    /// The quiz appears as a non-blocking overlay while gameplay continues.
    /// Includes paper fold/unfold animation transitions.
    /// </summary>
    public class QuizView : MonoBehaviour
    {
        private const string BestCorrectStreakPrefsKey = "BestCorrectStreak";
        private const string CurrentCorrectStreakPrefsKey = "Achievement_CorrectStreak";

        [Header("UI References")]
        [SerializeField] private GameObject quizPanel;
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private Button[] answerButtons;
        [SerializeField] private TextMeshProUGUI[] answerButtonTexts;
        [SerializeField] private TextMeshProUGUI xpRewardText;
        [SerializeField] private TextMeshProUGUI progressText; // Shows "0/2" progress
        [SerializeField] private float autoCloseDelay = 50f; // Auto-close after 10 seconds if no answer
        [Tooltip("Back button for WordLab quiz (optional - only shown in WordLab mode)")]
        [SerializeField] private Button backButton;
        
        [Header("Gameplay Mode")]
        [Tooltip("If true, auto-closes panel after answer (for gameplay). If false, waits for Continue button (for WordLab)")]
        [SerializeField] private bool autoCloseAfterAnswer = false;
        [Tooltip("Delay before auto-closing in gameplay mode (seconds)")]
        [SerializeField] private float gameplayAutoCloseDelay = 1.5f;
        [Tooltip("Delay before auto-closing in practice mode (seconds) - faster than gameplay")]
        [SerializeField] private float practiceAutoCloseDelay = 1.0f;
        
        // If true, skip fold/unfold animations (for practice mode quick transitions)
        private bool _skipAnimations = false;
        
        [Header("Paper Fold Animation")]
        [Tooltip("Duration of the fold/unfold animation in seconds")]
        [SerializeField] private float animationDuration = 0.3f;  // Faster animation
        [Tooltip("Use easing for smoother animation")]
        [SerializeField] private bool useEasing = true;

        private QuizQuestion _currentQuestion;
        private Action<bool, int> _onAnswerSelected; // bool: isCorrect, int: xpReward
        private Action _onContinuePressed; // Called when Continue button is pressed
        private Action _onQuizCompleted; // Called when quiz is completed (required correct answers reached)
        private Action _onBackPressed; // Called when Back button is pressed (for WordLab)
        private float _timeSinceShow;
        private bool _isShowing;
        private bool _isAnimating;
        private RectTransform _panelRectTransform;
        private CanvasGroup _panelCanvasGroup;
        public GameObject WrongAns, RightAns;

        // Progress tracking for unlock challenges
        private int _correctAnswersCount = 0;
        private int _requiredCorrectAnswers = 0;
        private bool _isProgressMode = false;

        private void Awake()
        {
            // Get panel components for animation
            if (quizPanel != null)
            {
                _panelRectTransform = quizPanel.GetComponent<RectTransform>();
                _panelCanvasGroup = quizPanel.GetComponent<CanvasGroup>();
                
                // Add CanvasGroup if not present (needed for fade)
                if (_panelCanvasGroup == null)
                {
                    _panelCanvasGroup = quizPanel.AddComponent<CanvasGroup>();
                }
            }
            
            // Ensure answer buttons and texts are set up
            if (answerButtons != null && answerButtons.Length > 0)
            {
                if (answerButtonTexts == null || answerButtonTexts.Length != answerButtons.Length)
                {
                    answerButtonTexts = new TextMeshProUGUI[answerButtons.Length];
                    for (int i = 0; i < answerButtons.Length; i++)
                    {
                        answerButtonTexts[i] = answerButtons[i].GetComponentInChildren<TextMeshProUGUI>();
                    }
                }

                // Set up button listeners
                for (int i = 0; i < answerButtons.Length; i++)
                {
                    int index = i; // Capture for closure
                    answerButtons[i].onClick.AddListener(() => OnAnswerSelected(index));
                }
            }
            
            // Setup back button if assigned
            if (backButton != null)
            {
                backButton.onClick.RemoveAllListeners();
                backButton.onClick.AddListener(OnBackButtonClicked);
            }
            
            HideImmediate();
        }

        private void Update()
        {
            if (_isShowing)
            {
                //_timeSinceShow += Time.deltaTime;
                //if (_timeSinceShow >= autoCloseDelay)
                //{
                //    // Auto-close if no answer given
                //    OnAnswerSelected(-1); // -1 means no answer
                //}
            }
        }

        /// <summary>
        /// Shows a quiz question to the player.
        /// </summary>
        /// <param name="question">The quiz question to display</param>
        /// <param name="onAnswerCallback">Called when player selects an answer</param>
        /// <param name="onContinueCallback">Called when player clicks Continue button (optional)</param>
        /// <param name="isGameplayMode">If true, uses gameplay behavior (auto-close, RightAns/WrongAns). If false, uses WordLab behavior (text, wait for Continue)</param>
        public void ShowQuestion(QuizQuestion question, Action<bool, int> onAnswerCallback, Action onContinueCallback = null, bool isGameplayMode = false)
        {
            if (question == null || question.options == null || question.options.Count == 0)
            {
                Debug.LogWarning("Invalid question provided to QuizView");
                return;
            }

            _currentQuestion = question;
            _onAnswerSelected = onAnswerCallback;
            _onContinuePressed = onContinueCallback;
            _timeSinceShow = 0f;
            _isShowing = true;
            
            // Set gameplay mode
            autoCloseAfterAnswer = isGameplayMode;
            
            // Show back button if callback is set (regardless of gameplay mode)
            if (backButton != null)
            {
                backButton.gameObject.SetActive(_onBackPressed != null);
            }
            
            // Hide RightAns/WrongAns initially
            if (RightAns != null)
            {
                RightAns.SetActive(false);
            }
            if (WrongAns != null)
            {
                WrongAns.SetActive(false);
            }

            // Set question text
            if (questionText != null)
            {
                questionText.text = question.questionText;
            }

            // Set answer button texts
            int buttonCount = Mathf.Min(answerButtons.Length, question.options.Count);
            for (int i = 0; i < buttonCount; i++)
            {
                if (answerButtonTexts[i] != null)
                {
                    answerButtonTexts[i].text = question.options[i];
                }
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(true);
                    answerButtons[i].interactable = true; // Ensure buttons are interactable
                }
            }

            // Hide unused buttons
            for (int i = buttonCount; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(false);
                }
            }

            // Hide XP reward text initially
            if (xpRewardText != null)
            {
                xpRewardText.gameObject.SetActive(false);
            }

            // Hide progress text initially (for regular quiz mode)
            if (progressText != null && !_isProgressMode)
            {
                progressText.gameObject.SetActive(false);
            }

            // Show panel with unfold animation
            if (quizPanel != null)
            {
                quizPanel.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen(); // Play panel open sound
                StartCoroutine(PlayUnfoldAnimation());
            }
            else
            {
                gameObject.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen(); // Play panel open sound
            }
            
        }

        /// <summary>
        /// Shows a quiz question with progress tracking (for unlock challenges).
        /// Tracks correct answers and calls onQuizCompleted when required count is reached.
        /// </summary>
        /// <param name="question">The quiz question to display</param>
        /// <param name="onAnswerCallback">Called when player selects an answer</param>
        /// <param name="requiredCorrectAnswers">Number of correct answers needed to complete (e.g., 2)</param>
        /// <param name="onQuizCompleted">Called when required correct answers are reached</param>
        /// <param name="onBackCallback">Called when Back button is clicked (optional - for WordLab)</param>
        public void ShowQuestionWithProgress(QuizQuestion question, Action<bool, int> onAnswerCallback, int requiredCorrectAnswers, Action onQuizCompleted, Action onBackCallback = null)
        {
            // Note: totalQuestions is incremented in ShowQuestionInternal for each question

            _isProgressMode = true;
            _correctAnswersCount = 0;
            _requiredCorrectAnswers = requiredCorrectAnswers;
            _onQuizCompleted = onQuizCompleted;
            _onBackPressed = onBackCallback;
            
            // Show back button if callback is provided (WordLab mode)
            if (backButton != null)
            {
                backButton.gameObject.SetActive(onBackCallback != null);
            }

            // Show progress text
            if (progressText != null)
            {
                progressText.gameObject.SetActive(true);
                UpdateProgressText();
            }

            // Show first question using internal method to preserve progress mode
            ShowQuestionInternal(question, (isCorrect, xpReward) =>
            {
                // Track progress
                if (isCorrect)
                {
                    _correctAnswersCount++;
                    UpdateProgressText();

                    // Check if quiz is completed
                    if (_correctAnswersCount >= _requiredCorrectAnswers)
                    {
                        // Ensure the answer callback is invoked for the *final* correct answer.
                        // WordLab uses this callback to record accuracy/XP.
                        onAnswerCallback?.Invoke(isCorrect, xpReward);
                        _onQuizCompleted?.Invoke();
                        return; // Don't call original callback, quiz is complete
                    }
                }

                // Call original callback
                onAnswerCallback?.Invoke(isCorrect, xpReward);

                // Generate and show next question if not completed
                if (_correctAnswersCount < _requiredCorrectAnswers && QuizManager.Instance != null)
                {
                    // Generate next question based on the same word
                    QuizQuestion nextQuestion = QuizManager.Instance.GenerateQuestionForWord(question.wordData);
                    if (nextQuestion != null)
                    {
                        // Wait a bit before showing next question
                        StartCoroutine(ShowNextQuestionAfterDelay(nextQuestion, onAnswerCallback, requiredCorrectAnswers, onQuizCompleted));
                    }
                }
            });
        }

        /// <summary>
        /// Internal method to show question without resetting progress mode
        /// </summary>
        private void ShowQuestionInternal(QuizQuestion question, Action<bool, int> onAnswerCallback, Action onContinueCallback = null)
        {
            if (question == null || question.options == null || question.options.Count == 0)
            {
                Debug.LogWarning("Invalid question provided to QuizView");
                return;
            }

            _currentQuestion = question;
            _onAnswerSelected = onAnswerCallback;
            _onContinuePressed = onContinueCallback;
            _timeSinceShow = 0f;
            _isShowing = true;

            // Set question text
            if (questionText != null)
            {
                questionText.text = question.questionText;
            }

            // Set answer button texts
            int buttonCount = Mathf.Min(answerButtons.Length, question.options.Count);
            for (int i = 0; i < buttonCount; i++)
            {
                if (answerButtonTexts[i] != null)
                {
                    answerButtonTexts[i].text = question.options[i];
                }
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(true);
                    answerButtons[i].interactable = true; // Ensure buttons are interactable
                }
            }

            // Hide unused buttons
            for (int i = buttonCount; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(false);
                }
            }

            // Hide XP reward text initially
            if (xpRewardText != null)
            {
                xpRewardText.gameObject.SetActive(false);
            }

            // Show progress text if in progress mode
            if (progressText != null && _isProgressMode)
            {
                progressText.gameObject.SetActive(true);
                UpdateProgressText();
            }
            else if (progressText != null)
            {
                progressText.gameObject.SetActive(false);
            }
            
            // Show back button if callback is provided (WordLab mode, not gameplay)
            if (backButton != null)
            {
                backButton.gameObject.SetActive(_onBackPressed != null);
            }

            // Show panel with unfold animation
            if (quizPanel != null)
            {
                quizPanel.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen(); // Play panel open sound
                StartCoroutine(PlayUnfoldAnimation());
            }
            else
            {
                gameObject.SetActive(true);
                AudioManager.Instance?.PlayPanelOpen(); // Play panel open sound
            }
        }

        /// <summary>
        /// Updates the progress text (e.g., "1/2")
        /// </summary>
        private void UpdateProgressText()
        {
            if (progressText != null)
            {
                progressText.text = $"{_correctAnswersCount}/{_requiredCorrectAnswers}";
            }
        }

        /// <summary>
        /// Shows next question after a short delay
        /// </summary>
        private IEnumerator ShowNextQuestionAfterDelay(QuizQuestion nextQuestion, Action<bool, int> onAnswerCallback, int requiredCorrectAnswers, Action onQuizCompleted)
        {
            yield return new WaitForSeconds(1.5f); // Wait before showing next question

            // Reset UI state
            disableAll();
            if (xpRewardText != null)
            {
                xpRewardText.gameObject.SetActive(false);
            }

            // Show next question using internal method
            ShowQuestionInternal(nextQuestion, (isCorrect, xpReward) =>
            {
                // Track progress
                if (isCorrect)
                {
                    _correctAnswersCount++;
                    UpdateProgressText();

                    // Check if quiz is completed
                    if (_correctAnswersCount >= _requiredCorrectAnswers)
                    {
                        // Ensure the answer callback is invoked for the *final* correct answer.
                        // WordLab uses this callback to record accuracy/XP.
                        onAnswerCallback?.Invoke(isCorrect, xpReward);
                        _onQuizCompleted?.Invoke();
                        return; // Don't call original callback, quiz is complete
                    }
                }

                // Call original callback
                onAnswerCallback?.Invoke(isCorrect, xpReward);

                // Generate and show next question if not completed
                if (_correctAnswersCount < _requiredCorrectAnswers && QuizManager.Instance != null)
                {
                    QuizQuestion nextQ = QuizManager.Instance.GenerateQuestionForWord(nextQuestion.wordData);
                    if (nextQ != null)
                    {
                        StartCoroutine(ShowNextQuestionAfterDelay(nextQ, onAnswerCallback, requiredCorrectAnswers, onQuizCompleted));
                    }
                }
            });
        }
        
        /// <summary>
        /// Plays the paper unfold animation (panel appearing).
        /// Animates from folded (scaleY=0) to unfolded (scaleY=1).
        /// </summary>
        private IEnumerator PlayUnfoldAnimation()
        {
            if (_panelRectTransform == null)
                yield break;
                
            _isAnimating = true;
            
            float elapsed = 0f;
            Vector3 startScale = new Vector3(1f, 0f, 1f); // Folded (flat horizontally)
            Vector3 endScale = Vector3.one; // Fully unfolded
            
            // Also animate slight rotation for paper effect
            Vector3 startRotation = new Vector3(90f, 0f, 0f); // Folded back
            Vector3 endRotation = Vector3.zero; // Flat facing camera
            
            // Set initial state
            _panelRectTransform.localScale = startScale;
            _panelRectTransform.localEulerAngles = startRotation;
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = 0f;
            
            while (elapsed < animationDuration)
            {
                elapsed += Time.unscaledDeltaTime; // Use unscaledDeltaTime in case game is paused
                float t = elapsed / animationDuration;
                
                // Apply easing for smoother animation
                if (useEasing)
                {
                    t = EaseOutBack(t);
                }
                
                // Interpolate scale (unfold effect)
                _panelRectTransform.localScale = Vector3.Lerp(startScale, endScale, t);
                
                // Interpolate rotation (paper flip)
                _panelRectTransform.localEulerAngles = Vector3.Lerp(startRotation, endRotation, t);
                
                // Fade in
                if (_panelCanvasGroup != null)
                    _panelCanvasGroup.alpha = t;
                
                yield return null;
            }
            
            // Ensure final state
            _panelRectTransform.localScale = endScale;
            _panelRectTransform.localEulerAngles = endRotation;
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = 1f;
            
            _isAnimating = false;
        }
        
        /// <summary>
        /// Plays the paper fold animation (panel disappearing).
        /// Animates from unfolded (scaleY=1) to folded (scaleY=0).
        /// </summary>
        private IEnumerator PlayFoldAnimation(Action onComplete)
        {
            if (_panelRectTransform == null)
            {
                onComplete?.Invoke();
                yield break;
            }
                
            _isAnimating = true;
            
            float elapsed = 0f;
            Vector3 startScale = Vector3.one; // Fully unfolded
            Vector3 endScale = new Vector3(1f, 0f, 1f); // Folded (flat horizontally)
            
            // Also animate slight rotation for paper effect
            Vector3 startRotation = Vector3.zero; // Flat facing camera
            Vector3 endRotation = new Vector3(-90f, 0f, 0f); // Folding away
            
            while (elapsed < animationDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / animationDuration;
                
                // Apply easing
                if (useEasing)
                {
                    t = EaseInBack(t);
                }
                
                // Interpolate scale (fold effect)
                _panelRectTransform.localScale = Vector3.Lerp(startScale, endScale, t);
                
                // Interpolate rotation (paper flip)
                _panelRectTransform.localEulerAngles = Vector3.Lerp(startRotation, endRotation, t);
                
                // Fade out
                if (_panelCanvasGroup != null)
                    _panelCanvasGroup.alpha = 1f - t;
                
                yield return null;
            }
            
            // Ensure final state
            _panelRectTransform.localScale = endScale;
            _panelRectTransform.localEulerAngles = endRotation;
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = 0f;
            
            _isAnimating = false;
            
            onComplete?.Invoke();
        }
        
        /// <summary>
        /// Ease out back - overshoots slightly then settles (bouncy unfold).
        /// </summary>
        private float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
        }
        
        /// <summary>
        /// Ease in back - pulls back slightly then accelerates (anticipation fold).
        /// </summary>
        private float EaseInBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return c3 * t * t * t - c1 * t * t;
        }

        private void OnAnswerSelected(int buttonIndex)
        {
            if (!_isShowing || _currentQuestion == null)
                return;
            
            // Play button click sound
            AudioManager.Instance?.PlayButtonClick();
            
            // Disable all answer buttons to prevent multiple clicks
            if (answerButtons != null)
            {
                foreach (var button in answerButtons)
                {
                    if (button != null)
                    {
                        button.interactable = false;
                    }
                }
            }

            bool isCorrect = false;
            int xpReward = 0;

            if (buttonIndex >= 0)
            {
                bool clickedCorrect = buttonIndex == _currentQuestion.correctAnswerIndex;
                isCorrect = clickedCorrect;
                xpReward = clickedCorrect ? 50 : 0; // Base XP reward for correct answer

                // Update accuracy counters exactly when the player answers.
                float totalQuestions = PlayerPrefs.GetFloat("totalQuestions", 0f) + 1f;
                PlayerPrefs.SetFloat("totalQuestions", totalQuestions);

                if (clickedCorrect)
                {
                    float correctAnswers = PlayerPrefs.GetFloat("correctAnswers", 0f) + 1f;
                    PlayerPrefs.SetFloat("correctAnswers", correctAnswers);
                }

                PlayerPrefs.Save();
                AccuracyTracker.RefreshAndNotify();
                UpdateBestStreak(clickedCorrect);

                if (autoCloseAfterAnswer)
                {
                    // Gameplay mode: Show RightAns/WrongAns object.
                    if (clickedCorrect)
                    {
                        if (RightAns != null) RightAns.SetActive(true);
                        if (WrongAns != null) WrongAns.SetActive(false);
                    }
                    else
                    {
                        if (WrongAns != null) WrongAns.SetActive(true);
                        if (RightAns != null) RightAns.SetActive(false);
                    }
                }
                else
                {
                    // WordLab mode: Show "Correct"/"Incorrect" text.
                    if (xpRewardText != null)
                    {
                        xpRewardText.text = clickedCorrect ? "Correct" : "Incorrect";
                        xpRewardText.color = clickedCorrect
                            ? new Color32(0x35, 0x71, 0x0D, 0xFF)
                            : Color.red;
                        xpRewardText.gameObject.SetActive(true);
                    }
                }
            }
            // buttonIndex == -1 means auto-close (no answer)

            // Call callback
            _onAnswerSelected?.Invoke(isCorrect, xpReward);

            // Auto-close after delay if in gameplay mode
            if (autoCloseAfterAnswer)
            {
                StartCoroutine(AutoCloseAfterDelay());
            }
            else
            {
                // WordLab mode: Keep panel open, wait for Continue button
                _isShowing = false; // Prevent further answer selections
            }
        }

        /// <summary>
        /// Auto-closes the panel after showing answer result (for gameplay mode)
        /// </summary>
        private IEnumerator AutoCloseAfterDelay()
        {
            // Use shorter delay in practice mode
            float delay = _skipAnimations ? practiceAutoCloseDelay : gameplayAutoCloseDelay;
            yield return new WaitForSeconds(delay);
            
            // Hide RightAns/WrongAns objects
            if (RightAns != null)
            {
                RightAns.SetActive(false);
            }
            if (WrongAns != null)
            {
                WrongAns.SetActive(false);
            }
            
            // Close panel and call continue callback
            Continue();
        }

        private void UpdateBestStreak(bool isCorrect)
        {
            int currentStreak = isCorrect ? PlayerPrefs.GetInt(CurrentCorrectStreakPrefsKey, 0) + 1 : 0;
            PlayerPrefs.SetInt(CurrentCorrectStreakPrefsKey, currentStreak);

            int bestStreak = PlayerPrefs.GetInt(BestCorrectStreakPrefsKey, 0);
            if (currentStreak > bestStreak)
            {
                PlayerPrefs.SetInt(BestCorrectStreakPrefsKey, currentStreak);
            }

            PlayerPrefs.Save();
        }
        public void Continue()
        {
            if (_isAnimating) return; // Don't allow during animation
            
            // In practice mode, skip fold animation for faster transitions
            if (_skipAnimations)
            {
                // Quick continue - no animation
                _onContinuePressed?.Invoke();
                return;
            }
            
            // Play panel close sound
            AudioManager.Instance?.PlayPanelClose();
            
            // Play fold animation, then hide and call continue callback
            StartCoroutine(PlayFoldAnimation(() =>
            {
                HideImmediate();
                _onContinuePressed?.Invoke();
            }));
        }
        
        /// <summary>
        /// Called when Back button is clicked (for WordLab quiz)
        /// </summary>
        private void OnBackButtonClicked()
        {
            if (_isAnimating) return; // Don't allow during animation
            
            // Play button click sound
            AudioManager.Instance?.PlayButtonClick();
            
            // Save callback before HideImmediate() clears it
            Action backCallback = _onBackPressed;
            
            // Play fold animation, then hide and call back callback
            StartCoroutine(PlayFoldAnimation(() =>
            {
                HideImmediate();
                backCallback?.Invoke();
            }));
        }
        
        /// <summary>
        /// Quickly updates the quiz to show a new question without animations.
        /// Used for practice mode to provide faster transitions between questions.
        /// </summary>
        public void UpdateQuestionQuick(QuizQuestion question, Action<bool, int> onAnswerCallback, Action onContinueCallback = null)
        {
            if (question == null || question.options == null || question.options.Count == 0)
            {
                Debug.LogWarning("Invalid question provided to QuizView.UpdateQuestionQuick");
                return;
            }

            _currentQuestion = question;
            _onAnswerSelected = onAnswerCallback;
            _onContinuePressed = onContinueCallback;
            _timeSinceShow = 0f;
            _isShowing = true;

            // Hide RightAns/WrongAns
            if (RightAns != null) RightAns.SetActive(false);
            if (WrongAns != null) WrongAns.SetActive(false);

            // Update question text
            if (questionText != null)
            {
                questionText.text = question.questionText;
            }

            // Update answer button texts
            int buttonCount = Mathf.Min(answerButtons.Length, question.options.Count);
            for (int i = 0; i < buttonCount; i++)
            {
                if (answerButtonTexts[i] != null)
                {
                    answerButtonTexts[i].text = question.options[i];
                }
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(true);
                    answerButtons[i].interactable = true;
                }
            }

            // Hide unused buttons
            for (int i = buttonCount; i < answerButtons.Length; i++)
            {
                if (answerButtons[i] != null)
                {
                    answerButtons[i].gameObject.SetActive(false);
                }
            }

            // Hide XP reward text
            if (xpRewardText != null)
            {
                xpRewardText.gameObject.SetActive(false);
            }

            // Re-enable answer buttons (they were disabled after previous answer)
            foreach (var btn in answerButtons)
            {
                if (btn != null)
                {
                    btn.interactable = true;
                    // Reset button colors if needed
                    var colors = btn.colors;
                    colors.normalColor = Color.white;
                    btn.colors = colors;
                }
            }
        }

        /// <summary>
        /// Continues to the next question quickly without fold/unfold animations.
        /// Used for practice mode for faster transitions.
        /// </summary>
        public void ContinueQuickToNext(QuizQuestion nextQuestion, Action<bool, int> onAnswerCallback, Action onContinueCallback)
        {
            // Reset UI state immediately (no animation)
            if (RightAns != null) RightAns.SetActive(false);
            if (WrongAns != null) WrongAns.SetActive(false);
            
            // Update to next question without animations
            UpdateQuestionQuick(nextQuestion, onAnswerCallback, onContinueCallback);
        }

        /// <summary>
        /// Enables or disables practice mode for faster transitions.
        /// When enabled, uses shorter delays and skips fold/unfold animations.
        /// </summary>
        public void SetPracticeMode(bool enabled)
        {
            _skipAnimations = enabled;
        }

        /// <summary>
        /// Sets the back button callback. Call this before ShowQuestion to enable back button.
        /// </summary>
        public void SetBackButtonCallback(Action onBackCallback)
        {
            _onBackPressed = onBackCallback;
            
            // Show back button if callback is provided
            if (backButton != null && onBackCallback != null)
            {
                backButton.gameObject.SetActive(true);
            }
        }

        /// <summary>
        /// Clears the back button callback
        /// </summary>
        public void ClearBackButtonCallback()
        {
            _onBackPressed = null;
            if (backButton != null)
            {
                backButton.gameObject.SetActive(false);
            }
        }

        public void disableAll()
        {
            if (WrongAns != null)
                WrongAns.SetActive(false);
            if (RightAns != null)
                RightAns.SetActive(false);
            if (answerButtons != null)
            {
                foreach (var button in answerButtons)
                {
                    if (button != null)
                    {
                        var incorrectObj = button.transform.Find("InCorrect");
                        if (incorrectObj != null)
                            incorrectObj.gameObject.SetActive(false);
                        var correctObj = button.transform.Find("Correct");
                        if (correctObj != null)
                            correctObj.gameObject.SetActive(false);
                    }
                }
            }
        }
        
        /// <summary>
        /// Hides the quiz panel with fold animation.
        /// </summary>
        public void Hide()
        {
            if (_isAnimating) return;
            
            _isShowing = false;
            _currentQuestion = null;
            _onAnswerSelected = null;

            // Play panel close sound
            AudioManager.Instance?.PlayPanelClose();

            // Play fold animation then hide
            StartCoroutine(PlayFoldAnimation(() =>
            {
                HideImmediate();
            }));
        }
        
        /// <summary>
        /// Immediately hides the quiz panel without animation.
        /// Used for initial state and after animation completes.
        /// </summary>
        private void HideImmediate()
        {
            _isShowing = false;
            _currentQuestion = null;
            _onAnswerSelected = null;
            _onQuizCompleted = null;
            _onBackPressed = null;
            _isProgressMode = false;
            _correctAnswersCount = 0;
            _requiredCorrectAnswers = 0;
            
            // Hide back button
            if (backButton != null)
            {
                backButton.gameObject.SetActive(false);
            }

            if (quizPanel != null)
            {
                disableAll();
                quizPanel.SetActive(false);
                
                // Reset transform for next show
                if (_panelRectTransform != null)
                {
                    _panelRectTransform.localScale = Vector3.one;
                    _panelRectTransform.localEulerAngles = Vector3.zero;
                }
                if (_panelCanvasGroup != null)
                {
                    _panelCanvasGroup.alpha = 1f;
                }
            }
            else
            {
                gameObject.SetActive(false);
            }

            if (xpRewardText != null)
            {
                xpRewardText.gameObject.SetActive(false);
            }

            if (progressText != null)
            {
                progressText.gameObject.SetActive(false);
            }
            
            // Reset gameplay mode
            autoCloseAfterAnswer = false;
            
            // Re-enable answer buttons for next question
            if (answerButtons != null)
            {
                foreach (var button in answerButtons)
                {
                    if (button != null)
                    {
                        button.interactable = true;
                    }
                }
            }
        }
    }
}

