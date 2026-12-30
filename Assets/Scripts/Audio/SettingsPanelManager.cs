using Tomino.Model;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages the settings panel with SFX toggle, Music toggle, and Volume slider.
/// Integrates with AudioManager and adds sounds to panel, buttons, and toggles.
/// </summary>
public class SettingsPanelManager : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("SFX Toggle component")]
    public Toggle sfxToggle;
    
    [Tooltip("Music Toggle component")]
    public Toggle musicToggle;
    
    [Tooltip("Volume Slider component")]
    public Slider volumeSlider;
    
    [Tooltip("Use Discover words toggle (for vocabulary gameplay quizzes)")]
    public Toggle useDiscoveredWordsToggle;
    
    [Header("Settings")]
    [Tooltip("Save settings to PlayerPrefs")]
    public bool saveToPlayerPrefs = true;
    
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
        
        // Setup Use Discover Words Toggle
        if (useDiscoveredWordsToggle != null)
        {
            useDiscoveredWordsToggle.onValueChanged.AddListener(OnUseDiscoveredWordsToggleChanged);
            // Add click sound to toggle
            AddToggleClickSound(useDiscoveredWordsToggle);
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
        
        // Update slider state based on both toggles
        UpdateSliderState();
        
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
            AudioManager.Instance.SetMusicVolume(0f);
            AudioManager.Instance.StopMusic();
        }
        
        // Update slider state based on both toggles
        UpdateSliderState();
        
        // Save to PlayerPrefs
        if (saveToPlayerPrefs)
        {
            PlayerPrefs.SetInt(MUSIC_ENABLED_KEY, isOn ? 1 : 0);
            PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, _savedMusicVolume);
            PlayerPrefs.Save();
        }
    }
    
    /// <summary>
    /// Called when "Use Discover words" toggle is changed.
    /// </summary>
    private void OnUseDiscoveredWordsToggleChanged(bool isOn)
    {
        if (!_initialized)
            return;
        
        // Update the Settings class (which handles PlayerPrefs internally)
        Settings.UseDiscoveredWords = isOn;
        
        Debug.Log($"Use Discover words setting changed to: {isOn}");
    }
    
    /// <summary>
    /// Called when volume slider value changes.
    /// </summary>
    private void OnVolumeSliderChanged(float value)
    {
        if (!_initialized || AudioManager.Instance == null)
            return;
        
        // Check toggle states
        bool sfxEnabled = sfxToggle != null && sfxToggle.isOn;
        bool musicEnabled = musicToggle != null && musicToggle.isOn;
        
        // If both are off, slider should be blocked (this shouldn't happen due to interactable check, but safety)
        if (!sfxEnabled && !musicEnabled)
        {
            AudioManager.Instance.SetSFXVolume(0f);
            AudioManager.Instance.SetMusicVolume(0f);
            return;
        }
        
        // Case 1: Both ON - slider controls both volumes
        if (sfxEnabled && musicEnabled)
        {
            AudioManager.Instance.AdjustVolume(value, value);
            _savedSFXVolume = value;
            _savedMusicVolume = value;
        }
        // Case 2: SFX OFF, Music ON - slider only controls Music, SFX stays at 0
        else if (!sfxEnabled && musicEnabled)
        {
            AudioManager.Instance.SetSFXVolume(0f);
            AudioManager.Instance.SetMusicVolume(value);
            _savedMusicVolume = value;
        }
        // Case 3: Music OFF, SFX ON - slider only controls SFX, Music stays at 0
        else if (sfxEnabled && !musicEnabled)
        {
            AudioManager.Instance.SetSFXVolume(value);
            AudioManager.Instance.SetMusicVolume(0f);
            _savedSFXVolume = value;
        }
        
        // Save to PlayerPrefs
        if (saveToPlayerPrefs)
        {
            if (sfxEnabled && musicEnabled)
            {
                PlayerPrefs.SetFloat(MASTER_VOLUME_KEY, value);
                PlayerPrefs.SetFloat(SFX_VOLUME_KEY, value);
                PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, value);
            }
            else if (!sfxEnabled && musicEnabled)
            {
                PlayerPrefs.SetFloat(MUSIC_VOLUME_KEY, value);
            }
            else if (sfxEnabled && !musicEnabled)
            {
                PlayerPrefs.SetFloat(SFX_VOLUME_KEY, value);
            }
            PlayerPrefs.Save();
        }
    }
    
    /// <summary>
    /// Updates slider interactability and value based on toggle states.
    /// </summary>
    private void UpdateSliderState()
    {
        if (volumeSlider == null)
            return;
        
        bool sfxEnabled = sfxToggle != null && sfxToggle.isOn;
        bool musicEnabled = musicToggle != null && musicToggle.isOn;
        
        // Temporarily remove listener to avoid triggering OnVolumeSliderChanged
        volumeSlider.onValueChanged.RemoveListener(OnVolumeSliderChanged);
        
        // If both are off, disable slider and set to 0
        if (!sfxEnabled && !musicEnabled)
        {
            volumeSlider.interactable = false;
            volumeSlider.value = 0f;
        }
        else
        {
            // Enable slider
            volumeSlider.interactable = true;
            
            // Set slider value based on which toggle is on
            if (sfxEnabled && musicEnabled)
            {
                // Both on - use the higher saved volume or average
                volumeSlider.value = Mathf.Max(_savedSFXVolume, _savedMusicVolume);
            }
            else if (sfxEnabled)
            {
                // Only SFX on - use saved SFX volume
                volumeSlider.value = _savedSFXVolume;
            }
            else if (musicEnabled)
            {
                // Only Music on - use saved Music volume
                volumeSlider.value = _savedMusicVolume;
            }
        }
        
        // Re-add listener
        volumeSlider.onValueChanged.AddListener(OnVolumeSliderChanged);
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
        
        // Load Use Discover words setting
        if (useDiscoveredWordsToggle != null)
        {
            useDiscoveredWordsToggle.isOn = Settings.UseDiscoveredWords;
        }
        
        // Apply to AudioManager
        if (AudioManager.Instance != null)
        {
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
                AudioManager.Instance.SetMusicVolume(0f);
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
            
            // Update slider state after applying volumes
            UpdateSliderState();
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
        
        _savedSFXVolume = AudioManager.Instance.sfxVolume;
        _savedMusicVolume = AudioManager.Instance.musicVolume;
        
        // Update slider state after loading
        UpdateSliderState();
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
        
        if (useDiscoveredWordsToggle != null)
        {
            useDiscoveredWordsToggle.onValueChanged.RemoveListener(OnUseDiscoveredWordsToggleChanged);
        }
    }
}

