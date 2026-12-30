using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vocabulary;

public class WordLab : MonoBehaviour
{
    [Header("Prefeb of Data Holder Word")]
    public GameObject WordDataHolderPrefeb;

    [Header("Trasform InSide Words Prefeb Spawn ")]
    public Transform ParentOfWordsHolder;

    [Header("Progress bootstrap")]
    [Tooltip("When the player has no word progress yet, this many words are set to Unlocked at once (no discover quiz needed for those).")]
    [SerializeField] private int initialUnlockedWordCount = 5;

    [Header("Panels")]
    public GameObject WordsPanel;
    public GameObject WordChallengePanel;

    [Header("Back Button")]
    [Tooltip("Back button on the Challenge Panel to return to Words Panel")]
    public Button BackButton;

    [Header("Unlock Challenge Button")]
    [Tooltip("Button in Challenge Panel to start the unlock quiz")]
    public Button UnlockChallengeButton;
    [Tooltip("Default sprite for the button (InProgress state)")]
    public Sprite defaultButtonSprite;
    [Tooltip("Sprite for the button when word is in Unlocked state")]
    public Sprite unlockedButtonSprite;
    [Tooltip("Sprite for the button when word is in Mastered state")]
    public Sprite masteredButtonSprite;
    [Tooltip("Child text to show when word is in Unlocked state")]
    public GameObject unlockedStateText;
    [Tooltip("Child text to show when word is in Mastered state")]
    public GameObject masteredStateText;

    [Header("Quiz System")]
    [Tooltip("QuizView component to display quiz questions")]
    public QuizView quizView;

    [Header("Unlock Popup")]
    [Tooltip("Popup GameObject that shows 'Word Unlocked' message")]
    public GameObject unlockPopup;
    [Tooltip("Text component in unlock popup to display message")]
    public TextMeshProUGUI unlockPopupText;
    [Tooltip("Delay in seconds before closing panels after unlock")]
    public float unlockDelay = 0.5f;  // Faster transition

    [Header("Challenge Panel Texts")]
    public TextMeshProUGUI Word;
    public TextMeshProUGUI Defination;
    public TextMeshProUGUI Synonyms;
    public TextMeshProUGUI Antonyms;
    public TextMeshProUGUI Sentence;
    public TextMeshProUGUI PartofSpeech;

    private List<WordDataHolder> spawnedWordHolders = new List<WordDataHolder>();
    private WordData currentSelectedWord;
    private WordDataHolder currentWordHolder;
    private int correctAnswersCount = 0;
    private const int REQUIRED_CORRECT_ANSWERS_DISCOVER = 2;  // InProgress → Unlocked
    private const int REQUIRED_CORRECT_ANSWERS_MASTERY = 4;   // Unlocked → Mastered
    private const string MASTERED_POINTS_PREFIX = "MasteredPoints_";
    private const int INITIAL_MASTERED_POINTS = 1;  // Starting points when becoming Mastered (1 wrong answer = lose mastery)
    
    private WordLabQuizMode currentQuizMode = WordLabQuizMode.Discover;
    private bool isPracticeMode = false;  // For unlimited practice in Mastered state
    private bool _practiceWordLostMastery = false;  // Flag to track if word lost mastery during practice
    
    // XP system
    private VocabularyScore _vocabularyScore;
    private const int XP_REWARD_CORRECT = 50;   // XP added for correct answer
    private const int XP_PENALTY_WRONG = 25;    // XP deducted for wrong answer

    private void Start()
    {
        // Initialize XP system
        _vocabularyScore = new VocabularyScore();
        
        // Wait for DictionaryManager to load, then spawn words
        if (DictionaryManager.Instance != null && DictionaryManager.Instance.IsLoaded)
        {
            SpawnWords();
        }
        else
        {
            // Wait a frame for DictionaryManager to initialize
            StartCoroutine(WaitForDictionaryAndSpawn());
        }

        // Set initial panel states
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(true);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }

        // Setup back button
        SetupBackButton();

        // Setup unlock challenge button
        SetupUnlockChallengeButton();

        // Hide unlock popup initially
        if (unlockPopup != null)
        {
            unlockPopup.SetActive(false);
        }
    }

    /// <summary>
    /// Sets up the back button to return to words panel
    /// </summary>
    private void SetupBackButton()
    {
        if (BackButton != null)
        {
            BackButton.onClick.RemoveAllListeners();
            BackButton.onClick.AddListener(OnBackToWordsPanel);
        }
        else
        {
            Debug.LogWarning("WordLab: BackButton is not assigned! Please assign it in the Inspector.");
        }
    }

    /// <summary>
    /// Sets up the unlock challenge button to start quiz
    /// </summary>
    private void SetupUnlockChallengeButton()
    {
        if (UnlockChallengeButton != null)
        {
            UnlockChallengeButton.onClick.RemoveAllListeners();
            UnlockChallengeButton.onClick.AddListener(OnUnlockChallengeClicked);
        }
        else
        {
            Debug.LogWarning("WordLab: UnlockChallengeButton is not assigned! Please assign it in the Inspector.");
        }
    }

    private System.Collections.IEnumerator WaitForDictionaryAndSpawn()
    {
        // Wait until DictionaryManager is loaded
        while (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            yield return null;
        }
        
        SpawnWords();
    }

    /// <summary>
    /// Spawns WordDataHolder prefabs for each word in the dictionary
    /// </summary>
    private void SpawnWords()
    {
        if (WordDataHolderPrefeb == null || ParentOfWordsHolder == null)
        {
            Debug.LogError("WordLab: WordDataHolderPrefeb or ParentOfWordsHolder is not assigned!");
            return;
        }

        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            Debug.LogError("WordLab: DictionaryManager is not loaded!");
            return;
        }

        // Clear existing spawned words
        ClearSpawnedWords();

        // Get all words from dictionary
        List<WordData> allWords = DictionaryManager.Instance.GetAllWords();
        
        if (allWords == null || allWords.Count == 0)
        {
            Debug.LogWarning("WordLab: No words found in dictionary!");
            return;
        }

        Debug.Log($"WordLab: Spawning {allWords.Count} words");

        // Spawn WordDataHolder prefab for each word
        foreach (WordData wordData in allWords)
        {
            if (wordData != null && !string.IsNullOrEmpty(wordData.word))
            {
                SpawnWordHolder(wordData);
            }
        }

        EnsureInitialWordsUnlocked();

        Debug.Log($"WordLab: Successfully spawned {spawnedWordHolders.Count} word holders");
    }

    /// <summary>
    /// If the player has no word progress yet, set the first N words to Unlocked so they can play without the discover flow.
    /// </summary>
    private void EnsureInitialWordsUnlocked()
    {
        if (spawnedWordHolders == null || spawnedWordHolders.Count == 0)
        {
            return;
        }

        bool hasAnyProgress = false;
        foreach (WordDataHolder holder in spawnedWordHolders)
        {
            if (holder == null)
            {
                continue;
            }

            WordState state = holder.GetState();
            if (state == WordState.InProgress || state == WordState.Unlocked || state == WordState.Mastered)
            {
                hasAnyProgress = true;
                break;
            }
        }

        if (hasAnyProgress)
        {
            return;
        }

        int n = Mathf.Clamp(initialUnlockedWordCount, 1, spawnedWordHolders.Count);
        for (int i = 0; i < n; i++)
        {
            if (spawnedWordHolders[i] != null)
                spawnedWordHolders[i].SetState(WordState.Unlocked);
        }

        AchievementManager.RefreshMilestoneAchievementsFromWordStates();
        ChallengeManager.RefreshWordStateChallenges();
        Debug.Log($"WordLab: No progress found. Auto-unlocked first {n} word(s).");
    }

    /// <summary>
    /// Clears all spawned word holders
    /// </summary>
    private void ClearSpawnedWords()
    {
        foreach (var holder in spawnedWordHolders)
        {
            if (holder != null)
            {
                Destroy(holder.gameObject);
            }
        }
        spawnedWordHolders.Clear();
    }

    /// <summary>
    /// Called when a word is selected/clicked (legacy - defaults to Discover mode)
    /// </summary>
    public void OnWordSelected(WordData wordData, WordDataHolder holder = null)
    {
        OnWordSelected(wordData, holder, WordLabQuizMode.Discover);
    }

    /// <summary>
    /// Called when a word is selected/clicked with specific quiz mode
    /// </summary>
    public void OnWordSelected(WordData wordData, WordDataHolder holder, WordLabQuizMode quizMode)
    {
        if (wordData == null) return;

        currentSelectedWord = wordData;
        currentWordHolder = holder;
        currentQuizMode = quizMode;
        correctAnswersCount = 0; // Reset quiz progress
        isPracticeMode = (quizMode == WordLabQuizMode.Practice);
        UpdateUI(wordData);
        
        // Update the challenge button UI based on quiz mode/word state
        UpdateChallengeButtonUI(quizMode);

        // Show challenge panel and hide words panel
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(false);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(true);
        }
    }
    
    /// <summary>
    /// Updates the challenge button UI based on the word state/quiz mode
    /// </summary>
    private void UpdateChallengeButtonUI(WordLabQuizMode quizMode)
    {
        if (UnlockChallengeButton == null) return;
        
        // Get the Image component of the button
        UnityEngine.UI.Image buttonImage = UnlockChallengeButton.GetComponent<UnityEngine.UI.Image>();
        
        // Hide all state texts first
        if (unlockedStateText != null) unlockedStateText.SetActive(false);
        if (masteredStateText != null) masteredStateText.SetActive(false);
        
        switch (quizMode)
        {
            case WordLabQuizMode.Discover:
                // InProgress state - use default sprite
                if (buttonImage != null && defaultButtonSprite != null)
                {
                    buttonImage.sprite = defaultButtonSprite;
                }
                break;
                
            case WordLabQuizMode.Mastery:
                // Unlocked state - use unlocked sprite and show unlocked text
                if (buttonImage != null && unlockedButtonSprite != null)
                {
                    buttonImage.sprite = unlockedButtonSprite;
                }
                if (unlockedStateText != null)
                {
                    unlockedStateText.SetActive(true);
                }
                break;
                
            case WordLabQuizMode.Practice:
                // Mastered state - use mastered sprite and show mastered text
                if (buttonImage != null && masteredButtonSprite != null)
                {
                    buttonImage.sprite = masteredButtonSprite;
                }
                if (masteredStateText != null)
                {
                    masteredStateText.SetActive(true);
                }
                break;
        }
    }

    /// <summary>
    /// Called when Unlock Challenge button is clicked
    /// Starts the quiz based on current quiz mode
    /// </summary>
    private void OnUnlockChallengeClicked()
    {
        if (currentSelectedWord == null)
        {
            Debug.LogWarning("WordLab: No word selected for unlock challenge!");
            return;
        }

        if (quizView == null)
        {
            Debug.LogError("WordLab: QuizView is not assigned!");
            return;
        }

        if (QuizManager.Instance == null)
        {
            Debug.LogError("WordLab: QuizManager.Instance is null!");
            return;
        }

        // Reset quiz progress
        correctAnswersCount = 0;

        // Generate first question based on current word
        QuizQuestion question = QuizManager.Instance.GenerateQuestionForWord(currentSelectedWord);
        if (question == null)
        {
            Debug.LogWarning("WordLab: Failed to generate quiz question!");
            return;
        }

        // Hide challenge panel and show quiz
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }

        // Start quiz based on mode
        switch (currentQuizMode)
        {
            case WordLabQuizMode.Discover:
                // InProgress → Unlocked (2 correct answers)
                quizView.ShowQuestionWithProgress(question, OnQuizAnswerSelected, REQUIRED_CORRECT_ANSWERS_DISCOVER, OnDiscoverQuizCompleted, OnQuizBackButtonClicked);
                Debug.Log($"WordLab: Starting Discover quiz (need {REQUIRED_CORRECT_ANSWERS_DISCOVER} correct answers)");
                break;
                
            case WordLabQuizMode.Mastery:
                // Unlocked → Mastered (4 correct answers)
                quizView.ShowQuestionWithProgress(question, OnQuizAnswerSelected, REQUIRED_CORRECT_ANSWERS_MASTERY, OnMasteryQuizCompleted, OnQuizBackButtonClicked);
                Debug.Log($"WordLab: Starting Mastery quiz (need {REQUIRED_CORRECT_ANSWERS_MASTERY} correct answers)");
                break;
                
            case WordLabQuizMode.Practice:
                // Mastered state - unlimited practice
                StartPracticeQuiz(question);
                Debug.Log("WordLab: Starting Practice quiz (unlimited, adds/deducts points)");
                break;
        }
    }

    /// <summary>
    /// Called when player answers a quiz question
    /// Handles XP rewards/penalties for Discover and Mastery modes
    /// </summary>
    private void OnQuizAnswerSelected(bool isCorrect, int xpReward)
    {
       // AchievementManager.RecordQuizAnswer(isCorrect);

        // Keep VocabularyScore accuracy in sync with the quiz flow.
        // This is separate from PlayerPrefs-based accuracy.
        if (_vocabularyScore != null)
        {
            _vocabularyScore.RecordAnswer(isCorrect);
        }

        if (isCorrect)
        {
            correctAnswersCount++;
            int requiredAnswers = currentQuizMode == WordLabQuizMode.Mastery ? REQUIRED_CORRECT_ANSWERS_MASTERY : REQUIRED_CORRECT_ANSWERS_DISCOVER;
            Debug.Log($"WordLab: Correct answer! Progress: {correctAnswersCount}/{requiredAnswers}");
            
            // Add XP for correct answer
            if (_vocabularyScore != null)
            {
                _vocabularyScore.AddXP(XP_REWARD_CORRECT);
                Debug.Log($"WordLab: +{XP_REWARD_CORRECT} XP (Total: {_vocabularyScore.TotalXP})");
            }
        }
        else
        {
            // Deduct XP for wrong answer
            if (_vocabularyScore != null)
            {
                _vocabularyScore.DeductXP(XP_PENALTY_WRONG);
                Debug.Log($"WordLab: -{XP_PENALTY_WRONG} XP (Total: {_vocabularyScore.TotalXP})");
            }
        }
    }

    /// <summary>
    /// Called when Discover quiz is completed (2 correct answers achieved)
    /// Changes state from InProgress to Unlocked
    /// </summary>
    private void OnDiscoverQuizCompleted()
    {
        Debug.Log("WordLab: Discover quiz completed! Unlocking word...");
        AchievementManager.RefreshMilestoneAchievementsFromWordStates();
        
        // Show unlock popup
        ShowPopup("Word Unlocked!", currentSelectedWord?.word ?? "");

        // Update word state to Unlocked
        if (currentWordHolder != null)
        {
            currentWordHolder.SetState(WordState.Unlocked);
        }
        else
        {
            WordDataHolder holder = FindWordHolder(currentSelectedWord);
            if (holder != null)
            {
                holder.SetState(WordState.Unlocked);
            }
        }

        // Close panels after delay
        StartCoroutine(ClosePanelsAfterDelay());
    }

    /// <summary>
    /// Called when Mastery quiz is completed (4 correct answers achieved)
    /// Changes state from Unlocked to Mastered
    /// </summary>
    private void OnMasteryQuizCompleted()
    {
        Debug.Log("WordLab: Mastery quiz completed! Word is now Mastered!");
        AchievementManager.RefreshMilestoneAchievementsFromWordStates();
        
        // Show mastered popup
        ShowPopup("Word Mastered!", currentSelectedWord?.word ?? "");

        // Update word state to Mastered and set initial mastered points
        if (currentWordHolder != null)
        {
            currentWordHolder.SetState(WordState.Mastered);
        }
        else
        {
            WordDataHolder holder = FindWordHolder(currentSelectedWord);
            if (holder != null)
            {
                holder.SetState(WordState.Mastered);
            }
        }

        // Set initial mastered points
        if (currentSelectedWord != null)
        {
            SetMasteredPoints(currentSelectedWord.word, INITIAL_MASTERED_POINTS);
        }

        // Close panels after delay
        StartCoroutine(ClosePanelsAfterDelay());
    }

    /// <summary>
    /// Starts the practice quiz for Mastered words (unlimited questions)
    /// Uses gameplay mode for auto-advance with back button support
    /// </summary>
    private void StartPracticeQuiz(QuizQuestion question)
    {
        isPracticeMode = true;
        _practiceWordLostMastery = false;
        
        // Enable practice mode for faster transitions (shorter delays, no animations)
        quizView.SetPracticeMode(true);
        
        // Set back button callback so player can exit practice mode
        quizView.SetBackButtonCallback(OnPracticeBackButtonClicked);
        
        // Show quiz in gameplay mode (auto-advances) with practice answer handler
        quizView.ShowQuestion(question, OnPracticeQuizAnswered, OnPracticeQuizAutoAdvance, isGameplayMode: true);
    }

    /// <summary>
    /// Called when back button is clicked during practice quiz
    /// Exits practice mode and returns to words panel
    /// </summary>
    private void OnPracticeBackButtonClicked()
    {
        isPracticeMode = false;
        _practiceWordLostMastery = false;
        
        // Disable practice mode on quizView and clear callbacks
        if (quizView != null)
        {
            quizView.SetPracticeMode(false);
            quizView.ClearBackButtonCallback();
            quizView.Hide();
        }
        
        // Return to words panel
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(true);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }
        
        // Refresh word holders to show updated state
        RefreshWordHolders();
    }

    /// <summary>
    /// Called when player answers a practice quiz question
    /// Adds or deducts mastered points
    /// </summary>
    private void OnPracticeQuizAnswered(bool isCorrect, int xpReward)
    {
        if (currentSelectedWord == null) return;
       // AchievementManager.RecordQuizAnswer(isCorrect);

        // Keep VocabularyScore accuracy in sync with the practice flow.
        if (_vocabularyScore != null)
        {
            _vocabularyScore.RecordAnswer(isCorrect);
        }

        string word = currentSelectedWord.word;
        int currentPoints = GetMasteredPoints(word);

        if (isCorrect)
        {
            // Add 1 point for correct answer
            currentPoints++;
            SetMasteredPoints(word, currentPoints);
            Debug.Log($"WordLab: Practice correct! Mastered points: {currentPoints}");
            
            // Add XP for correct answer
            if (_vocabularyScore != null)
            {
                _vocabularyScore.AddXP(XP_REWARD_CORRECT);
                Debug.Log($"WordLab: +{XP_REWARD_CORRECT} XP (Total: {_vocabularyScore.TotalXP})");
            }
        }
        else 
        {
            // Deduct 1 point for wrong answer
            currentPoints--;
            SetMasteredPoints(word, currentPoints);
            Debug.Log($"WordLab: Practice wrong! Mastered points: {currentPoints}");
            
            // Deduct XP for wrong answer
            if (_vocabularyScore != null)
            {
                _vocabularyScore.DeductXP(XP_PENALTY_WRONG);
                Debug.Log($"WordLab: -{XP_PENALTY_WRONG} XP (Total: {_vocabularyScore.TotalXP})");
            }

            // Check if points reached 0 - revert to Unlocked state
            if (currentPoints <= 0)
            {
                Debug.Log($"WordLab: Mastered points reached 0! Reverting to Unlocked state.");
                _practiceWordLostMastery = true;
            }
        }
    }

    /// <summary>
    /// Called automatically after practice quiz answer (auto-advance)
    /// Shows next question or handles mastery loss
    /// </summary>
    private void OnPracticeQuizAutoAdvance()
    {
        if (!isPracticeMode || currentSelectedWord == null)
        {
            OnQuizBackButtonClicked();
            return;
        }

        // Check if word lost mastery
        if (_practiceWordLostMastery)
        {
            _practiceWordLostMastery = false;
            
            string word = currentSelectedWord.word;
            
            // Update word state to Unlocked immediately
            if (currentWordHolder != null)
            {
                currentWordHolder.SetState(WordState.Unlocked);
            }
            else
            {
                WordDataHolder holder = FindWordHolder(currentSelectedWord);
                if (holder != null)
                {
                    holder.SetState(WordState.Unlocked);
                }
            }

            // Reset mastered points
            SetMasteredPoints(word, 0);

            // Show popup and close panels quickly
            ShowPopup("Word Lost Mastery!", $"{word} reverted to Unlocked");
            StartCoroutine(ClosePanelsQuick());
            return;
        }

        // Generate and show next question quickly (no animations)
        QuizQuestion nextQuestion = QuizManager.Instance.GenerateQuestionForWord(currentSelectedWord);
        if (nextQuestion != null)
        {
            // Use quick update - no fold/unfold animations
            quizView.ContinueQuickToNext(nextQuestion, OnPracticeQuizAnswered, OnPracticeQuizAutoAdvance);
        }
        else
        {
            // No more questions, go back
            OnPracticeBackButtonClicked();
        }
    }
    
    /// <summary>
    /// Closes panels quickly without delay (for practice mode)
    /// </summary>
    private System.Collections.IEnumerator ClosePanelsQuick()
    {
        // Delay to let player read the "lost mastery" message
        yield return new UnityEngine.WaitForSeconds(1.5f);

        // Reset practice mode
        isPracticeMode = false;

        // Hide unlock popup
        if (unlockPopup != null)
        {
            unlockPopup.SetActive(false);
        }

        // Disable practice mode on quizView and hide
        if (quizView != null)
        {
            quizView.SetPracticeMode(false);
            quizView.Hide();
        }

        // Show words panel
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(true);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }

        // Only refresh the specific word holder that changed
        if (currentWordHolder != null)
        {
            currentWordHolder.RefreshState();
        }
    }

    /// <summary>
    /// Gets mastered points for a word from PlayerPrefs
    /// </summary>
    private int GetMasteredPoints(string word)
    {
        if (string.IsNullOrEmpty(word)) return 0;
        return PlayerPrefs.GetInt(MASTERED_POINTS_PREFIX + word, INITIAL_MASTERED_POINTS);
    }

    /// <summary>
    /// Sets mastered points for a word in PlayerPrefs
    /// </summary>
    private void SetMasteredPoints(string word, int points)
    {
        if (string.IsNullOrEmpty(word)) return;
        PlayerPrefs.SetInt(MASTERED_POINTS_PREFIX + word, Mathf.Max(0, points));
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Shows a popup with title and message
    /// </summary>
    private void ShowPopup(string title, string message)
    {
        if (unlockPopup != null)
        {
            unlockPopup.SetActive(true);
            if (unlockPopupText != null)
            {
                unlockPopupText.text = $"{title}\n{message}";
            }
        }
    }

    /// <summary>
    /// Closes quiz panel and challenge panel after delay
    /// </summary>
    private System.Collections.IEnumerator ClosePanelsAfterDelay()
    {
        yield return new UnityEngine.WaitForSeconds(unlockDelay);

        // Reset practice mode
        isPracticeMode = false;

        // Hide unlock popup
        if (unlockPopup != null)
        {
            unlockPopup.SetActive(false);
        }

        // Hide quiz panel
        if (quizView != null)
        {
            quizView.Hide();
        }

        // Show words panel
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(true);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }

        // Refresh word holders to show updated state
        RefreshWordHolders();
    }

    /// <summary>
    /// Finds the WordDataHolder for a specific word
    /// </summary>
    private WordDataHolder FindWordHolder(WordData wordData)
    {
        if (wordData == null) return null;

        foreach (var holder in spawnedWordHolders)
        {
            if (holder != null && holder.GetWordData() != null && holder.GetWordData().word == wordData.word)
            {
                return holder;
            }
        }
        return null;
    }

    /// <summary>
    /// Refreshes all word holders to update their UI
    /// </summary>
    private void RefreshWordHolders()
    {
        foreach (var holder in spawnedWordHolders)
        {
            if (holder != null)
            {
                // Reload state and update UI
                holder.RefreshState();
            }
        }
    }

    /// <summary>
    /// Called when back button is pressed from challenge panel
    /// </summary>
    public void OnBackToWordsPanel()
    {
        if (WordsPanel != null)
        {
            WordsPanel.SetActive(true);
        }
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// Called when back button is clicked in quiz panel (WordLab)
    /// Returns to challenge panel
    /// </summary>
    private void OnQuizBackButtonClicked()
    {
        // Hide quiz panel
        if (quizView != null)
        {
            quizView.Hide();
        }
        
        // Show challenge panel again
        if (WordChallengePanel != null)
        {
            WordChallengePanel.SetActive(true);
        }
        
        // Reset quiz progress when going back
        correctAnswersCount = 0;
    }

    /// <summary>
    /// Updates the challenge panel UI with word data
    /// </summary>
    private void UpdateUI(WordData wd)
    {
        if (wd == null) return;

        if (Word != null)
            Word.text = wd.word;
        if (Defination != null)
            Defination.text = wd.definition;
        if (Synonyms != null)
            Synonyms.text = wd.synonyms != null && wd.synonyms.Count > 0 ? string.Join(", ", wd.synonyms) : "No synonyms available";
        if (Antonyms != null)
            Antonyms.text = wd.antonyms != null && wd.antonyms.Count > 0 ? string.Join(", ", wd.antonyms) : "No antonyms available";
        if (Sentence != null)
            Sentence.text = wd.sentence;
        if (PartofSpeech != null)
            PartofSpeech.text = wd.part_of_speech ?? "";
    }

    /// <summary>
    /// Spawns a WordDataHolder for a specific word
    /// </summary>
    public void SpawnWordHolder(WordData wordData)
    {
        if (WordDataHolderPrefeb == null || ParentOfWordsHolder == null || wordData == null)
        {
            return;
        }

        GameObject holderObj = Instantiate(WordDataHolderPrefeb, ParentOfWordsHolder);
        WordDataHolder holder = holderObj.GetComponent<WordDataHolder>();
        
        if (holder != null)
        {
            holder.Initialize(wordData, this);
            spawnedWordHolders.Add(holder);
        }
        else
        {
            Debug.LogError("WordLab: WordDataHolderPrefeb doesn't have WordDataHolder component!");
            Destroy(holderObj);
        }
    }

    /// <summary>
    /// Gets the current selected word
    /// </summary>
    public WordData GetCurrentSelectedWord()
    {
        return currentSelectedWord;
    }
}
