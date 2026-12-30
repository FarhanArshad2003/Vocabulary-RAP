using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vocabulary;

public enum WordState
{
    Locked,
    InProgress,
    Unlocked,
    Mastered,
}

/// <summary>
/// Quiz mode for WordLab quizzes
/// </summary>
public enum WordLabQuizMode
{
    Discover,   // InProgress → Unlocked (2 correct answers)
    Mastery,    // Unlocked → Mastered (4 correct answers)
    Practice    // Mastered state - unlimited practice (add/deduct points)
}

public class WordDataHolder : MonoBehaviour
{
    [Header("State Game Objects")]
    public GameObject LockedObject;
    public GameObject DiscoverdObject;
    public GameObject UnlockedObject;
    public GameObject MasteredObject;

    [Header("Buttons")]
    public Button LockButton;
    public Button DiscoverButton;
    public Button UnlockButton;
    public Button MasteredButton;

    [Header("Texts")]
    public TextMeshProUGUI WordText;

    private WordData wordData;
    public WordState currentState = WordState.Locked;
    private WordLab wordLab;
    private const string PLAYER_PREFS_PREFIX = "WordState_";

    /// <summary>
    /// Initializes the WordDataHolder with word data and parent WordLab reference
    /// </summary>
    public void Initialize(WordData data, WordLab lab)
    {
        wordData = data;
        wordLab = lab;

        if (WordText != null && wordData != null)
        {
            WordText.text = wordData.word;
        }

        // Load state from PlayerPrefs
        LoadState();

        // Update UI based on loaded state
        UpdateStateUI();

        // Setup button listeners
        SetupButtons();
    }

    /// <summary>
    /// Sets up button click listeners
    /// </summary>
    private void SetupButtons()
    {
        if (LockButton != null)
        {
            LockButton.onClick.RemoveAllListeners();
            LockButton.onClick.AddListener(OnLockButtonClicked);
        }

        if (DiscoverButton != null)
        {
            DiscoverButton.onClick.RemoveAllListeners();
            DiscoverButton.onClick.AddListener(OnDiscoverButtonClicked);
        }

        if (UnlockButton != null)
        {
            UnlockButton.onClick.RemoveAllListeners();
            UnlockButton.onClick.AddListener(OnUnlockButtonClicked);
        }

        if (MasteredButton != null)
        {
            MasteredButton.onClick.RemoveAllListeners();
            MasteredButton.onClick.AddListener(OnMasteredButtonClicked);
        }
    }

    /// <summary>
    /// Called when Lock button is clicked
    /// Changes state from Locked to Discovered
    /// </summary>
    private void OnLockButtonClicked()
    {
        if (currentState == WordState.Locked)
        {
            if(AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            SetState(WordState.InProgress);
        }
    }

    /// <summary>
    /// Called when Discover button is clicked (InProgress state)
    /// Opens challenge panel for unlocking the word
    /// </summary>
    private void OnDiscoverButtonClicked()
    {
        // Show word details in challenge panel
        if (wordLab != null && wordData != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            wordLab.OnWordSelected(wordData, this, WordLabQuizMode.Discover);
        }
    }

    /// <summary>
    /// Called when Unlock button is clicked (Unlocked state)
    /// Opens quiz to master the word (4 correct answers needed)
    /// </summary>
    private void OnUnlockButtonClicked()
    {
        if (wordLab != null && wordData != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            wordLab.OnWordSelected(wordData, this, WordLabQuizMode.Mastery);
        }
    }

    /// <summary>
    /// Called when Mastered button is clicked (Mastered state)
    /// Opens unlimited practice quiz (adds/deducts mastered points)
    /// </summary>
    private void OnMasteredButtonClicked()
    {
        if (wordLab != null && wordData != null)
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayButtonClick();
            }
            wordLab.OnWordSelected(wordData, this, WordLabQuizMode.Practice);
        }
    }

    /// <summary>
    /// Sets the state of the word and saves to PlayerPrefs
    /// </summary>
    public void SetState(WordState newState)
    {
        if (currentState == newState) return;

        currentState = newState;
        SaveState();
        UpdateStateUI();
    }

    /// <summary>
    /// Gets the current state of the word
    /// </summary>
    public WordState GetState()
    {
        return currentState;
    }

    /// <summary>
    /// Updates the UI to reflect the current state
    /// Shows/hides appropriate buttons for each state
    /// </summary>
    private void UpdateStateUI()
    {
        // Hide all state objects first
        if (LockedObject != null)
            LockedObject.SetActive(false);
        if (DiscoverdObject != null)
            DiscoverdObject.SetActive(false);
        if (UnlockedObject != null)
            UnlockedObject.SetActive(false);
        if (MasteredObject != null)
            MasteredObject.SetActive(false);

        // Hide all buttons first
        HideAllButtons();

        // Show appropriate state object and button
        switch (currentState)
        {
            case WordState.Locked:
                if (LockedObject != null)
                    LockedObject.SetActive(true);
                if (LockButton != null)
                {
                    LockButton.gameObject.SetActive(true);
                    LockButton.interactable = true;
                }
                break;

            case WordState.InProgress:
                if (DiscoverdObject != null)
                    DiscoverdObject.SetActive(true);
                if (DiscoverButton != null)
                {
                    DiscoverButton.gameObject.SetActive(true);
                    DiscoverButton.interactable = true;
                }
                break;

            case WordState.Unlocked:
                if (UnlockedObject != null)
                    UnlockedObject.SetActive(true);
                if (UnlockButton != null)
                {
                    UnlockButton.gameObject.SetActive(true);
                    UnlockButton.interactable = true;
                }
                break;

            case WordState.Mastered:
                if (MasteredObject != null)
                    MasteredObject.SetActive(true);
                if (MasteredButton != null)
                {
                    MasteredButton.gameObject.SetActive(true);
                    MasteredButton.interactable = true;
                }
                break;
        }
    }

    /// <summary>
    /// Hides all buttons
    /// </summary>
    private void HideAllButtons()
    {
        if (LockButton != null)
        {
            LockButton.gameObject.SetActive(false);
            LockButton.interactable = false;
        }
        if (DiscoverButton != null)
        {
            DiscoverButton.gameObject.SetActive(false);
            DiscoverButton.interactable = false;
        }
        if (UnlockButton != null)
        {
            UnlockButton.gameObject.SetActive(false);
            UnlockButton.interactable = false;
        }
        if (MasteredButton != null)
        {
            MasteredButton.gameObject.SetActive(false);
            MasteredButton.interactable = false;
        }
    }

    /// <summary>
    /// Saves the current state to PlayerPrefs
    /// </summary>
    private void SaveState()
    {
        if (wordData == null) return;

        string key = GetPlayerPrefsKey();
        PlayerPrefs.SetInt(key, (int)currentState);
        PlayerPrefs.Save();
        
        Debug.Log($"WordDataHolder: Saved state '{currentState}' for word '{wordData.word}'");
    }

    /// <summary>
    /// Loads the state from PlayerPrefs
    /// Defaults to Locked if not found
    /// </summary>
    private void LoadState()
    {
        if (wordData == null)
        {
            currentState = WordState.Locked;
            return;
        }

        string key = GetPlayerPrefsKey();
        int savedState = PlayerPrefs.GetInt(key, (int)WordState.Locked);
        currentState = (WordState)savedState;

        Debug.Log($"WordDataHolder: Loaded state '{currentState}' for word '{wordData.word}'");
    }

    /// <summary>
    /// Gets the PlayerPrefs key for this word
    /// </summary>
    private string GetPlayerPrefsKey()
    {
        if (wordData == null) return "";
        return PLAYER_PREFS_PREFIX + wordData.word;
    }

    /// <summary>
    /// Gets the WordData associated with this holder
    /// </summary>
    public WordData GetWordData()
    {
        return wordData;
    }

    /// <summary>
    /// Refreshes the state by reloading from PlayerPrefs and updating UI
    /// </summary>
    public void RefreshState()
    {
        LoadState();
        UpdateStateUI(); // This will also update click handler state
    }

    private void OnEnable()
    {
        // Subscribe to word state change events
        WordPointsManager.OnWordStateChanged += OnWordStateChanged;
    }

    private void OnDisable()
    {
        // Unsubscribe from word state change events
        WordPointsManager.OnWordStateChanged -= OnWordStateChanged;
    }

    /// <summary>
    /// Called when any word's state changes (from WordPointsManager).
    /// Refreshes UI if this word's state was changed.
    /// </summary>
    private void OnWordStateChanged(string word, int newState)
    {
        // Only refresh if this is our word
        if (wordData != null && wordData.word == word)
        {
            Debug.Log($"WordDataHolder: Received state change for '{word}' to state {newState}. Refreshing UI.");
            RefreshState();
        }
    }
}
