using Tomino;
using Tomino.Input;
using Tomino.Model;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Manages the settings panel with SFX toggle, Music toggle, and Volume slider.
/// Integrates with AudioManager and adds sounds to panel, buttons, and toggles.
/// </summary>
public class PausePanelManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("SFX Toggle component")]
    public Toggle sfxToggle;

    [Tooltip("Music Toggle component")]
    public Toggle musicToggle;

    [Tooltip("Volume Slider component")]
    public Slider volumeSlider;

    [Header("Settings")]
    [Tooltip("Save settings to PlayerPrefs")]
    public bool saveToPlayerPrefs = true;

    public GameObject boardContainer;
    

    // PlayerPrefs keys
    private const string SFX_ENABLED_KEY = "audio.sfx.enabled";
    private const string MUSIC_ENABLED_KEY = "audio.music.enabled";
    private const string SFX_VOLUME_KEY = "audio.sfx.volume";
    private const string MUSIC_VOLUME_KEY = "audio.music.volume";
    private const string MASTER_VOLUME_KEY = "audio.master.volume";

    private bool _initialized = false;
    private float _savedSFXVolume = 1f;
    private float _savedMusicVolume = 0.7f;

    
    private void Awake()
    {
        // Load saved settings
        if (saveToPlayerPrefs)
        {
            LoadSettings();
        }
        else
        {
            LoadFromAudioManager();
        }

        SetupListeners();
        _initialized = true;
    }

    private void OnEnable()
    {
        // Play panel open sound when panel is enabled
        AudioManager.Instance?.PlayPanelOpen();
    }

    private void OnDisable()
    {
        // Play panel close sound when panel is disabled
        AudioManager.Instance?.PlayPanelClose();
    }

    private void SetupListeners()
    {
        // Setup SFX Toggle
        if (sfxToggle != null)
        {
            sfxToggle.onValueChanged.AddListener(OnSFXToggleChanged);
            // Add click sound to toggle
            AddToggleClickSound(sfxToggle);
        }

        // Setup Music Toggle
        if (musicToggle != null)
        {
            musicToggle.onValueChanged.AddListener(OnMusicToggleChanged);
            // Add click sound to toggle
            AddToggleClickSound(musicToggle);
        }

        // Setup Volume Slider
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
        }

        // Automatically add button click sounds to all buttons in the panel
        AddButtonSoundsToPanel();
    }

    /// <summary>
    /// Automatically finds all buttons in the panel and adds click sounds.
    /// </summary>
    private void AddButtonSoundsToPanel()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        foreach (Button button in buttons)
        {
            // Skip if already has UIButtonSound component
            if (button.GetComponent<UIButtonSound>() != null)
                continue;

            // Add click sound listener
            button.onClick.AddListener(() => {
                AudioManager.Instance?.PlayButtonClick();
            });
        }
    }

    /// <summary>
    /// Adds click sound to a toggle (same as button click).
    /// </summary>
    private void AddToggleClickSound(Toggle toggle)
    {
        // Add click sound on value change
        toggle.onValueChanged.AddListener((value) => {
            AudioManager.Instance?.PlayButtonClick();
        });
    }

    /// <summary>
    /// Called when SFX toggle is changed.
    /// </summary>
    private void OnSFXToggleChanged(bool isOn)
    {
        if (!_initialized || AudioManager.Instance == null)
            return;

        if (isOn)
        {
            // Restore SFX volume
            AudioManager.Instance.SetSFXVolume(_savedSFXVolume);
        }
        else
        {
            // Save current volume and mute
            _savedSFXVolume = AudioManager.Instance.sfxVolume;
            AudioManager.Instance.SetSFXVolume(0f);
        }

        // Save to PlayerPrefs
        if (saveToPlayerPrefs)
        {
            PlayerPrefs.SetInt(SFX_ENABLED_KEY, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, _savedSFXVolume);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Called when Music toggle is changed.
    /// </summary>
    private void OnMusicToggleChanged(bool isOn)
    {
        if (!_initialized || AudioManager.Instance == null)
            return;

        if (isOn)
        {
            // Restore music volume and play
            AudioManager.Instance.SetMusicVolume(_savedMusicVolume);
            if (AudioManager.Instance.backgroundMusicClip != null)
            {
                AudioManager.Instance.PlayMusic(AudioManager.Instance.backgroundMusicClip, true);
            }
        }
        else
        {
            // Save current volume and stop
            _savedMusicVolume = AudioManager.Instance.musicVolume;
            AudioManager.Instance.StopMusic();
        }

        // Save to PlayerPrefs
        if (saveToPlayerPrefs)
        {
            PlayerPrefs.SetInt(MUSIC_ENABLED_KEY, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, _savedMusicVolume);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Called when volume slider value changes.
    /// </summary>
    private void OnVolumeSliderChanged(float value)
    {
        if (!_initialized || AudioManager.Instance == null)
            return;

        // Update both SFX and Music volumes with slider value
        AudioManager.Instance.AdjustVolume(value, value);

        // Update saved volumes
        _savedSFXVolume = value;
        _savedMusicVolume = value;

        // Save to PlayerPrefs
        if (saveToPlayerPrefs)
        {
            PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, value);
            PlayerPrefs.SetFloat(SFX_VOLUME_KEY, value);
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, value);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Loads settings from PlayerPrefs.
    /// </summary>
    private void LoadSettings()
    {
        // Load SFX enabled state
        bool sfxEnabled = PlayerPrefs.GetInt(SFX_ENABLED_KEY, 1) == 1;
        if (sfxToggle != null)
        {
            sfxToggle.isOn = sfxEnabled;
        }

        // Load Music enabled state
        bool musicEnabled = PlayerPrefs.GetInt(MUSIC_ENABLED_KEY, 1) == 1;
        if (musicToggle != null)
        {
            musicToggle.isOn = musicEnabled;
        }

        // Load volumes
        _savedSFXVolume = PlayerPrefs.GetFloat(SFX_VOLUME_KEY, 1f);
        _savedMusicVolume = PlayerPrefs.GetFloat(MUSIC_VOLUME_KEY, 0.7f);
        float masterVolume = PlayerPrefs.GetFloat(MASTER_VOLUME_KEY, 1f);

        // Apply to AudioManager
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.AdjustVolume(masterVolume, masterVolume);

            // Set volume slider
            if (volumeSlider != null)
            {
                volumeSlider.value = masterVolume;
            }

            // Apply enabled states
            if (!sfxEnabled)
            {
                AudioManager.Instance.SetSFXVolume(0f);
            }
            else
            {
                AudioManager.Instance.SetSFXVolume(_savedSFXVolume);
            }

            if (!musicEnabled)
            {
                AudioManager.Instance.StopMusic();
            }
            else
            {
                AudioManager.Instance.SetMusicVolume(_savedMusicVolume);
                if (AudioManager.Instance.backgroundMusicClip != null)
                {
                    AudioManager.Instance.PlayMusic(AudioManager.Instance.backgroundMusicClip, true);
                }
            }
        }
    }

    /// <summary>
    /// Loads current values from AudioManager (used when not saving to PlayerPrefs).
    /// </summary>
    private void LoadFromAudioManager()
    {
        if (AudioManager.Instance == null)
            return;

        // Set toggles based on current volumes
        if (sfxToggle != null)
        {
            sfxToggle.isOn = AudioManager.Instance.sfxVolume > 0f;
        }

        if (musicToggle != null)
        {
            bool musicPlaying = AudioManager.Instance.backgroundMusicClip != null &&
                               AudioManager.Instance.musicVolume > 0f;
            musicToggle.isOn = musicPlaying;
        }

        // Set volume slider
        if (volumeSlider != null)
        {
            volumeSlider.value = AudioManager.Instance.musicVolume;
        }

        _savedSFXVolume = AudioManager.Instance.sfxVolume;
        _savedMusicVolume = AudioManager.Instance.musicVolume;
    }

    private void OnDestroy()
    {
        // Clean up listeners
        if (sfxToggle != null)
        {
            sfxToggle.onValueChanged.RemoveListener(OnSFXToggleChanged);
        }

        if (musicToggle != null)
        {
            musicToggle.onValueChanged.RemoveListener(OnMusicToggleChanged);
        }

        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
        }
    }
    public void ResumeGameplay()
    {
        boardContainer.SetActive(true);
        Game.game_Instance.Resume();
        gameObject.SetActive(false);
    }
    public void Replay()
    {
        //boardContainer.SetActive(true);
        SceneManager.LoadScene("Gameplay");
    }
    public void Mainmenu()
    {
        //boardContainer.SetActive(true);
        SceneManager.LoadScene("MainMenu");
    }

}

