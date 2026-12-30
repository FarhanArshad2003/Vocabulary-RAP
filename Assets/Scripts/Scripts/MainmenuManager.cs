using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Vocabulary;
using System.Collections;
using System.Collections.Generic;

public class MainmenuManager : MonoBehaviour
{
    private const string PlayerNameKey = "John";
    private const string CorrectAnswersPrefsKey = "correctAnswers";
    private const string TotalQuestionsPrefsKey = "totalQuestions";
    private const string BestCorrectStreakPrefsKey = "BestCorrectStreak";
    private const string PowerupsUsedPrefsKey = "PowerupsUsed";
    private const string WordStatePrefsPrefix = "WordState_";
    private const int LockedWordStateValue = 0;
    private const int UnlockedWordStateValue = 2;
    private const int MasteredWordStateValue = 3;

    [System.Serializable]
    public class AchievementMissionUI
    {
        public Toggle missionToggle;
        public Button rewardButton;
        public Sprite claimedSprite;
        public Slider progressSlider;
        public TextMeshProUGUI progressText;
        public Image progressFillImage;
        public Sprite progressFillDefaultSprite;
        public Sprite progressFillCompletedSprite;
        public Image coinImage;
        public Sprite coinDullSprite;
        public Sprite coinActiveSprite;
        public TextMeshProUGUI rewardText;
        public int rewardCoins;
    }

    [System.Serializable]
    public class ChallengeMissionUI
    {
        public TextMeshProUGUI descriptionText;
        
        public Image tickImage;
        public Sprite tickDullSprite;
        public Sprite tickCompletedSprite;
        public Slider progressSlider;
        public TextMeshProUGUI progressText;
        public Image progressFillImage;
        public Sprite progressFillDefaultSprite;
        public Sprite progressFillCompletedSprite;
        public Image coinImage;
        public Sprite coinDullSprite;
        public Sprite coinActiveSprite;
        public Button rewardButton;
        public Sprite unclaimedButton;
        public Sprite claimButton;
        public Sprite claimedButton;
        public TextMeshProUGUI rewardText;
        public int rewardCoinsOverride = 0;
    }

    [Header("Scene Navigation")]
    [SerializeField] private string gameplaySceneName = "New_Gameplay";

    public List<GameObject> wordList = new List<GameObject>();
    public GameObject wordLabHolder;
    public GameObject wordLabPanal;
    public GameObject AchievementPanel;
    public GameObject challengesPanel;
    public GameObject progressionPanel;
    public GameObject streakPanel;
    public GameObject HowtoplayPanel;
    public GameObject wordLabMsg;
    public GameObject settingPanel;
    public GameObject statsPanel;
    public ScrollRect scrollRect;
    public GameObject wordNotFoundMsg;
    

    [Header("Player XP")]
    [SerializeField]
    public TextMeshProUGUI playerXp;
    //public TextMeshProUGUI accuracyTextForQuiz;
    public float accuracy = 0f;
    public float totalQuestions = 0f;
    public float correctAnswers = 0f;

    [Header("Coins")]
    public TextMeshProUGUI coinText;
    //public TextMeshProUGUI PlayerXpForQuiz;
    public Color highlightColor = Color.yellow;

    [Header("Stats Panel Text")]
    [SerializeField] private TextMeshProUGUI totalQuestionsAnsweredText;
    [SerializeField] private TextMeshProUGUI correctAnswersText;
    [SerializeField] private TextMeshProUGUI wrongAnswersText;
    [SerializeField] private TextMeshProUGUI accuracyText;
    [SerializeField] private TextMeshProUGUI bestCorrectStreakText;
    [SerializeField] private TextMeshProUGUI wordsUnlockedText;
    [SerializeField] private TextMeshProUGUI wordsMasteredText;
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private TMP_Text profileNameText;
    [SerializeField] private Button saveButton;
    [SerializeField] private Button editButton;

    [Header("Achievements")]
    [SerializeField] private AchievementDatabaseSO achievementDatabase;
    [SerializeField] private List<AchievementMissionUI> achievementMissions = new List<AchievementMissionUI>();
    [Header("Challenges")]
    [SerializeField] private ChallengeDatabaseSO challengeDatabase;
    [SerializeField] private List<ChallengeMissionUI> dailyChallengeMissions = new List<ChallengeMissionUI>();
    [SerializeField] private List<ChallengeMissionUI> weeklyChallengeMissions = new List<ChallengeMissionUI>();
    private readonly List<ChallengeDefinitionSO> _visibleDailyChallenges = new List<ChallengeDefinitionSO>();
    private readonly List<ChallengeDefinitionSO> _visibleWeeklyChallenges = new List<ChallengeDefinitionSO>();

    [Header("Progression Reward")]
    [SerializeField] private ProgressionRewardDatabaseSO progressionRewardDatabase;
    [SerializeField] private Slider progressionBar;
    [SerializeField] private TextMeshProUGUI progressionValueText;
    [SerializeField] private TextMeshProUGUI progressionNeedText;
    [SerializeField] private TextMeshProUGUI progressionRewardText;
    [SerializeField] private Button progressionClaimButton;
    [SerializeField] private TextMeshProUGUI coinTotal;
    [SerializeField] private TextMeshProUGUI XpTotal;


    [Header("Locked Word Highlight Sprites")]
    public Sprite lockedHighlightSprite;  // Sprite to show when highlighting locked word
    public Sprite lockedOriginalSprite;   // Original sprite to restore after highlight
    
    private bool isWordExit = false;
    private GameObject foundWord = null;
    private Coroutine highlightCoroutine = null;
    private float _challengeTickTimer = 0f;
    private const float ChallengeTickInterval = 1f;

    private int i=0;
    private void Start()
    {
        if(!PlayerPrefs.HasKey("accuracy")){
            PlayerPrefs.SetFloat("accuracy",accuracy);
        }
        if(!PlayerPrefs.HasKey("totalQuestions")){
            PlayerPrefs.SetFloat("totalQuestions", totalQuestions);
        }
        if(!PlayerPrefs.HasKey("correctAnswers")){
            PlayerPrefs.SetFloat("correctAnswers", correctAnswers);
        }
        CalculateAccuracy(PlayerPrefs.GetFloat("correctAnswers"), PlayerPrefs.GetFloat("totalQuestions"));
        nameInputField.interactable = false;
        saveButton.gameObject.SetActive(false);
        editButton.onClick.AddListener(OnEditClicked);
        saveButton.onClick.AddListener(SavePlayerName);
        UpdatePlayerXp();
        AchievementManager.Initialize(achievementDatabase);
        ChallengeManager.Initialize(challengeDatabase);
        ProgressionRewardManager.Initialize(progressionRewardDatabase);
        SetupAchievementsUI();
        SetupChallengesUI();
        SetupProgressionUI();
        RefreshAchievementsUI();
        RefreshChallengesUI();
        RefreshProgressionUI();
        UpdateAccuracyText();
        UpdateStatsPanel();
        LoadPlayerName();
    }
    private void LateUpdate(){
            UpdateAccuracy();
            UpdatePlayerXp();
            UpdateStatsPanel();
            _challengeTickTimer += Time.unscaledDeltaTime;
            if (_challengeTickTimer >= ChallengeTickInterval)
            {
                _challengeTickTimer = 0f;
                ChallengeManager.TickPeriodRefresh();
            }
        }
    private void OnEnable()
    {
        AccuracyTracker.AccuracyChanged -= OnAccuracyChanged;
        AccuracyTracker.AccuracyChanged += OnAccuracyChanged;

        // Force an immediate UI refresh based on current quiz stats.
        AccuracyTracker.RefreshAndNotify();

        // Refresh accuracy and XP every time main menu becomes active (e.g., returning from WordLab)
        UpdateAccuracy();
        UpdatePlayerXp();
        AchievementManager.OnAchievementsChanged -= RefreshAchievementsUI;
        AchievementManager.OnAchievementsChanged += RefreshAchievementsUI;
        ChallengeManager.OnChallengesChanged -= RefreshChallengesUI;
        ChallengeManager.OnChallengesChanged += RefreshChallengesUI;
        ProgressionRewardManager.OnProgressionChanged -= RefreshProgressionUI;
        ProgressionRewardManager.OnProgressionChanged += RefreshProgressionUI;
        AchievementManager.Initialize(achievementDatabase);
        ChallengeManager.Initialize(challengeDatabase);
        ProgressionRewardManager.Initialize(progressionRewardDatabase);
        SetupChallengesUI();
        SetupProgressionUI();
        RefreshAchievementsUI();
        RefreshChallengesUI();
        RefreshProgressionUI();
        UpdateStatsPanel();
    }
    
    private void OnDisable()
    {
        AccuracyTracker.AccuracyChanged -= OnAccuracyChanged;
        AchievementManager.OnAchievementsChanged -= RefreshAchievementsUI;
        ChallengeManager.OnChallengesChanged -= RefreshChallengesUI;
        ProgressionRewardManager.OnProgressionChanged -= RefreshProgressionUI;
    }

    private void OnAccuracyChanged(float accuracyPercent, float correctAnswers, float totalQuestions)
    {
        UpdateAccuracyText(accuracyPercent);
    }
    void UpdateAccuracy(){
        CalculateAccuracy(PlayerPrefs.GetFloat("correctAnswers"), PlayerPrefs.GetFloat("totalQuestions"));
    }
    public void CalculateAccuracy(float correctAnswersCount, float totalQuestionsCount)
    {
        float accuracycount = 0f;
        if (totalQuestionsCount > 0)
        {
            accuracycount = (correctAnswersCount / totalQuestionsCount) * 100f;
            accuracycount = Mathf.Round(accuracycount * 10f) / 10f; // Round to 1 decimal place
        }
        Debug.Log($"Accuracy: {correctAnswersCount}/{totalQuestionsCount} = {accuracycount}%");
        PlayerPrefs.SetFloat("accuracy", accuracycount);
        UpdateAccuracyText(accuracycount);
    }
    public void UpdateAccuracyText(float accuracytext){
        float totalAttempts = PlayerPrefs.GetFloat(TotalQuestionsPrefsKey, 0f);
        float correct = PlayerPrefs.GetFloat(CorrectAnswersPrefsKey, 0f);

        string displayText = totalAttempts > 0f
            ? $"{accuracytext:0.0}% ({correct:0}/{totalAttempts:0})"
            : "0.0% (0/0)";

        if (accuracyText != null)
        {
            accuracyText.text = displayText;
        }
    }
    void UpdatePlayerXp()
    {
        coinText.text = VocabularyScore.GetScore().ToString();
        coinTotal.text = VocabularyScore.GetScore().ToString();
        
        //PlayerXpForQuiz.text = VocabularyScore.GetScore().ToString();
    }
    void UpdateAccuracyText()
    {

        //int xp = ProgressionRewardManager.GetCurrentProgressXp();
        if (playerXp != null)
        {
            playerXp.text = ProgressionRewardManager.GetCurrentProgressXp().ToString();
            XpTotal.text = ProgressionRewardManager.GetCurrentProgressXp().ToString();
        }

        //if (accuracyTextForQuiz != null)
        //{
        //   // accuracyTextForQuiz.text = ProgressionRewardManager.GetCurrentProgressXp().ToString();
        //}
    }

    private void UpdateStatsPanel()
    {
        int totalQuestionsAnswered = Mathf.RoundToInt(PlayerPrefs.GetFloat(TotalQuestionsPrefsKey, 0f));
        int correct = Mathf.RoundToInt(PlayerPrefs.GetFloat(CorrectAnswersPrefsKey, 0f));
        int wrong = Mathf.Max(0, totalQuestionsAnswered - correct);
        float accuracyPercent = totalQuestionsAnswered > 0
            ? Mathf.Round(((float)correct / totalQuestionsAnswered) * 1000f) / 10f
            : 0f;

        int currentStreak = PlayerPrefs.GetInt("Achievement_CorrectStreak", 0);
        int bestStreak = Mathf.Max(PlayerPrefs.GetInt(BestCorrectStreakPrefsKey, 0), currentStreak);

        CountWords(out int unlockedWords, out int masteredWords);
        int powerupsUsed = PlayerPrefs.GetInt(PowerupsUsedPrefsKey, 0);

        SetStatText(totalQuestionsAnsweredText, totalQuestionsAnswered.ToString());
        SetStatText(correctAnswersText, correct.ToString());
        SetStatText(wrongAnswersText, wrong.ToString());
        SetStatText(bestCorrectStreakText, bestStreak.ToString());
        SetStatText(wordsUnlockedText, unlockedWords.ToString());
        SetStatText(wordsMasteredText, masteredWords.ToString());
        SetStatText(accuracyText, $"{accuracyPercent:0.0}%");
    }

    private void SetStatText(TextMeshProUGUI label, string value)
    {
        if (label != null)
        {
            label.text = value;
        }
    }
    public void OnEditClicked()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();

        // Enable editing
        nameInputField.interactable = true;

        // Show save button
        saveButton.gameObject.SetActive(true);

        // Focus cursor in input field
        nameInputField.Select();
        nameInputField.ActivateInputField();
    }

    public void SavePlayerName()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayButtonClick();

        string playerName = nameInputField.text.Trim();

        if (string.IsNullOrEmpty(playerName))
            return;

        // Save
        PlayerPrefs.SetString(PlayerNameKey, playerName);
        PlayerPrefs.Save();

        // Update UI
        profileNameText.text = playerName;

        // Disable editing again
        nameInputField.interactable = false;

        // Hide save button
        saveButton.gameObject.SetActive(false);
    }

    private void LoadPlayerName()
    {
        string savedName = PlayerPrefs.GetString(PlayerNameKey, "Player");

        nameInputField.text = savedName;
        profileNameText.text = savedName;
    }
    private void CountWords(out int unlockedWords, out int masteredWords)
    {
        unlockedWords = 0;
        masteredWords = 0;

        if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
        {
            return;
        }

        List<WordData> words = DictionaryManager.Instance.GetAllWords();
        for (int index = 0; index < words.Count; index++)
        {
            WordData word = words[index];
            if (word == null || string.IsNullOrWhiteSpace(word.word))
            {
                continue;
            }

            int state = PlayerPrefs.GetInt(WordStatePrefsPrefix + word.word, LockedWordStateValue);
            if (state == UnlockedWordStateValue || state == MasteredWordStateValue)
            {
                unlockedWords++;
            }

            if (state == MasteredWordStateValue)
            {
                masteredWords++;
            }
        }
    }
    private void SetupAchievementsUI()
    {
        int missionCount = Mathf.Min(achievementMissions.Count, AchievementManager.OrderedMissions.Count);
        for (int i = 0; i < missionCount; i++)
        {
            AchievementMissionUI missionUI = achievementMissions[i];
            if (missionUI == null || missionUI.rewardButton == null)
            {
                continue;
            }

            int capturedIndex = i;
            missionUI.rewardButton.onClick.RemoveAllListeners();
            missionUI.rewardButton.onClick.AddListener(() => OnRewardButtonClicked(capturedIndex));
        }
    }

    private void RefreshAchievementsUI()
    {
        int missionCount = Mathf.Min(achievementMissions.Count, AchievementManager.OrderedMissions.Count);
        for (int i = 0; i < missionCount; i++)
        {
            AchievementMissionUI missionUI = achievementMissions[i];
            AchievementDefinitionSO mission = AchievementManager.OrderedMissions[i];
            bool completed = AchievementManager.IsMissionCompleted(mission);
            bool claimed = AchievementManager.IsMissionClaimed(mission);

            if (missionUI != null && missionUI.missionToggle != null)
            {
                missionUI.missionToggle.isOn = completed;
            }

            if (missionUI != null && missionUI.rewardButton != null)
            {
                missionUI.rewardButton.interactable = completed && !claimed;
                if (!claimed && completed)
                {
                    missionUI.rewardButton.GetComponentInChildren<TextMeshProUGUI>().text = "Claim";
                    missionUI.rewardButton.gameObject.SetActive(true);
                }
                else
                {
                    missionUI.rewardButton.GetComponentInChildren<TextMeshProUGUI>().text = "Claimed";
                    missionUI.rewardButton.gameObject.SetActive(claimed);
                    missionUI.rewardButton.image.sprite = claimed ? missionUI.claimedSprite : missionUI.rewardButton.image.sprite;
                }

                int target = Mathf.Max(1, AchievementManager.GetMissionTargetProgress(mission));
                int current = completed
                    ? target
                    : Mathf.Clamp(AchievementManager.GetMissionCurrentProgress(mission), 0, target);

                if (missionUI != null && missionUI.progressSlider != null)
                {
                    missionUI.progressSlider.minValue = 0;
                    missionUI.progressSlider.maxValue = target;
                    missionUI.progressSlider.value = current;
                    missionUI.progressSlider.interactable = false;
                }

                if (missionUI != null && missionUI.progressText != null)
                {
                    missionUI.progressText.text = current + "/" + target;
                    missionUI.progressText.gameObject.SetActive(!completed);
                }

                if (missionUI != null && missionUI.progressFillImage != null)
                {
                    Sprite fillSprite = completed ? missionUI.progressFillCompletedSprite : missionUI.progressFillDefaultSprite;
                    if (fillSprite != null)
                    {
                        missionUI.progressFillImage.sprite = fillSprite;
                    }
                }
                if (missionUI != null && missionUI.rewardText != null)
                {
                    int baseReward = mission != null ? Mathf.Max(0, mission.rewardCoins) : 0;
                    int reward = baseReward + Mathf.Max(0, missionUI.rewardCoins);
                    missionUI.rewardText.text = reward > 0 ? "x" + reward.ToString() : "-";
                }

                if (missionUI != null && missionUI.coinImage != null)
                {
                    Sprite coinSprite = completed ? missionUI.coinActiveSprite : missionUI.coinDullSprite;
                    if (coinSprite != null)
                    {
                        missionUI.coinImage.sprite = coinSprite;
                    }
                }
            }
        }
    }
    private void SetupChallengesUI()
    {
        CacheVisibleChallenges();

        int dailyCount = dailyChallengeMissions.Count;
        for (int i = 0; i < dailyCount; i++)
        {
            ChallengeMissionUI missionUI = dailyChallengeMissions[i];
            if (missionUI == null || missionUI.rewardButton == null)
            {
                continue;
            }

            int capturedIndex = i;
            missionUI.rewardButton.onClick.RemoveAllListeners();
            missionUI.rewardButton.onClick.AddListener(() => OnDailyRewardButtonClicked(capturedIndex));
        }

        int weeklyCount = weeklyChallengeMissions.Count;
        for (int i = 0; i < weeklyCount; i++)
        {
            ChallengeMissionUI missionUI = weeklyChallengeMissions[i];
            if (missionUI == null || missionUI.rewardButton == null)
            {
                continue;
            }

            int capturedIndex = i;
            missionUI.rewardButton.onClick.RemoveAllListeners();
            missionUI.rewardButton.onClick.AddListener(() => OnWeeklyRewardButtonClicked(capturedIndex));
        }
    }

    private void RefreshChallengesUI()
    {
        CacheVisibleChallenges();
        RefreshChallengeListUI(dailyChallengeMissions, _visibleDailyChallenges);
        RefreshChallengeListUI(weeklyChallengeMissions, _visibleWeeklyChallenges);
    }

    private void RefreshChallengeListUI(List<ChallengeMissionUI> uiList, List<ChallengeDefinitionSO> challenges)
    {
        for (int i = 0; i < uiList.Count; i++)
        {
            ChallengeMissionUI missionUI = uiList[i];
            ChallengeDefinitionSO challenge = i < challenges.Count ? challenges[i] : null;
            bool hasChallenge = challenge != null;
            bool completed = hasChallenge && ChallengeManager.IsCompleted(challenge);
            bool claimed = hasChallenge && ChallengeManager.IsClaimed(challenge);

            if (missionUI != null && missionUI.descriptionText != null)
            {
                missionUI.descriptionText.text = hasChallenge ? challenge.challengeDescription : "-";
            }



            if (missionUI != null && missionUI.tickImage != null)
            {
                Sprite tickSprite = completed ? missionUI.tickCompletedSprite : missionUI.tickDullSprite;
                if (tickSprite != null)
                {
                    missionUI.tickImage.sprite = tickSprite;
                }
            }

            int target = hasChallenge ? Mathf.Max(1, challenge.targetValue) : 1;
            int current = hasChallenge ? Mathf.Clamp(ChallengeManager.GetCurrentProgress(challenge), 0, target) : 0;

            if (missionUI != null && missionUI.progressSlider != null)
            {
                missionUI.progressSlider.minValue = 0;
                missionUI.progressSlider.maxValue = target;
                missionUI.progressSlider.value = current;
                missionUI.progressSlider.interactable = false;
            }

            if (missionUI != null && missionUI.progressText != null)
            {
                missionUI.progressText.text = current + "/" + target;
                missionUI.progressText.gameObject.SetActive(!completed);
            }

            if (missionUI != null && missionUI.progressFillImage != null)
            {
                Sprite fillSprite = completed ? missionUI.progressFillCompletedSprite : missionUI.progressFillDefaultSprite;
                if (fillSprite != null)
                {
                    missionUI.progressFillImage.sprite = fillSprite;
                }
            }

            if (missionUI != null && missionUI.coinImage != null)
            {
                Sprite coinSprite = completed ? missionUI.coinActiveSprite : missionUI.coinDullSprite;
                if (coinSprite != null)
                {
                    missionUI.coinImage.sprite = coinSprite;
                }
            }

            if (missionUI != null && missionUI.rewardButton != null)
            {
                bool showRewardButton = hasChallenge && completed && !claimed;
               // missionUI.rewardButton.gameObject.SetActive(showRewardButton);
                missionUI.rewardButton.interactable = showRewardButton && completed;
                if (!completed && !claimed)
                {
                    // missionUI.rewardButton.image.sprite = claimed ? missionUI.claimedButton : (showRewardButton ? missionUI.claimButton : missionUI.unclaimedButton);
                    missionUI.rewardButton.GetComponentInChildren<TextMeshProUGUI>().text = "Claim";
                    missionUI.rewardButton.image.sprite = showRewardButton ? missionUI.claimButton : missionUI.unclaimedButton;
                }
                else if (completed && !claimed)
                {
                    missionUI.rewardButton.GetComponentInChildren<TextMeshProUGUI>().text = "Claim";
                    missionUI.rewardButton.image.sprite = missionUI.claimButton;
                }
                else
                {
                    missionUI.rewardButton.GetComponentInChildren<TextMeshProUGUI>().text = "Claimed";
                    missionUI.rewardButton.image.sprite = claimed ? missionUI.claimedButton : missionUI.rewardButton.image.sprite;
                }
                if (missionUI != null && missionUI.rewardText != null)
                {
                    int baseReward = challenge != null ? challenge.rewardCoins : 0;
                    int totalReward = baseReward + (missionUI.rewardCoinsOverride > 0 ? missionUI.rewardCoinsOverride : 0);
                    missionUI.rewardText.text = totalReward > 0 ? "x" + totalReward.ToString() : "-";
                }
            }
        }
    }
    private void OnRewardButtonClicked(int missionIndex)
    {
        if (missionIndex < 0 || missionIndex >= achievementMissions.Count || missionIndex >= AchievementManager.OrderedMissions.Count)
        {
            return;
        }
        
        AchievementMissionUI missionUI = achievementMissions[missionIndex];
        AchievementDefinitionSO mission = AchievementManager.OrderedMissions[missionIndex];
        int baseReward = mission != null ? Mathf.Max(0, mission.rewardCoins) : 0;
        int reward = baseReward + (missionUI != null ? Mathf.Max(0, missionUI.rewardCoins) : 0);
        bool claimed = AchievementManager.TryClaimReward(mission, reward);
        if (claimed)
        {
            UpdatePlayerXp();
            AudioManager.Instance?.PlayWinSound();
            RefreshAchievementsUI();
        }
    }

    private void OnDailyRewardButtonClicked(int challengeIndex)
    {
        if(AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWinSound();
        }
        OnChallengeRewardClicked(challengeIndex, dailyChallengeMissions, _visibleDailyChallenges);
    }

    private void OnWeeklyRewardButtonClicked(int challengeIndex)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWinSound();
        }
        OnChallengeRewardClicked(challengeIndex, weeklyChallengeMissions, _visibleWeeklyChallenges);
    }

    private void OnChallengeRewardClicked(int challengeIndex, List<ChallengeMissionUI> uiList, List<ChallengeDefinitionSO> challengeList)
    {
        
        if (challengeIndex < 0 || challengeIndex >= uiList.Count || challengeIndex >= challengeList.Count)
        {
            return;
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayWinSound();
        }
        ChallengeMissionUI uiItem = uiList[challengeIndex];
        ChallengeDefinitionSO challenge = challengeList[challengeIndex];
        int reward = challenge != null ? Mathf.Max(0, challenge.rewardCoins) : 0;
        if (uiItem != null && uiItem.rewardCoinsOverride > 0)
        {
            // Add optional UI bonus on top of the ScriptableObject reward.
            reward += uiItem.rewardCoinsOverride;
        }

        bool claimed = ChallengeManager.TryClaimReward(challenge, reward);
        if (claimed)
        {
            UpdatePlayerXp();
            AudioManager.Instance?.PlayButtonClick();
            RefreshChallengesUI();
        }
    }

    private void CacheVisibleChallenges()
    {
        _visibleDailyChallenges.Clear();
        _visibleWeeklyChallenges.Clear();

        IReadOnlyList<ChallengeDefinitionSO> visibleDaily = ChallengeManager.GetVisibleChallenges(ChallengeFrequency.Daily);
        IReadOnlyList<ChallengeDefinitionSO> visibleWeekly = ChallengeManager.GetVisibleChallenges(ChallengeFrequency.Weekly);
        for (int i = 0; i < visibleDaily.Count; i++)
        {
            _visibleDailyChallenges.Add(visibleDaily[i]);
        }

        for (int i = 0; i < visibleWeekly.Count; i++)
        {
            _visibleWeeklyChallenges.Add(visibleWeekly[i]);
        }
    }

    private void SetupProgressionUI()
    {
        if (progressionClaimButton != null)
        {
            progressionClaimButton.onClick.RemoveAllListeners();
            progressionClaimButton.onClick.AddListener(OnProgressionClaimClicked);
        }
    }

    private void RefreshProgressionUI()
    {
        int current = ProgressionRewardManager.GetCurrentProgressXp();
        int required = Mathf.Max(1, ProgressionRewardManager.GetCurrentTierRequiredXp());
        int reward = ProgressionRewardManager.GetCurrentTierRewardCoins();
        string rewardLabel = ProgressionRewardManager.GetCurrentTierRewardLabel();
        bool canClaim = ProgressionRewardManager.CanClaimCurrentTier();

        if (progressionBar != null)
        {
            progressionBar.minValue = 0;
            progressionBar.maxValue = required;
            progressionBar.value = Mathf.Min(current, required);
        }

        if (progressionValueText != null)
        {
            progressionValueText.text = Mathf.Min(current, required) + "/" + required;
        }

        if (progressionNeedText != null)
        {
            int need = Mathf.Max(0, required - current);
            progressionNeedText.text = canClaim ? "Reward ready!" : ("Need " + need + " more XP");
        }

        if (progressionRewardText != null)
        {
            progressionRewardText.text = rewardLabel + "" + reward;
        }

        if (progressionClaimButton != null)
        {
            progressionClaimButton.interactable = canClaim;
        }
    }

    private void OnProgressionClaimClicked()
    {
        bool claimed = ProgressionRewardManager.TryClaimCurrentTier();
        if (!claimed)
        {
            return;
        }

        UpdatePlayerXp();
        AudioManager.Instance?.PlayWinSound();
        RefreshProgressionUI();
    }

    // Hook this from your Power button event (if not already called in gameplay code).
    public void MarkPowerUsedAchievement()
    {
        AchievementManager.RecordPowerUsed();
        RefreshAchievementsUI();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Play()
    {
    //     if (wordLabHolder != null)
    //     {
    //         foreach (Transform child in wordLabHolder.transform)
    //         {
    //             wordList.Add(child.gameObject);
    //         }
    //         foreach (GameObject word in wordList)
    //         {
    //             if(word.GetComponent<WordDataHolder>().currentState == WordState.Unlocked){
    //                 i++;
    //             }
    //         }
    //     }
        // if(i>=4){
            SceneManager.LoadScene(gameplaySceneName);
        // }else{
        //     wordLabPanal.SetActive(true);
        //     wordLabMsg.SetActive(true); 
        //     StartCoroutine(MsgDelay(3f));
        //     wordLabHolder.transform.position = new Vector3(0, -6.103516e-05f, 0);
        // }
        AudioManager.Instance?.PlayButtonClick(); // Play button click sound
        
    }
    public void SettingPanelOn()
    {
        if(AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        settingPanel.SetActive(true);
        // Panel open sound is handled by SettingsPanelManager.OnEnable()
    }
    
    public void SettingPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        settingPanel.SetActive(false);
        // Panel close sound is handled by SettingsPanelManager.OnDisable()
    }
    public void HowtoplayPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        HowtoplayPanel.SetActive(true);
        // Panel open sound is handled by SettingsPanelManager.OnEnable()
    }

    public void HowtoplayPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        HowtoplayPanel.SetActive(false);
        // Panel close sound is handled by SettingsPanelManager.OnDisable()
    }
    public void AchievementPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        AchievementPanel.SetActive(true);
       
    }
    public void AchievementPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        AchievementPanel.SetActive(false);

    }
    public void StreakPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        streakPanel.SetActive(true);

    }
    public void StreakPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        streakPanel.SetActive(false);

    }
    public void StatsPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }

        UpdateStatsPanel();
        if (statsPanel != null)
        {
            statsPanel.SetActive(true);
        }
    }

    public void StatsPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }

        if (statsPanel != null)
        {
            statsPanel.SetActive(false);
        }
    }
    public void ChallengesPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        challengesPanel.SetActive(true);

    }
    public void ChallengesPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        challengesPanel.SetActive(false);

    }
    public void ProgressionPanelOn()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        progressionPanel.SetActive(true);

    }
    public void ProgressionPanelOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        progressionPanel.SetActive(false);

    }
    public void WordLabPanalOff()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        if (wordLabPanal != null)
        {
            wordLabPanal.SetActive(false);
        }
        // Refresh accuracy and XP when returning from WordLab
        UpdateAccuracy();
        UpdatePlayerXp();
    }

    IEnumerator MsgDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        wordLabMsg.SetActive(false);
    }

    public void SearchBar(string value){
        
        isWordExit = false;
        foundWord = null;
        
        foreach (GameObject word in wordList)
        {
            // Defensive: Check if WordDataHolder and WordText exist
            WordDataHolder holder = word.GetComponent<WordDataHolder>();
            if (holder == null) {
                Debug.LogWarning("WordDataHolder missing on word GameObject: " + word.name);
                continue;
            }
            if (holder.WordText == null) {
                Debug.LogWarning("WordText missing on WordDataHolder: " + word.name);
                continue;
            }

            string wordText = holder.WordText.text;
            if(string.Equals(wordText.Trim(), value.Trim(), System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.Log("Match found: " + wordText);
                isWordExit = true;
                foundWord = word;
                break;
            }
        }
        
        if(isWordExit && foundWord != null){
            Debug.Log("Word Found");
            ScrollToWord(foundWord);
            HighlightWord(foundWord);
        }else{
            Debug.Log("Word Not Found");
            ShowWordNotFoundMsg();
        }
    }

    void ShowWordNotFoundMsg()
    {
        if (wordNotFoundMsg != null)
        {
            wordNotFoundMsg.SetActive(true);
            StartCoroutine(HideWordNotFoundMsg(3f));
        }
    }

    IEnumerator HideWordNotFoundMsg(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (wordNotFoundMsg != null)
        {
            wordNotFoundMsg.SetActive(false);
        }
    }

    void HighlightWord(GameObject targetWord)
    {
        if (targetWord == null) return;
        
        // Stop any previous highlight coroutine
        if (highlightCoroutine != null)
        {
            StopCoroutine(highlightCoroutine);
        }
        
        highlightCoroutine = StartCoroutine(HighlightCoroutine(targetWord, 1f));
    }

    IEnumerator HighlightCoroutine(GameObject targetWord, float duration)
    {
        // Check if word is in Locked state
        WordDataHolder holder = targetWord.GetComponent<WordDataHolder>();
        bool isLocked = holder != null && holder.currentState == WordState.Locked;
        
        if (isLocked && lockedHighlightSprite != null)
        {
            // Find LockedObject child and change its sprite
            Transform lockedTransform = targetWord.transform.Find("LockedObject");
            if (lockedTransform != null)
            {
                Image lockedImage = lockedTransform.GetComponent<Image>();
                if (lockedImage != null)
                {
                    Sprite originalSprite = lockedImage.sprite;
                    lockedImage.sprite = lockedHighlightSprite;
                    
                    yield return new WaitForSeconds(duration);
                    
                    // Restore original sprite (use provided original or the saved one)
                    lockedImage.sprite = lockedOriginalSprite != null ? lockedOriginalSprite : originalSprite;
                }
                else
                {
                    yield return new WaitForSeconds(duration);
                }
            }
            else
            {
                yield return new WaitForSeconds(duration);
            }
        }
        else
        {
            // Default behavior: change background color
            Image bgImage = targetWord.GetComponent<Image>();
            Color originalColor = Color.white;
            
            if (bgImage != null)
            {
                originalColor = bgImage.color;
                bgImage.color = highlightColor;
            }
            
            yield return new WaitForSeconds(duration);
            
            if (bgImage != null)
            {
                bgImage.color = originalColor;
            }
        }
        
        highlightCoroutine = null;
    }

    void ScrollToWord(GameObject targetWord)
    {
        if (scrollRect == null || targetWord == null) return;

        RectTransform content = scrollRect.content;
        RectTransform targetRect = targetWord.GetComponent<RectTransform>();
        
        if (content == null || targetRect == null) return;

        // Calculate the normalized position
        float contentHeight = content.rect.height;
        float viewportHeight = scrollRect.viewport.rect.height;
        float targetPosY = Mathf.Abs(targetRect.anchoredPosition.y);
        
        // Add offset so the word doesn't go to the very top (adjust this value as needed)
        float topPadding = 100f;
        targetPosY = Mathf.Max(0, targetPosY - topPadding);
        
        // Calculate normalized scroll position (0 = top, 1 = bottom for verticalNormalizedPosition is inverted)
        float scrollPosition = 1f - (targetPosY / (contentHeight - viewportHeight));
        scrollPosition = Mathf.Clamp01(scrollPosition);
        
        scrollRect.verticalNormalizedPosition = scrollPosition;
    }
}
