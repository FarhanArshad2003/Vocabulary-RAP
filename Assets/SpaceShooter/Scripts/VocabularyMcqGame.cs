using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Vocabulary;
using System.Text;
using static UnityEngine.GraphicsBuffer;

public class VocabularyMcqGame : MonoBehaviour
{
    private const string WordStatePrefsPrefix = "WordState_";
    private const int LockedStateValue = 0;
    private const int UnlockedStateValue = 2;
    private const string CorrectAnswersPrefsKey = "correctAnswers";
    private const string TotalQuestionsPrefsKey = "totalQuestions";
    private const string BestCorrectStreakPrefsKey = "BestCorrectStreak";
    private const string CurrentCorrectStreakPrefsKey = "Achievement_CorrectStreak";
    private const string Stats_CurrentCorrectStreakPrefsKey = "Stats_CorrectStreak";
    private const string PowerupsUsedPrefsKey = "PowerupsUsed";
    private const float WrongOptionDestroyDelay = 0.5f;
    private const float WrongHitSpriteFlashDuration = 1f;

    [Header("Data")]
    [Tooltip("Loads MCQ words from DictionaryManager (same source as Gameplay/WordLab).")]
    [SerializeField] private bool loadFromDictionaryManager = true;

    private List<VocabularyMcqItem> _questions = new List<VocabularyMcqItem>();
    [SerializeField] private bool randomOrder = true;
    [SerializeField] private float nextQuestionDelay = 1f;
    [SerializeField] private float winPauseDelay = 0.5f;

    [Header("Result panel (brief)")]
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private TMP_Text resultPanelHeadlineText;
    [Tooltip("Rich text: synonym/antonym, word, and correct option use distinct colors.")]
    [SerializeField] private TMP_Text resultPanelDescriptionText;
    [SerializeField] private float resultPanelWinDisplaySeconds = 1f;
    [SerializeField] private float resultPanelGameOverDisplaySeconds = 1f;
    [SerializeField] private Color resultHeadlineCorrectColor = new Color(0.2f, 0.78f, 0.35f, 1f);
    [SerializeField] private Color resultHeadlineWrongColor = new Color(0.92f, 0.25f, 0.2f, 1f);
    [Tooltip("Optional: put on the word/headline RectTransform. Slides out before the result panel is hidden.")]
    [SerializeField] private UISlideOutTween resultPanelSlideOutTween;

    [Header("Text References")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("Optional. When assigned, standard synonym/antonym prompts show one line here, e.g. Which option is an antonym of \"Word\" ? (word highlighted). Word Text is hidden for those.")]
    [SerializeField] private TMP_Text questionSentenceText;
    [SerializeField] private TMP_Text option1Text;
    [SerializeField] private TMP_Text option2Text;
    [SerializeField] private TMP_Text option3Text;
    [SerializeField] private TMP_Text resultText;

    [Header("Option Targets (with colliders)")]
    [SerializeField] private GameObject option1Target;
    [SerializeField] private GameObject option2Target;
    [SerializeField] private GameObject option3Target;

    [Header("Win Tick Images (Optional)")]
    [SerializeField] private Image option1Sprite;
    [SerializeField] private Image option2Sprite;
    [SerializeField] private Image option3Sprite;

    [Header("Win/Lose Particle (Optional)")]
    [SerializeField] private GameObject happyParticlePrefab;
    [SerializeField] private GameObject sadParticlePrefab;
    [SerializeField] private float happyParticleDestroyTime = 2f;
    [SerializeField] private float sadParticleDestroyTime = 2f;

    [Header("Streak popup")]
    [Tooltip("UI object (e.g. showStreak). Hidden until 3 or more correct answers in a row.")]
    [SerializeField] private GameObject streakCelebrationRoot;
    [Tooltip("Count label on showStreak. Shows 3x, 4x, 5x, and so on.")]
    [SerializeField] private TMP_Text streakCountText;
    [Tooltip("Seconds the popup stays fully visible before it pops back.")]
    [SerializeField] private float streakCelebrationDuration = 2f;
    private const float StreakPopInDuration = 0.28f;
    private const float StreakPopOutDuration = 0.22f;
    private const int StreakPopupMin = 3;
    private Vector3 _streakPopupScale = Vector3.one;

    [Header("Power Buttons")]
    [SerializeField] private Button skipQuestionPowerButton;
    [SerializeField] private Button destroyWrongOptionPowerButton;
    [SerializeField] private int powerCostCoins = 10;
    [SerializeField] private int xpRewardPerCorrect = 50;
    [SerializeField] private int coinRewardPerCorrect = 20;

    [Header("Option movement")]
    [SerializeField] private float optionSpeedIncrementPerCorrectHit = 5f;

    [Header("Gameover Stats")]
    [SerializeField] private TMP_Text wordsLearnedText;
    [SerializeField] private TMP_Text accuracyText;
    [SerializeField] private TMP_Text streakText;
    [SerializeField] private TMP_Text XpText;
    [SerializeField] private TMP_Text coinsText;
    [Tooltip("Seconds to count up all game over stat texts when the game over panel opens.")]
    [SerializeField] private float gameOverStatsCountDuration = 1.2f;
    //[SerializeField] private TMP_Text unlockAchievementsText;
   // [SerializeField] private ProgressionRewardDatabaseSO xpCoinConversionDatabase;

    // ── In-memory only (no PlayerPrefs) ──────────────────────────────────────
    private int _currentStreak = 0;   // increments when missile hits correct option (shooter); resets on life loss
    private int _highestStreak = 0;   // best streak reached this session
    private int _wordsLearned = 0;   // MCQs fully completed this session
    private int _totalShots = 0;   // every missile that loses a life or misses (wasted)
    private int _correctShots = 0;   // missile hit the correct option (shooter win shot)
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Events (Optional)")]
    [SerializeField] private UnityEvent onCorrectAnswer;
    [SerializeField] private UnityEvent onWrongAnswer;
    [SerializeField] private UnityEvent onQuizCompleted;

    private const string TotalXpPrefsKey = "Vocabulary_TotalXP";
    public Sprite correctSprite;
    public Sprite wrongSprite;
    public Sprite defaultSprite;

    private int _currentQuestionIndex = -1;
    private int[] _questionOrder;
    private bool _waitingForNextQuestion;
    private bool _pointAwardedForCurrentQuestion;
    private bool _forceHideGameplayObjects;
    /// <summary>When Question Sentence Text is used, whether that field should be shown (hidden for single-line fallback prompts).</summary>
    private bool _promptSentenceFieldVisible = true;
    /// <summary>When Question Sentence Text holds the full one-line prompt, Word Text is hidden.</summary>
    private bool _promptWordFieldVisible = true;
    private int _correctMcqsSinceLastUnlock;
    private readonly bool[] _eliminatedOptions = new bool[3];
    private McqOptionMover[] _optionMovers;
    private int _sessionXp;
    private int _sessionCoins;
    private readonly HashSet<string> _knownCompletedAchievementIds = new HashSet<string>();
    private readonly List<int> _sessionUnlockedAchievementNumbers = new List<int>();
    private float _happyParticleCompleteTime;

    // =========================================================================
    // LIFECYCLE
    // =========================================================================

    private void Awake()
    {
        if (resultPanel != null)
            resultPanel.SetActive(false);

        if (streakCelebrationRoot != null)
        {
            Animator streakAnimator = streakCelebrationRoot.GetComponent<Animator>();
            if (streakAnimator != null)
                streakAnimator.enabled = false;

            _streakPopupScale = streakCelebrationRoot.transform.localScale;
            if (_streakPopupScale.sqrMagnitude < 0.0001f)
                _streakPopupScale = Vector3.one;

            if (streakCountText == null)
                streakCountText = FindStreakCountText();

            streakCelebrationRoot.SetActive(false);
        }

        RefreshQuestions(rebuildOrder: false);
    }

    private void Start()
    {
        BuildQuestionOrder();
        SetupAnswerTargets();
        SetupPowerButtons();
        ResetSessionStats();
        ShowNextQuestion();
    }

    // =========================================================================
    // SESSION STATS
    // =========================================================================

    /// <summary>Call once at the start of a new game session to wipe in-memory stats.</summary>
    private void ResetSessionStats()
    {
        _currentStreak = 0;
        _highestStreak = 0;
        _wordsLearned = 0;
        _totalShots = 0;
        _correctShots = 0;
        _sessionXp = 0;
        _sessionCoins = 0;
        CacheCurrentCompletedAchievements();
        _sessionUnlockedAchievementNumbers.Clear();
        RefreshStatsUI();
    }

    /// <summary>
    /// Called when a missile hits the <b>correct</b> option bubble (shooter mode: that wins the round).
    /// Increments streak and correct-shot count.
    /// </summary>
    private void RecordCorrectShot()
    {
        _correctShots++;
        _totalShots++;

        _currentStreak++;
        if (_currentStreak > _highestStreak)
            _highestStreak = _currentStreak;

        RefreshStatsUI();
    }

    /// <summary>
    /// Called on any life-loss event (options reached shoot line without a win,
    /// or hitting a wrong option with a missile).
    /// Resets the current streak to 0.
    /// </summary>
    private void RecordLifeLost()
    {
        _totalShots++;          // counts as a wasted shot
        _currentStreak = 0;
        RefreshStatsUI();
    }

    /// <summary>Called when a full MCQ word is completed (correct option destroyed in shooter mode).</summary>
    private void RecordWordLearned()
    {
        _wordsLearned++;
        RefreshStatsUI();
    }

    /// <summary>Push current values to the three UI texts.</summary>
    private void RefreshStatsUI()
    {
        if (streakText != null)
            streakText.text = _highestStreak.ToString();

        if (wordsLearnedText != null)
            wordsLearnedText.text = _wordsLearned.ToString();

        if (accuracyText != null)
            accuracyText.text = $"{Mathf.RoundToInt(GetSessionAccuracyPercent())}%";

        UpdateRewardTexts();
    }

    private float GetSessionAccuracyPercent()
    {
        if (_totalShots <= 0)
            return 0f;
        return (_correctShots / (float)_totalShots) * 100f;
    }

    // =========================================================================
    // OPTION SELECTION (non-shooter UI path)
    // =========================================================================

    public void SelectOption0() => SelectOption(0);
    public void SelectOption1() => SelectOption(1);
    public void SelectOption2() => SelectOption(2);

    public void SelectOption(int selectedOptionIndex)
    {
        if (_waitingForNextQuestion) return;
        if (!TryGetCurrentItem(out VocabularyMcqItem item)) return;

        bool isCorrect = selectedOptionIndex == item.correctOptionIndex;
        ChallengeManager.RecordQuestionResult(isCorrect, false);
        RecordAccuracyAttempt(isCorrect);

        if (isCorrect)
        {
            AwardPointForCurrentWord(item);
            if (resultText != null) resultText.text = "Correct!";
            onCorrectAnswer?.Invoke();
        }
        else
        {
            if (resultText != null) resultText.text = "Wrong!";
            onWrongAnswer?.Invoke();
        }
    }

    // =========================================================================
    // MISSILE HIT (space-shooter path)
    // =========================================================================

    public void HandleMissileHit(int selectedOptionIndex)
    {
        if (_waitingForNextQuestion) return;
        if (!TryGetCurrentItem(out VocabularyMcqItem item)) return;
        if (selectedOptionIndex < 0 || selectedOptionIndex >= _eliminatedOptions.Length) return;

        if (selectedOptionIndex != item.correctOptionIndex)
        {
            SpaceShooterGameManager gameManager = SpaceShooterGameManager.Instance;
            if (gameManager != null)
                gameManager.LoseLife(1);

            ChallengeManager.RecordQuestionResult(false, false);
            ChallengeManager.RecordWrongAnswerShot();
            RecordAccuracyAttempt(false);
            UpdateStreakStats(false);
            RecordLifeLost();

            if (resultText != null) resultText.text = "Wrong!";
            onWrongAnswer?.Invoke();
            RefreshPowerButtons();
            StartCoroutine(FlashWrongOptionSpriteMissileHit(selectedOptionIndex));
            return;
        }

        if (_eliminatedOptions[selectedOptionIndex]) return;

        _eliminatedOptions[selectedOptionIndex] = true;
        IncreaseOptionMoverSpeedAfterCorrectShot();
        RefreshPowerButtons();
        StartCoroutine(PlayCorrectHitWinSequence(selectedOptionIndex, item));
    }

    // =========================================================================
    // MISSED OPTIONS (reached shoot point without being hit)
    // =========================================================================

    public void HandleOptionsReachedShootPoint()
    {
        if (_waitingForNextQuestion) return;

        _waitingForNextQuestion = true;
        SpaceShooterGameManager gameManager = SpaceShooterGameManager.Instance;
        if (gameManager != null) gameManager.LoseLife(1);

        if (resultText != null) resultText.text = "Missed! Life Lost";

        RecordAccuracyAttempt(false);
        UpdateStreakStats(false);
        RecordLifeLost();               // ← streak reset here too

        onWrongAnswer?.Invoke();
        RefreshPowerButtons();

        if (gameManager == null || !gameManager.IsGameOver)
            StartCoroutine(ShowNextQuestionAfterDelay(nextQuestionDelay));
    }

    // =========================================================================
    // QUESTION FLOW
    // =========================================================================

    public void ShowNextQuestion()
    {
        RefreshQuestions(rebuildOrder: false);

        if (_questions == null || _questions.Count == 0)
        {
            SetQuestionPromptFromItem(null);
            SetOptionTexts("-", "-", "-", "No data from DictionaryManager");
            return;
        }

        _waitingForNextQuestion = false;
        _pointAwardedForCurrentQuestion = false;
        ResetEliminatedOptions();
        HideAllTicks();
        ShowAllOptionTargets();

        _currentQuestionIndex++;
        if (_currentQuestionIndex >= _questionOrder.Length)
        {
            BuildQuestionOrder();
            _currentQuestionIndex++;
        }

        VocabularyMcqItem item = _questions[_questionOrder[_currentQuestionIndex]];
        VocabularyMcqDataAdapter.RerollOptions(item);

        string option0 = GetOption(item, 0);
        string option1 = GetOption(item, 1);
        string option2 = GetOption(item, 2);

        SetQuestionPromptFromItem(item);
        SetOptionTexts(option0, option1, option2, string.Empty);
        RefreshPowerButtons();
    }

    private void IncreaseOptionMoverSpeedAfterCorrectShot()
    {
        float inc = Mathf.Max(0f, optionSpeedIncrementPerCorrectHit);
        if (inc <= 0f)
            return;

        if (_optionMovers != null)
        {
            for (int i = 0; i < _optionMovers.Length; i++)
            {
                if (_optionMovers[i] != null)
                    _optionMovers[i].IncreaseSpeed(inc);
            }

            return;
        }

        foreach (McqOptionMover mover in FindObjectsOfType<McqOptionMover>())
        {
            if (mover != null)
                mover.IncreaseSpeed(inc);
        }
    }

    public void RestartQuiz()
    {
        BuildQuestionOrder();
        _waitingForNextQuestion = false;
        ResetEliminatedOptions();
        HideAllTicks();
        ResetOptionMoverSpeedForNewGame();
        ShowAllOptionTargets();
        ResetSessionStats();
        ShowNextQuestion();
    }

    /// <summary>Resets option fall speed when a new game session starts (not between questions).</summary>
    public void ResetOptionMoverSpeedForNewGame()
    {
        if (_optionMovers != null)
        {
            for (int i = 0; i < _optionMovers.Length; i++)
            {
                if (_optionMovers[i] != null)
                    _optionMovers[i].ResetSpeedForNewGame();
            }

            return;
        }

        foreach (McqOptionMover mover in FindObjectsOfType<McqOptionMover>())
        {
            if (mover != null)
                mover.ResetSpeedForNewGame();
        }
    }

    // =========================================================================
    // WIN SEQUENCE
    // =========================================================================

    private IEnumerator PlayCorrectHitWinSequence(int correctOptionIndex, VocabularyMcqItem item)
    {
        _waitingForNextQuestion = true;
        RefreshPowerButtons();

        Image spriteImage = GetSpriteByIndex(correctOptionIndex);
        if (spriteImage != null && correctSprite != null)
            spriteImage.sprite = correctSprite;

        yield return new WaitForSeconds(WrongOptionDestroyDelay);

        GameObject correctTarget = GetTargetByIndex(correctOptionIndex);
        bool awarded = AwardPointForCurrentWord(item);
        if (awarded)
        {
            AddSessionXp(xpRewardPerCorrect);
            if (SpaceShooterGameManager.Instance != null && correctTarget != null)
            {
                SpaceShooterGameManager.Instance.PlayCoinRewardAtTarget(
                    correctTarget,
                    coinRewardPerCorrect,
                    OnCoinRewardTick);
            }
        }

        SetTargetVisible(correctTarget, false);
        PlayHappyParticleAtCorrectOption(correctOptionIndex);

        if (awarded)
        {
            _correctMcqsSinceLastUnlock++;
            if (_correctMcqsSinceLastUnlock >= 2)
            {
               // UnlockNextLockedWord(item.word);
                _correctMcqsSinceLastUnlock = 0;
            }
        }

        Debug.Log("Game Win");

        if (AudioManager.Instance != null) AudioManager.Instance.PlayWinSound();

        AchievementManager.RecordQuizAnswer(true);
        DetectNewAchievementsUnlockedThisSession();
        ChallengeManager.RecordQuestionResult(true, true);
        RecordAccuracyAttempt(true);
        UpdateStreakStats(true);
        RecordWordLearned();
        ProgressionRewardManager.AddProgressXp(10);
        RecordCorrectShot();
        AssignSprite(item.correctOptionIndex);
        if (resultText != null) resultText.text = "Game Win";

        onCorrectAnswer?.Invoke();
        StartCoroutine(PlayWinSequenceAndShowNextQuestion(correctOptionIndex, correctAlreadyResolvedVisually: true, awardCoins: awarded));
    }

    private IEnumerator PlayWinSequenceAndShowNextQuestion(
        int correctOptionIndex,
        bool correctAlreadyResolvedVisually = false,
        bool awardCoins = false)
    {
        _waitingForNextQuestion = true;
        RefreshPowerButtons();

        if (!correctAlreadyResolvedVisually)
        {
            yield return new WaitForSeconds(winPauseDelay);

            SetTargetVisible(GetTargetByIndex(correctOptionIndex), false);
            PlayHappyParticleAtCorrectOption(correctOptionIndex);
        }

        yield return WaitForHappyParticleComplete();
        yield return WaitForCoinRewardComplete(awardCoins, correctOptionIndex);

        if (ShouldPlayStreakCelebration())
            yield return PlayStreakCelebrationSequence();

        if (TryGetCurrentItem(out VocabularyMcqItem itemForResult))
            yield return ResultPanelBriefRoutine(true, itemForResult, resultPanelWinDisplaySeconds);

        ShowNextQuestion();
    }

    private IEnumerator WaitForCoinRewardComplete(bool awardCoins, int correctOptionIndex)
    {
        if (!awardCoins)
            yield break;

        SpaceShooterGameManager gameManager = SpaceShooterGameManager.Instance;
        if (gameManager != null)
        {
            while (gameManager.IsCoinRewardRunning)
                yield return null;
            yield break;
        }

        AddSessionCoins(coinRewardPerCorrect);
    }

    private IEnumerator ShowNextQuestionAfterDelay(float delay)
    {
        _waitingForNextQuestion = true;
        RefreshPowerButtons();
        yield return new WaitForSeconds(delay);
        ShowNextQuestion();
    }

    // =========================================================================
    // WRONG OPTION VISUAL
    // =========================================================================

    private IEnumerator ShowWrongThenDestroyOption(int optionIndex)
    {
        Image spriteImage = GetSpriteByIndex(optionIndex);
        if (spriteImage != null && wrongSprite != null)
            spriteImage.sprite = wrongSprite;

        yield return new WaitForSeconds(WrongOptionDestroyDelay);
        SetTargetVisible(GetTargetByIndex(optionIndex), false);
        PlaySadParticleAtOption(optionIndex);
    }

    /// <summary>Missile hit wrong bubble: show <see cref="wrongSprite"/> briefly, then restore <see cref="defaultSprite"/>.</summary>
    private IEnumerator FlashWrongOptionSpriteMissileHit(int optionIndex)
    {
        Image spriteImage = GetSpriteByIndex(optionIndex);
        if (spriteImage == null || wrongSprite == null)
            yield break;

        spriteImage.sprite = wrongSprite;
        yield return new WaitForSeconds(WrongHitSpriteFlashDuration);

        if (spriteImage != null && defaultSprite != null)
            spriteImage.sprite = defaultSprite;
    }

    // =========================================================================
    // POWER BUTTONS
    // =========================================================================

    private void SetupPowerButtons()
    {
        if (skipQuestionPowerButton != null)
        {
            skipQuestionPowerButton.onClick.RemoveAllListeners();
            skipQuestionPowerButton.onClick.AddListener(UseSkipQuestionPower);
        }

        if (destroyWrongOptionPowerButton != null)
        {
            destroyWrongOptionPowerButton.onClick.RemoveAllListeners();
            destroyWrongOptionPowerButton.onClick.AddListener(UseDestroyWrongOptionPower);
        }
    }

    public void UseSkipQuestionPower()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        if (_waitingForNextQuestion) return;

        if (!TrySpendCoins(powerCostCoins))
        {
            if (resultText != null) resultText.text = $"Need {powerCostCoins} coins";
            RefreshPowerButtons();
            return;
        }

        AchievementManager.RecordPowerUsed();
        DetectNewAchievementsUnlockedThisSession();
        IncrementPowerupsUsed();
        if (resultText != null) resultText.text = "Question skipped";
        StartCoroutine(ShowNextQuestionAfterDelay(0.15f));
    }

    public void UseDestroyWrongOptionPower()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayButtonClick();
        if (_waitingForNextQuestion) return;
        if (!TryGetCurrentItem(out VocabularyMcqItem item)) return;

        List<int> availableWrongOptions = new List<int>();
        for (int i = 0; i < _eliminatedOptions.Length; i++)
        {
            if (i == item.correctOptionIndex || _eliminatedOptions[i]) continue;
            availableWrongOptions.Add(i);
        }

        if (availableWrongOptions.Count == 0)
        {
            if (resultText != null) resultText.text = "No wrong option left";
            RefreshPowerButtons();
            return;
        }

        if (!TrySpendCoins(powerCostCoins))
        {
            if (resultText != null) resultText.text = $"Need {powerCostCoins} coins";
            RefreshPowerButtons();
            return;
        }

        int optionToRemove = availableWrongOptions[UnityEngine.Random.Range(0, availableWrongOptions.Count)];
        _eliminatedOptions[optionToRemove] = true;
        SetTargetVisible(GetTargetByIndex(optionToRemove), false);
        AchievementManager.RecordPowerUsed();
        DetectNewAchievementsUnlockedThisSession();
        IncrementPowerupsUsed();
        if (resultText != null) resultText.text = "Removed 1 wrong option";
        RefreshPowerButtons();
    }

    private void RefreshPowerButtons()
    {
        int coins = PlayerPrefs.GetInt(TotalXpPrefsKey, 0);
        bool canSpend = !_waitingForNextQuestion && coins >= powerCostCoins;

        if (skipQuestionPowerButton != null)
            skipQuestionPowerButton.interactable = canSpend;

        if (destroyWrongOptionPowerButton != null)
        {
            bool hasRemovableWrong = false;
            if (TryGetCurrentItem(out VocabularyMcqItem item))
            {
                for (int i = 0; i < _eliminatedOptions.Length; i++)
                {
                    if (i != item.correctOptionIndex && !_eliminatedOptions[i])
                    {
                        hasRemovableWrong = true;
                        break;
                    }
                }
            }

            destroyWrongOptionPowerButton.interactable = canSpend && hasRemovableWrong;
        }
    }

    // =========================================================================
    // COINS / XP
    // =========================================================================

    private bool TrySpendCoins(int amount)
    {
        if (amount <= 0) return true;
        int coins = PlayerPrefs.GetInt(TotalXpPrefsKey, 0);
        if (coins < amount) return false;
        PlayerPrefs.SetInt(TotalXpPrefsKey, coins - amount);
        PlayerPrefs.Save();
        return true;
    }

    private void AddXpForCorrectAnswer()
    {
        if (xpRewardPerCorrect <= 0) return;
        int coins = PlayerPrefs.GetInt(TotalXpPrefsKey, 0);
        PlayerPrefs.SetInt(TotalXpPrefsKey, coins + xpRewardPerCorrect);
        PlayerPrefs.Save();
        ProgressionRewardManager.AddProgressXp(xpRewardPerCorrect);
    }

    // =========================================================================
    // QUESTION HELPERS
    // =========================================================================

    private void BuildQuestionOrder()
    {
        int count = _questions != null ? _questions.Count : 0;
        _questionOrder = new int[count];
        for (int i = 0; i < count; i++) _questionOrder[i] = i;

        if (randomOrder)
        {
            System.Random rng = new System.Random(unchecked((int)DateTime.UtcNow.Ticks));
            for (int i = 0; i < count; i++)
            {
                int j = rng.Next(i, count);
                (_questionOrder[i], _questionOrder[j]) = (_questionOrder[j], _questionOrder[i]);
            }
        }

        _currentQuestionIndex = -1;
    }

    private void RefreshQuestions(bool rebuildOrder)
    {
        if (loadFromDictionaryManager)
            _questions = VocabularyMcqDataAdapter.LoadFromDictionaryManager();
        else if (_questions == null)
            _questions = new List<VocabularyMcqItem>();

        if (_questions == null || _questions.Count == 0)
        {
            Debug.LogWarning("VocabularyMcqGame: No MCQ questions available from DictionaryManager.");
            return;
        }

        if (rebuildOrder || _questionOrder == null || _questionOrder.Length != _questions.Count)
            BuildQuestionOrder();
    }

    private bool TryGetCurrentItem(out VocabularyMcqItem item)
    {
        item = null;
        if (_questions == null || _questionOrder == null || _questionOrder.Length == 0) return false;
        if (_currentQuestionIndex < 0 || _currentQuestionIndex >= _questionOrder.Length) return false;
        int listIndex = _questionOrder[_currentQuestionIndex];
        if (listIndex < 0 || listIndex >= _questions.Count) return false;
        item = _questions[listIndex];
        return item != null;
    }

    private static string GetOption(VocabularyMcqItem item, int optionIndex)
    {
        if (item == null || item.options == null || optionIndex < 0 || optionIndex >= item.options.Length) return "-";
        return string.IsNullOrWhiteSpace(item.options[optionIndex]) ? "-" : item.options[optionIndex];
    }

    // =========================================================================
    // UI HELPERS
    // =========================================================================

    /// <summary>Show Wrong! + description for <paramref name="seconds"/> (used from game over flow).</summary>
    public IEnumerator GameOverResultPanelRoutine()
    {
        TryGetCurrentItem(out VocabularyMcqItem item);
        yield return ResultPanelBriefRoutine(false, item, resultPanelGameOverDisplaySeconds);
    }

    /// <summary>Counts session stats from 0 to final values when the game over panel opens.</summary>
    public IEnumerator AnimateGameOverStatsRoutine()
    {
        int targetStreak = _highestStreak;
        int targetWords = _wordsLearned;
        float targetAccuracy = GetSessionAccuracyPercent();
        int targetXp = _sessionXp;
        int targetCoins = _sessionCoins;

        if (wordsLearnedText == null && accuracyText == null && streakText == null && XpText == null && coinsText == null)
            yield break;

        SetGameOverStatsDisplay(0, 0, 0f, 0, 0);

        float duration = Mathf.Max(0.1f, gameOverStatsCountDuration);
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = SmoothStep01(elapsed / duration);
            SetGameOverStatsDisplay(
                Mathf.RoundToInt(Mathf.Lerp(0, targetStreak, t)),
                Mathf.RoundToInt(Mathf.Lerp(0, targetWords, t)),
                Mathf.Lerp(0f, targetAccuracy, t),
                Mathf.RoundToInt(Mathf.Lerp(0, targetXp, t)),
                Mathf.RoundToInt(Mathf.Lerp(0, targetCoins, t)));
            yield return null;
        }

        SetGameOverStatsDisplay(targetStreak, targetWords, targetAccuracy, targetXp, targetCoins);
    }

    private static float SmoothStep01(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private void SetGameOverStatsDisplay(int streak, int words, float accuracyPct, int xp, int coins)
    {
        if (streakText != null)
            streakText.text = streak.ToString();
        if (wordsLearnedText != null)
            wordsLearnedText.text = words.ToString();
        if (accuracyText != null)
            accuracyText.text = $"{Mathf.RoundToInt(accuracyPct)}%";
        if (XpText != null)
            XpText.text = xp.ToString();
        if (coinsText != null)
            coinsText.text = coins.ToString();
    }

    private IEnumerator ResultPanelBriefRoutine(bool isWin, VocabularyMcqItem item, float seconds)
    {
        if (resultPanel == null)
            yield break;

        ApplyResultPanel(isWin, item);
        resultPanel.SetActive(true);

        if (isWin && AudioManager.Instance != null)
            AudioManager.Instance.PlayCorrectPanelSound();

        float wait = Mathf.Max(0f, seconds);
        if (wait > 0f)
            yield return new WaitForSecondsRealtime(wait);

        if (resultPanelSlideOutTween != null)
            yield return resultPanelSlideOutTween.SlideOutThenDeactivate(resultPanel);
        else
            resultPanel.SetActive(false);
    }

    private void ApplyResultPanel(bool isWin, VocabularyMcqItem item)
    {
        if (resultPanelHeadlineText != null)
        {
            resultPanelHeadlineText.text = isWin ? "Correct!" : "Wrong!";
            resultPanelHeadlineText.color = isWin ? resultHeadlineCorrectColor : resultHeadlineWrongColor;
        }

        if (resultPanelDescriptionText != null)
            resultPanelDescriptionText.text = BuildResultDescriptionRichText(item);
    }

    private static string BuildResultDescriptionRichText(VocabularyMcqItem item)
    {
        if (item == null)
            return "Keep practicing!";

        string kindLabel = item.lastQuestionIsAntonym ? "Antonym" : "Synonym";
        string word = TmpEscapeForRichText(string.IsNullOrWhiteSpace(item.word) ? "—" : item.word);

        string answer = TmpEscapeForRichText(GetOption(item, item.correctOptionIndex));

        // Prominent colors: kind / word / answer
        return $"{kindLabel} of <color=#0CC000>\"{word}\"</color> is <color=#4FC3F7>\"{answer}\"</color>.";
    }

    private static string TmpEscapeForRichText(string raw)
    {
        if (string.IsNullOrEmpty(raw))
            return string.Empty;
        return raw.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private void SetQuestionPromptFromItem(VocabularyMcqItem item)
    {
        if (questionSentenceText == null)
        {
            _promptSentenceFieldVisible = false;
            _promptWordFieldVisible = true;
            if (wordText != null)
            {
                if (item == null)
                    wordText.text = "No Questions";
                else
                {
                    string prompt = string.IsNullOrWhiteSpace(item.questionText) ? item.word : item.questionText;
                    wordText.text = prompt;
                }
            }

            return;
        }

        if (item == null)
        {
            _promptSentenceFieldVisible = true;
            _promptWordFieldVisible = false;
            questionSentenceText.text = "No Questions";
            if (wordText != null)
                wordText.text = string.Empty;
            SyncPromptTextFieldsGameObjectActive();
            return;
        }

        bool useSplitLayout = !string.IsNullOrWhiteSpace(item.word) && !string.IsNullOrWhiteSpace(item.questionText)
            && (item.questionText.IndexOf("Which option is an antonym of", StringComparison.OrdinalIgnoreCase) >= 0
                || item.questionText.IndexOf("Which option is a synonym of", StringComparison.OrdinalIgnoreCase) >= 0);

        string w = TmpEscapeForRichText(item.word ?? string.Empty);

        if (!useSplitLayout)
        {
            _promptSentenceFieldVisible = false;
            _promptWordFieldVisible = true;
            if (wordText != null)
                wordText.text = string.IsNullOrWhiteSpace(item.questionText) ? item.word : item.questionText;
            SyncPromptTextFieldsGameObjectActive();
            return;
        }

        _promptSentenceFieldVisible = true;
        _promptWordFieldVisible = false;
        if (wordText != null)
            wordText.text = string.Empty;

        if (item.lastQuestionIsAntonym)
        {
            questionSentenceText.text =
                $"Which option is an antonym of <color=#0CC000>\"{w}\"</color> ?";
        }
        else
        {
            questionSentenceText.text =
                $"Which option is a synonym of \"<color=#0CC000>{w}</color>\" ?";
        }

        SyncPromptTextFieldsGameObjectActive();
    }

    private void SyncPromptTextFieldsGameObjectActive()
    {
        if (_forceHideGameplayObjects)
            return;
        if (questionSentenceText != null)
            questionSentenceText.gameObject.SetActive(_promptSentenceFieldVisible);
        if (wordText != null)
            wordText.gameObject.SetActive(questionSentenceText == null || _promptWordFieldVisible);
    }

    private void SetOptionTexts(string option0, string option1, string option2, string result)
    {
        if (option1Text != null) option1Text.text = option0;
        if (option2Text != null) option2Text.text = option1;
        if (option3Text != null) option3Text.text = option2;
        if (resultText != null) resultText.text = result;
    }

    private void SetupAnswerTargets()
    {
        _optionMovers = new McqOptionMover[3];
        SetupSingleTarget(option1Target, 0);
        SetupSingleTarget(option2Target, 1);
        SetupSingleTarget(option3Target, 2);
    }

    private void SetupSingleTarget(GameObject target, int optionIndex)
    {
        if (target == null) return;

        McqAnswerTarget answerTarget = target.GetComponent<McqAnswerTarget>();
        if (answerTarget != null)
            answerTarget.Configure(this, optionIndex);
        else
            Debug.LogWarning($"VocabularyMcqGame: Missing McqAnswerTarget on {target.name}.");

        McqOptionMover optionMover = target.GetComponent<McqOptionMover>();
        if (optionMover != null)
        {
            optionMover.Configure(this);
            _optionMovers[optionIndex] = optionMover;
        }
        else
        {
            Debug.LogWarning($"VocabularyMcqGame: Missing McqOptionMover on {target.name}.");
            _optionMovers[optionIndex] = null;
        }
    }

    private void ShowAllOptionTargets()
    {
        if (_forceHideGameplayObjects)
        {
            SetTargetVisible(option1Target, false);
            SetTargetVisible(option2Target, false);
            SetTargetVisible(option3Target, false);
            return;
        }

        SetTargetVisible(option1Target, true);
        SetTargetVisible(option2Target, true);
        SetTargetVisible(option3Target, true);
        ResetOptionMoverPositions();
    }

    private static void SetTargetVisible(GameObject target, bool isVisible)
    {
        if (target != null) target.SetActive(isVisible);
    }

    public void SetGameplayObjectsVisible(bool isVisible)
    {
        _forceHideGameplayObjects = !isVisible;

        if (wordText != null)
            wordText.gameObject.SetActive(isVisible && (questionSentenceText == null || _promptWordFieldVisible));

        if (questionSentenceText != null)
            questionSentenceText.gameObject.SetActive(isVisible && _promptSentenceFieldVisible);

        if (_forceHideGameplayObjects)
        {
            SetTargetVisible(option1Target, false);
            SetTargetVisible(option2Target, false);
            SetTargetVisible(option3Target, false);
            return;
        }

        ShowAllOptionTargets();
    }

    private void HideAllTicks()
    {
        HideSprite(option1Sprite);
        HideSprite(option2Sprite);
        HideSprite(option3Sprite);
    }

    private void AssignSprite(int optionIndex)
    {
        HideAllTicks();
        switch (optionIndex)
        {
            case 0: ShowCorrectSprite(option1Sprite); break;
            case 1: ShowCorrectSprite(option2Sprite); break;
            case 2: ShowCorrectSprite(option3Sprite); break;
        }
    }

    private void ShowCorrectSprite(Image spriteObject)
    {
        if (spriteObject == null) return;
        spriteObject.sprite = correctSprite;
    }

    private void HideSprite(Image spriteObject)
    {
        if (spriteObject != null) spriteObject.sprite = defaultSprite;
    }

    private Image GetSpriteByIndex(int optionIndex)
    {
        switch (optionIndex)
        {
            case 0: return option1Sprite;
            case 1: return option2Sprite;
            case 2: return option3Sprite;
            default: return null;
        }
    }

    private GameObject GetTargetByIndex(int optionIndex)
    {
        switch (optionIndex)
        {
            case 0: return option1Target;
            case 1: return option2Target;
            case 2: return option3Target;
            default: return null;
        }
    }

    private void ResetEliminatedOptions()
    {
        for (int i = 0; i < _eliminatedOptions.Length; i++)
            _eliminatedOptions[i] = false;
    }

    private void ResetOptionMoverPositions()
    {
        if (_optionMovers == null) return;
        for (int i = 0; i < _optionMovers.Length; i++)
        {
            if (_optionMovers[i] != null) _optionMovers[i].ResetToStart();
        }
    }

    // =========================================================================
    // WORD POINTS & UNLOCK
    // =========================================================================

    private bool AwardPointForCurrentWord(VocabularyMcqItem item)
    {
        if (_pointAwardedForCurrentQuestion || item == null || string.IsNullOrWhiteSpace(item.word))
            return false;

        bool reachedMastered = WordPointsManager.AddPointToWord(item.word);
        _pointAwardedForCurrentQuestion = true;

        if (reachedMastered)
            Debug.Log($"VocabularyMcqGame: Word '{item.word}' reached Mastered (4 points).");

        return true;
    }

    //private void UnlockNextLockedWord(string currentWord)
    //{
    //    if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded) return;

    //    List<WordData> words = DictionaryManager.Instance.GetAllWords();
    //    if (words == null || words.Count == 0) return;

    //    int currentIndex = words.FindIndex(w => w != null &&
    //        string.Equals(w.word, currentWord, StringComparison.OrdinalIgnoreCase));

    //    int indexToUnlock = -1;

    //    if (currentIndex >= 0)
    //    {
    //        for (int i = currentIndex + 1; i < words.Count; i++)
    //        {
    //            if (IsWordLocked(words[i])) { indexToUnlock = i; break; }
    //        }
    //    }

    //    if (indexToUnlock < 0)
    //    {
    //        for (int i = 0; i < words.Count; i++)
    //        {
    //            if (IsWordLocked(words[i])) { indexToUnlock = i; break; }
    //        }
    //    }

    //    if (indexToUnlock < 0) return;

    //    string wordToUnlock = words[indexToUnlock].word;
    //    PlayerPrefs.SetInt(WordStatePrefsPrefix + wordToUnlock, UnlockedStateValue);
    //    PlayerPrefs.Save();
    //    AchievementManager.RefreshMilestoneAchievementsFromWordStates();
    //    ChallengeManager.RefreshWordStateChallenges();
    //    Debug.Log($"VocabularyMcqGame: Unlocked next word '{wordToUnlock}' after winning.");
    //}

    private static bool IsWordLocked(WordData word)
    {
        if (word == null || string.IsNullOrWhiteSpace(word.word)) return false;
        return PlayerPrefs.GetInt(WordStatePrefsPrefix + word.word, LockedStateValue) == LockedStateValue;
    }

    private void AddSessionXp(int amount)
    {
        if (amount <= 0) return;
        _sessionXp += amount;
        UpdateRewardTexts();
    }

    private void AddSessionCoins(int amount)
    {
        if (amount <= 0) return;
        _sessionCoins += amount;
        
        UpdateRewardTexts();
    }

    private void UpdateRewardTexts()
    {
        if (XpText != null)
            XpText.text = _sessionXp.ToString();
        if (coinsText != null)
            coinsText.text = _sessionCoins.ToString();

        //if (unlockAchievementsText != null)
        //    unlockAchievementsText.text = BuildUnlockedAchievementText();
    }

    //private int CalculateCoinsFromSessionXp(int sessionXp)
    //{
    //    if (sessionXp <= 0 || xpCoinConversionDatabase == null || xpCoinConversionDatabase.tiers == null || xpCoinConversionDatabase.tiers.Count == 0)
    //        return 0;

    //    int coins = 0;
    //    int remainingXp = sessionXp;
    //    int tierIndex = 0;

    //    while (remainingXp > 0)
    //    {
    //        int safeTierIndex = Mathf.Clamp(tierIndex, 0, xpCoinConversionDatabase.tiers.Count - 1);
    //        ProgressionTier tier = xpCoinConversionDatabase.tiers[safeTierIndex];
    //        if (tier == null) break;

    //        int requiredXp = Mathf.Max(1, tier.requiredProgressXp);
    //        if (remainingXp < requiredXp) break;

    //        remainingXp -= requiredXp;
    //        coins += Mathf.Max(0, tier.rewardCoins);
    //        tierIndex++;
    //    }

    //    return coins;
    //}

    private void CacheCurrentCompletedAchievements()
    {
        _knownCompletedAchievementIds.Clear();
        IReadOnlyList<AchievementDefinitionSO> missions = AchievementManager.OrderedMissions;
        for (int i = 0; i < missions.Count; i++)
        {
            AchievementDefinitionSO mission = missions[i];
            if (mission == null || string.IsNullOrWhiteSpace(mission.achievementId)) continue;
            if (AchievementManager.IsMissionCompleted(mission))
                _knownCompletedAchievementIds.Add(mission.achievementId);
        }
    }

    private void DetectNewAchievementsUnlockedThisSession()
    {
        IReadOnlyList<AchievementDefinitionSO> missions = AchievementManager.OrderedMissions;
        for (int i = 0; i < missions.Count; i++)
        {
            AchievementDefinitionSO mission = missions[i];
            if (mission == null || string.IsNullOrWhiteSpace(mission.achievementId)) continue;

            bool nowCompleted = AchievementManager.IsMissionCompleted(mission);
            bool wasCompleted = _knownCompletedAchievementIds.Contains(mission.achievementId);
            if (!wasCompleted && nowCompleted)
            {
                _knownCompletedAchievementIds.Add(mission.achievementId);
                _sessionUnlockedAchievementNumbers.Add(i + 1);
            }
        }

        UpdateRewardTexts();
    }

    private string BuildUnlockedAchievementText()
    {
        return _sessionUnlockedAchievementNumbers.Count.ToString();
    }

    // =========================================================================
    // LEGACY PLAYERPREF STATS (kept for external systems)
    // =========================================================================

    private void RecordAccuracyAttempt(bool isCorrect)
    {
        float total = PlayerPrefs.GetFloat(TotalQuestionsPrefsKey, 0f) + 1f;
        float correct = PlayerPrefs.GetFloat(CorrectAnswersPrefsKey, 0f) + (isCorrect ? 1f : 0f);
        PlayerPrefs.SetFloat(TotalQuestionsPrefsKey, total);
        PlayerPrefs.SetFloat(CorrectAnswersPrefsKey, correct);
        PlayerPrefs.Save();
        AccuracyTracker.RefreshAndNotify();
    }

    private void UpdateStreakStats(bool isCorrect)
    {
        int current = isCorrect ? PlayerPrefs.GetInt(Stats_CurrentCorrectStreakPrefsKey, 0) + 1 : 0;
        PlayerPrefs.SetInt(Stats_CurrentCorrectStreakPrefsKey, current);
        int best = PlayerPrefs.GetInt(BestCorrectStreakPrefsKey, 0);
        if (current > best) PlayerPrefs.SetInt(BestCorrectStreakPrefsKey, current);
        PlayerPrefs.Save();
        Debug.Log($"VocabularyMcqGame: Streak={current}, Best={Math.Max(current, best)}");
    }

    private void IncrementPowerupsUsed()
    {
        PlayerPrefs.SetInt(PowerupsUsedPrefsKey, PlayerPrefs.GetInt(PowerupsUsedPrefsKey, 0) + 1);
        PlayerPrefs.Save();
    }

    // =========================================================================
    // PARTICLES
    // =========================================================================

    private IEnumerator WaitForHappyParticleComplete()
    {
        float wait = _happyParticleCompleteTime - Time.time;
        if (wait > 0f)
            yield return new WaitForSeconds(wait);
    }

    private TMP_Text FindStreakCountText()
    {
        if (streakCelebrationRoot == null)
            return null;

        TMP_Text[] labels = streakCelebrationRoot.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] != null && labels[i].gameObject.name == "StreakCount")
                return labels[i];
        }

        return labels.Length > 0 ? labels[labels.Length - 1] : null;
    }

    private bool ShouldPlayStreakCelebration()
    {
        return _currentStreak >= StreakPopupMin;
    }

    /// <summary>After win particles + coin breath; before the result panel.</summary>
    private IEnumerator PlayStreakCelebrationSequence()
    {
        if (streakCelebrationRoot == null)
            yield break;

        if (streakCountText == null)
            streakCountText = FindStreakCountText();

        if (streakCountText != null)
            streakCountText.text = _currentStreak + "x";

        Transform popup = streakCelebrationRoot.transform;
        streakCelebrationRoot.SetActive(true);
        popup.localScale = Vector3.zero;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayStreakSound();

        yield return ScaleStreakPopup(popup, Vector3.zero, _streakPopupScale, StreakPopInDuration, popIn: true);

        float hold = Mathf.Max(0f, streakCelebrationDuration);
        if (hold > 0f)
            yield return new WaitForSeconds(hold);

        yield return ScaleStreakPopup(popup, _streakPopupScale, Vector3.zero, StreakPopOutDuration, popIn: false);

        popup.localScale = _streakPopupScale;
        streakCelebrationRoot.SetActive(false);
    }

    private static IEnumerator ScaleStreakPopup(Transform popup, Vector3 from, Vector3 to, float duration, bool popIn)
    {
        if (duration <= 0f)
        {
            popup.localScale = to;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = popIn ? EaseOutBack(t) : t * t;
            popup.localScale = Vector3.LerpUnclamped(from, to, eased);
            yield return null;
        }

        popup.localScale = to;
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }

    private void OnCoinRewardTick()
    {
        _sessionCoins++;
        UpdateRewardTexts();
    }

    private void PlayHappyParticleAtCorrectOption(int optionIndex)
    {
        _happyParticleCompleteTime = Time.time;

        if (happyParticlePrefab == null) return;
        GameObject correctTarget = GetTargetByIndex(optionIndex);
        if (correctTarget == null) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayParticlesSound();

        Vector3 spawnPosition = correctTarget.transform.position;
        spawnPosition.z = 80f;
        GameObject effect = Instantiate(happyParticlePrefab, spawnPosition, Quaternion.identity);
        if (happyParticleDestroyTime > 0f)
        {
            Destroy(effect, happyParticleDestroyTime);
            _happyParticleCompleteTime = Time.time + happyParticleDestroyTime;
        }
    }

    private void PlaySadParticleAtOption(int optionIndex)
    {
        if (sadParticlePrefab == null) return;
        GameObject target = GetTargetByIndex(optionIndex);
        if (target == null) return;

        PlaySadParticleAtWorldPosition(target.transform.position);
    }

    private void PlaySadParticleAtWorldPosition(Vector3 worldPosition)
    {
        if (sadParticlePrefab == null) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayParticlesSound();

        Vector3 spawnPosition = worldPosition;
        spawnPosition.z = 80f;
        GameObject effect = Instantiate(sadParticlePrefab, spawnPosition, Quaternion.identity);
        if (sadParticleDestroyTime > 0f) Destroy(effect, sadParticleDestroyTime);
    }
}