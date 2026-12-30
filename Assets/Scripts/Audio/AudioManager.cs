using UnityEngine;
using System.Collections;

/// <summary>
/// Singleton AudioManager that handles all SFX and Background Music for the game.
/// Automatically creates AudioSources at runtime and provides easy-to-use methods for playing sounds.
/// </summary>
public class AudioManager : MonoBehaviour
{
    #region Singleton Pattern
    
    public  static AudioManager Instance;
    
    
    #endregion
    
    #region Inspector Fields - SFX Clips
    
    [Header("=== SFX Clips ===")]
    [Space(5)]
    [Tooltip("Sound played when rotating a Tetris piece")]
    public AudioClip rotateSFX;
    
    [Tooltip("Sound played when moving a piece left or right")]
    public AudioClip moveLeftRightSFX;
    
    [Tooltip("Sound played when a block lands on the board")]
    public AudioClip blockLandingSFX;
    
    [Tooltip("Sound played when changing block shape")]
    public AudioClip blockShapeChangeSFX;
    
    [Tooltip("Sound played when a line is cleared")]
    public AudioClip lineClearSFX;
    
    [Tooltip("Sound played during line remove animation")]
    public AudioClip lineRemoveAnimationSFX;
    
    [Tooltip("Sound played when opening a panel")]
    public AudioClip panelOpenSFX;
    
    [Tooltip("Sound played when closing a panel")]
    public AudioClip panelCloseSFX;
    
    [Tooltip("Sound played when clicking a button")]
    public AudioClip buttonClickSFX;
    [Tooltip("Sound played when clicking a calender button")]
    public AudioClip calenderButtonSFX;
    [Tooltip("Sound played when clicking a Shoot button")]
    public AudioClip ShootbuttonClickSFX;
    [Tooltip("Sound played when missile hits a target")]
    public AudioClip missileHitSFX;
    [Tooltip("Sound played when game win")]
    public AudioClip winSFX;
    [Tooltip("Sound played when lose the game")]
    public AudioClip loseSFX;
    [Tooltip("Sound played when particle effect occurs")]
    public AudioClip particlesSFX;
    [Tooltip("Sound played when particle effect occurs")]
    public AudioClip particlesloseSFX;
    [Tooltip("Sound played when panel opens")]
    public AudioClip squeezeSFX;
    [Tooltip("Sound played when lose life")]
    public AudioClip loselifeSFX;
    [Tooltip("Sound played when the 3-streak celebration animation plays")]
    public AudioClip streakSound;
    [Tooltip("Sound played when collect coin animation play")]
    public AudioClip collectCoinSFX;
    [Tooltip("Sound played when correct panel show")]
    public AudioClip correctPanelSFX;
    [Tooltip("Sound played when gameover panel show")]
    public AudioClip gameoverPanelSFX;
    #endregion

    #region Inspector Fields - Music

    [Header("=== Background Music ===")]
    [Space(5)]
    [Tooltip("Background music clip that plays during gameplay")]
    public AudioClip backgroundMusicClip;
    
    #endregion
    
    #region Inspector Fields - Volume Settings
    
    [Header("=== Volume Settings ===")]
    [Space(5)]
    [Range(0f, 1f)]
    [Tooltip("Master volume for background music (0 = silent, 1 = full volume)")]
    public float musicVolume = 0.7f;
    
    [Range(0f, 1f)]
    [Tooltip("Master volume for sound effects (0 = silent, 1 = full volume)")]
    public float sfxVolume = 1f;
    
    #endregion
    
    #region Inspector Fields - Fade Settings (Optional)
    
    [Header("=== Music Fade Settings (Optional) ===")]
    [Space(5)]
    [Tooltip("Enable smooth fade-in/fade-out for background music")]
    public bool enableMusicFade = true;
    
    [Tooltip("Duration of fade-in/fade-out in seconds")]
    [Range(0.1f, 3f)]
    public float fadeDuration = 1f;
    
    #endregion
    
    #region Private Fields
    
    private AudioSource _sfxAudioSource;
    private AudioSource _musicAudioSource;
    private Coroutine _musicFadeCoroutine;
    
    #endregion
    
    #region Unity Lifecycle
    
    private void Awake()
    {
       if(Instance == null)
       {
        Instance = this;
        DontDestroyOnLoad(gameObject);
       }
       else
       {
        Destroy(gameObject);
       }
        
        // Create AudioSources at runtime
        SetupAudioSources();
    }
    
    private void Start()
    {
        // Auto-play background music if clip is assigned
        if (backgroundMusicClip != null)
        {
            PlayMusic(backgroundMusicClip, true);
        }
    }
    
    #endregion
    
    #region AudioSource Setup
    
    /// <summary>
    /// Creates and configures the two AudioSources (SFX and Music) at runtime.
    /// </summary>
    private void SetupAudioSources()
    {
        // Create SFX AudioSource
        _sfxAudioSource = gameObject.AddComponent<AudioSource>();
        _sfxAudioSource.playOnAwake = false;
        _sfxAudioSource.loop = false;
        _sfxAudioSource.volume = sfxVolume;
        
        // Create Music AudioSource
        _musicAudioSource = gameObject.AddComponent<AudioSource>();
        _musicAudioSource.playOnAwake = false;
        _musicAudioSource.loop = true; // Music typically loops
        _musicAudioSource.volume = musicVolume;
    }
    
    #endregion
    
    #region Public SFX Methods
    
    /// <summary>
    /// Plays a single SFX clip.
    /// </summary>
    /// <param name="clip">The AudioClip to play</param>
    public void PlaySFX(AudioClip clip)
    {
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: Attempted to play null AudioClip");
            return;
        }
        
        if (_sfxAudioSource == null)
        {
            Debug.LogError("AudioManager: SFX AudioSource is null!");
            return;
        }
        
        _sfxAudioSource.PlayOneShot(clip, sfxVolume);
    }

    /// <summary>Stops the SFX channel (cuts off game over / panel one-shots still playing).</summary>
    public void StopSFX()
    {
        if (_sfxAudioSource != null)
            _sfxAudioSource.Stop();
    }
    
    /// <summary>
    /// Plays a random SFX clip from an array.
    /// Useful for variety (e.g., multiple button click sounds).
    /// </summary>
    /// <param name="clips">Array of AudioClips to choose from</param>
    public void PlayRandomSFX(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0)
        {
            Debug.LogWarning("AudioManager: Attempted to play from empty or null clips array");
            return;
        }
        
        // Filter out null clips
        System.Collections.Generic.List<AudioClip> validClips = new System.Collections.Generic.List<AudioClip>();
        foreach (AudioClip clip in clips)
        {
            if (clip != null)
            {
                validClips.Add(clip);
            }
        }
        
        if (validClips.Count == 0)
        {
            Debug.LogWarning("AudioManager: No valid clips in array");
            return;
        }
        
        AudioClip randomClip = validClips[Random.Range(0, validClips.Count)];
        PlaySFX(randomClip);
    }
    
    #endregion
    
    #region Public Music Methods
    
    /// <summary>
    /// Plays background music with optional looping.
    /// </summary>
    /// <param name="clip">The AudioClip to play as background music</param>
    /// <param name="loop">Whether the music should loop (default: true)</param>
    public void PlayMusic(AudioClip clip, bool loop = true)
    {
        if (clip == null)
        {
            Debug.LogWarning("AudioManager: Attempted to play null music clip");
            return;
        }
        
        if (_musicAudioSource == null)
        {
            Debug.LogError("AudioManager: Music AudioSource is null!");
            return;
        }
        
        // Stop any existing fade coroutine
        if (_musicFadeCoroutine != null)
        {
            StopCoroutine(_musicFadeCoroutine);
        }
        
        // If music is already playing the same clip, don't restart
        if (_musicAudioSource.isPlaying && _musicAudioSource.clip == clip)
        {
            return;
        }
        
        _musicAudioSource.clip = clip;
        _musicAudioSource.loop = loop;
        
        if (enableMusicFade && _musicAudioSource.isPlaying)
        {
            // Fade out current music, then fade in new music
            _musicFadeCoroutine = StartCoroutine(FadeOutAndPlayNewMusic(clip, loop));
        }
        else
        {
            // Play immediately
            if (enableMusicFade)
            {
                _musicFadeCoroutine = StartCoroutine(FadeInMusic());
            }
            else
            {
                _musicAudioSource.volume = musicVolume;
                _musicAudioSource.Play();
            }
        }
    }
    
    /// <summary>
    /// Stops the currently playing background music.
    /// </summary>
    public void StopMusic()
    {
        if (_musicAudioSource == null)
        {
            Debug.LogWarning("AudioManager: Music AudioSource is null");
            return;
        }
        
        if (enableMusicFade)
        {
            if (_musicFadeCoroutine != null)
            {
                StopCoroutine(_musicFadeCoroutine);
            }
            _musicFadeCoroutine = StartCoroutine(FadeOutMusic());
        }
        else
        {
            _musicAudioSource.Stop();
        }
    }
    
    #endregion
    
    #region Public Volume Control Methods
    
    /// <summary>
    /// Adjusts the volume for both music and SFX.
    /// </summary>
    /// <param name="musicVol">New music volume (0-1)</param>
    /// <param name="sfxVol">New SFX volume (0-1)</param>
    public void AdjustVolume(float musicVol, float sfxVol)
    {
        musicVolume = Mathf.Clamp01(musicVol);
        sfxVolume = Mathf.Clamp01(sfxVol);
        
        if (_musicAudioSource != null)
        {
            _musicAudioSource.volume = musicVolume;
        }
        
        if (_sfxAudioSource != null)
        {
            _sfxAudioSource.volume = sfxVolume;
        }
    }
    
    /// <summary>
    /// Sets only the music volume.
    /// </summary>
    /// <param name="volume">New music volume (0-1)</param>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        if (_musicAudioSource != null)
        {
            _musicAudioSource.volume = musicVolume;
        }
    }
    
    /// <summary>
    /// Sets only the SFX volume.
    /// </summary>
    /// <param name="volume">New SFX volume (0-1)</param>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        if (_sfxAudioSource != null)
        {
            _sfxAudioSource.volume = sfxVolume;
        }
    }
    
    #endregion
    
    #region Convenience Methods - Specific Game Sounds
    
    /// <summary>
    /// Plays the rotation sound effect.
    /// </summary>
    public void PlayRotateSound()
    {
        PlaySFX(rotateSFX);
    }
    
    /// <summary>
    /// Plays the move left/right sound effect.
    /// </summary>
    public void PlayMoveSound()
    {
        PlaySFX(moveLeftRightSFX);
    }
    
    /// <summary>
    /// Plays the block drop/landing sound effect.
    /// </summary>
    public void PlayDropSound()
    {
        PlaySFX(blockLandingSFX);
    }
    
    /// <summary>
    /// Plays the block shape change sound effect.
    /// </summary>
    public void PlayShapeChangeSound()
    {
        PlaySFX(blockShapeChangeSFX);
    }
    
    /// <summary>
    /// Plays the line clear sound effect.
    /// </summary>
    public void PlayLineClearSound()
    {
        PlaySFX(lineClearSFX);
    }
    
    /// <summary>
    /// Plays the line remove animation sound effect.
    /// </summary>
    public void PlayLineRemoveAnimationSound()
    {
        PlaySFX(lineRemoveAnimationSFX);
    }
    
    /// <summary>
    /// Plays the panel open sound effect.
    /// </summary>
    public void PlayPanelOpen()
    {
        PlaySFX(panelOpenSFX);
    }
    
    /// <summary>
    /// Plays the panel close sound effect.
    /// </summary>
    public void PlayPanelClose()
    {
        PlaySFX(panelCloseSFX);
    }
    
    /// <summary>
    /// Plays the button click sound effect.
    /// </summary>
    public void PlayButtonClick()
    {
        PlaySFX(buttonClickSFX);
    }
    public void PlayCalenderButtonClick()
    {
        PlaySFX(calenderButtonSFX);
    }
    public void PlayShootButtonClick()
    {
        PlaySFX(ShootbuttonClickSFX);
    }
    public void PlayMissileHit()
    {
        PlaySFX(missileHitSFX);
    }

    public void PlayWinSound()
    {
        PlaySFX(winSFX);
    }
    public void PlayLoseSound()
    {
        PlaySFX(loseSFX);
    }

    public void PlayParticlesSound()
    {
        PlaySFX(particlesSFX);
    }

    public void PlaySqueezeSound()
    {
        PlaySFX(squeezeSFX);
    }
    public void PlayLoseLifeSound()
    {
        PlaySFX(loselifeSFX);
    }
    public void PlayStreakSound()
    {
        PlaySFX(streakSound);
    }
    public void PlayCollectCoinSound()
    {
        PlaySFX(collectCoinSFX);
    }
    public void PlayCorrectPanelSound()
    {
        PlaySFX(correctPanelSFX);
    }
    public void PlayGameoverPanelSound()
    {
        PlaySFX(gameoverPanelSFX);
    }
    #endregion

    #region Music Fade Coroutines

    /// <summary>
    /// Fades in the background music from 0 to target volume.
    /// </summary>
    private IEnumerator FadeInMusic()
    {
        _musicAudioSource.volume = 0f;
        _musicAudioSource.Play();
        
        float elapsedTime = 0f;
        
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            _musicAudioSource.volume = Mathf.Lerp(0f, musicVolume, elapsedTime / fadeDuration);
            yield return null;
        }
        
        _musicAudioSource.volume = musicVolume;
        _musicFadeCoroutine = null;
    }
    
    /// <summary>
    /// Fades out the background music from current volume to 0.
    /// </summary>
    private IEnumerator FadeOutMusic()
    {
        float startVolume = _musicAudioSource.volume;
        float elapsedTime = 0f;
        
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            _musicAudioSource.volume = Mathf.Lerp(startVolume, 0f, elapsedTime / fadeDuration);
            yield return null;
        }
        
        _musicAudioSource.volume = 0f;
        _musicAudioSource.Stop();
        _musicFadeCoroutine = null;
    }
    
    /// <summary>
    /// Fades out current music, then fades in new music.
    /// </summary>
    private IEnumerator FadeOutAndPlayNewMusic(AudioClip newClip, bool loop)
    {
        // Fade out current music
        float startVolume = _musicAudioSource.volume;
        float elapsedTime = 0f;
        
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            _musicAudioSource.volume = Mathf.Lerp(startVolume, 0f, elapsedTime / fadeDuration);
            yield return null;
        }
        
        _musicAudioSource.Stop();
        _musicAudioSource.clip = newClip;
        _musicAudioSource.loop = loop;
        
        // Fade in new music
        _musicAudioSource.volume = 0f;
        _musicAudioSource.Play();
        elapsedTime = 0f;
        
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            _musicAudioSource.volume = Mathf.Lerp(0f, musicVolume, elapsedTime / fadeDuration);
            yield return null;
        }
        
        _musicAudioSource.volume = musicVolume;
        _musicFadeCoroutine = null;
    }
    
    #endregion
}

