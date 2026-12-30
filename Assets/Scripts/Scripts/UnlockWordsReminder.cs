using TMPro;
using Tomino.Model;
using UnityEngine;

namespace Vocabulary
{
    /// <summary>
    /// Shows a reminder message during gameplay when there are not enough words for quizzes.
    /// Considers both Unlocked/Mastered words AND Discovered words (when toggle is ON).
    /// Displays the message periodically to encourage players to unlock words in Word Lab.
    /// </summary>
    public class UnlockWordsReminder : MonoBehaviour
    {
        [Header("UI References")]
        [Tooltip("Text component to display the reminder message")]
        [SerializeField] private TextMeshProUGUI reminderText;
        
        [Tooltip("GameObject containing the reminder text (optional - for showing/hiding entire panel)")]
        [SerializeField] private GameObject reminderPanel;

        [Header("Timing Settings")]
        [Tooltip("Minimum time between reminder messages (seconds)")]
        [SerializeField] private float minTimeBetweenReminders = 60f; // 1 minute
        
        [Tooltip("Maximum time between reminder messages (seconds)")]
        [SerializeField] private float maxTimeBetweenReminders = 120f; // 2 minutes
        
        [Tooltip("How long to show the reminder message (seconds)")]
        [SerializeField] private float messageDisplayDuration = 0.7f;

        [Header("Message Text")]
        [Tooltip("The reminder message to display when no words are available")]
        [SerializeField] private string reminderMessage = "Unlock words in Word Lab to activate bonus questions and XP boosts";
        
        [Tooltip("The reminder message to display when toggle is ON but no discovered words")]
        [SerializeField] private string discoverWordsMessage = "Discover words in Word Lab to activate bonus questions and XP boosts";

        private float _timeSinceLastReminder = 0f;
        private float _nextReminderTime = 0f;
        private bool _isShowingMessage = false;
        private float _messageShowTime = 0f;

        private void Start()
        {
            // Set initial reminder time (random between min and max)
            SetNextReminderTime();
            
            // Hide reminder initially
            HideReminder();
        }

        private void Update()
        {
            // Check if dictionary is loaded
            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                return; // Dictionary not loaded yet
            }

            // Check word counts
            var unlockedWords = DictionaryManager.Instance.GetUnlockedAndMasteredWords();
            int unlockedCount = unlockedWords != null ? unlockedWords.Count : 0;
            
            var discoveredWords = DictionaryManager.Instance.GetDiscoveredWords();
            int discoveredCount = discoveredWords != null ? discoveredWords.Count : 0;
            
            // Check if "Use Discover words" toggle is enabled
            bool useDiscoveredWordsEnabled = Settings.UseDiscoveredWords;
            
            // Determine if we have enough words based on toggle state
            bool hasEnoughWords;
            if (useDiscoveredWordsEnabled)
            {
                // Toggle ON: Check if we have ANY words (Unlocked OR Discovered)
                hasEnoughWords = (unlockedCount + discoveredCount) >= 1;
            }
            else
            {
                // Toggle OFF: Only check Unlocked words
                hasEnoughWords = unlockedCount >= 1;
            }

            // Show/hide reminder based on word availability
            if (!hasEnoughWords)
            {
                if (_isShowingMessage)
                {
                    // Currently showing message - check if time to hide
                    _messageShowTime += Time.deltaTime /2;
                    if (_messageShowTime >= messageDisplayDuration)
                    {
                        HideReminder();
                        _isShowingMessage = false;
                        SetNextReminderTime(); // Schedule next reminder
                    }
                }
                else
                {
                    // Not showing message - check if time to show
                    _timeSinceLastReminder += Time.deltaTime;
                    if (_timeSinceLastReminder >= _nextReminderTime)
                    {
                        // Show appropriate message based on toggle state
                        if (useDiscoveredWordsEnabled)
                        {
                            ShowReminder(discoverWordsMessage);
                        }
                        else
                        {
                            ShowReminder(reminderMessage);
                        }
                        _isShowingMessage = true;
                        _messageShowTime = 0f;
                        _timeSinceLastReminder = 0f;
                    }
                }
            }
            else
            {
                // Have enough words - hide reminder if showing
                if (_isShowingMessage)
                {
                    HideReminder();
                    _isShowingMessage = false;
                }
                // Reset timer when we have enough words
                _timeSinceLastReminder = 0f;
            }
        }

        /// <summary>
        /// Sets the next reminder time to a random value between min and max
        /// </summary>
        private void SetNextReminderTime()
        {
            _nextReminderTime = Random.Range(minTimeBetweenReminders, maxTimeBetweenReminders);
        }

        /// <summary>
        /// Shows the reminder message with the default message
        /// </summary>
        private void ShowReminder()
        {
            ShowReminder(reminderMessage);
        }

        /// <summary>
        /// Shows the reminder message with a custom message
        /// </summary>
        private void ShowReminder(string message)
        {
            if (reminderText != null)
            {
                reminderText.text = message;
                reminderText.gameObject.SetActive(true);
            }

            if (reminderPanel != null)
            {
                reminderPanel.SetActive(true);
            }
        }

        /// <summary>
        /// Hides the reminder message
        /// </summary>
        private void HideReminder()
        {
            if (reminderText != null)
            {
                reminderText.gameObject.SetActive(false);
            }

            if (reminderPanel != null)
            {
                reminderPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Can be called externally to manually show the reminder
        /// </summary>
        public void ShowReminderManually()
        {
            if (DictionaryManager.Instance == null || !DictionaryManager.Instance.IsLoaded)
            {
                return;
            }

            var unlockedWords = DictionaryManager.Instance.GetUnlockedAndMasteredWords();
            int unlockedCount = unlockedWords != null ? unlockedWords.Count : 0;
            
            var discoveredWords = DictionaryManager.Instance.GetDiscoveredWords();
            int discoveredCount = discoveredWords != null ? discoveredWords.Count : 0;
            
            bool useDiscoveredWordsEnabled = Settings.UseDiscoveredWords;
            
            // Determine if we have enough words based on toggle state
            bool hasEnoughWords;
            if (useDiscoveredWordsEnabled)
            {
                hasEnoughWords = (unlockedCount + discoveredCount) >= 1;
            }
            else
            {
                hasEnoughWords = unlockedCount >= 1;
            }

            if (!hasEnoughWords)
            {
                if (useDiscoveredWordsEnabled)
                {
                    ShowReminder(discoverWordsMessage);
                }
                else
                {
                    ShowReminder(reminderMessage);
                }
                _isShowingMessage = true;
                _messageShowTime = 0f;
            }
        }

        /// <summary>
        /// Can be called externally to manually hide the reminder
        /// </summary>
        public void HideReminderManually()
        {
            HideReminder();
            _isShowingMessage = false;
        }
    }
}

