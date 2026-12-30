using Tomino.Model;
using Tomino.Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Text = UnityEngine.UI.Text;

namespace Tomino.View
{
    public class SettingsView : MonoBehaviour
    {
        public Text titleText;
        public Toggle musicToggle;
        public Toggle screenButtonsToggle;
        public Text themeText;
        public Toggle defaultThemeToggle;
        public Toggle autumnThemeToggle;
        public Toggle summerThemeToggle;
        public Toggle tealThemeToggle;
        [Tooltip("Toggle for 'Use Discover words' setting (optional - for vocabulary gameplay quizzes)")]
        public Toggle useDiscoveredWordsToggle;
        public Button closeButton;

        private UnityAction _onCloseCallback;

        internal void Awake()
        {
            musicToggle.isOn = Settings.MusicEnabled;
            musicToggle.onValueChanged.AddListener(musicEnabled =>
            {
                Settings.MusicEnabled = musicEnabled;
                PlayToggleAudioClip(musicEnabled);
            });

            screenButtonsToggle.isOn = Settings.ScreenButtonsEnabled;
            screenButtonsToggle.onValueChanged.AddListener(screenButtonsEnabled =>
            {
                Settings.ScreenButtonsEnabled = screenButtonsEnabled;
                PlayToggleAudioClip(screenButtonsEnabled);
            });

            // Setup "Use Discover words" toggle if assigned
            if (useDiscoveredWordsToggle != null)
            {
                useDiscoveredWordsToggle.isOn = Settings.UseDiscoveredWords;
                useDiscoveredWordsToggle.onValueChanged.AddListener(useDiscovered =>
                {
                    Settings.UseDiscoveredWords = useDiscovered;
                    PlayToggleAudioClip(useDiscovered);
                });
            }

            ConfigureThemeToggle(defaultThemeToggle, Settings.ThemeType.Default);
            ConfigureThemeToggle(autumnThemeToggle, Settings.ThemeType.Autumn);
            ConfigureThemeToggle(summerThemeToggle, Settings.ThemeType.Summer);
            ConfigureThemeToggle(tealThemeToggle, Settings.ThemeType.Teal);

            closeButton.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayButtonClick();
                Hide();
                _onCloseCallback.Invoke();
            });

            closeButton.gameObject.GetComponent<PointerHandler>().onPointerDown.AddListener(() =>
            {
                AudioManager.Instance?.PlayButtonClick();
            });

            Hide();
        }

        public void Show(UnityAction onCloseCallback)
        {
            _onCloseCallback = onCloseCallback;
            gameObject.SetActive(true);
            AudioManager.Instance?.PlayPanelOpen(); // Play panel open sound
        }

        private void Hide()
        {
            AudioManager.Instance?.PlayPanelClose(); // Play panel close sound
            gameObject.SetActive(false);
        }

        private void PlayToggleAudioClip(bool audioEnabled)
        {
            // Use AudioManager for toggle sounds
            AudioManager.Instance?.PlayButtonClick();
        }

        private void ConfigureThemeToggle(Toggle themeToggle, Settings.ThemeType themeType)
        {
            themeToggle.isOn = Settings.Theme == themeType;
            themeToggle.onValueChanged.AddListener(toggleEnabled =>
            {
                Settings.Theme = themeType;
                if (toggleEnabled)
                {
                    PlayToggleAudioClip(true);
                }
            });
        }
    }
}
