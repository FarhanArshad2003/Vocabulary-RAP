using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Simple component to attach to UI Buttons for automatic click sound playback.
/// Add this script to any Button GameObject and it will automatically play the button click sound.
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonSound : MonoBehaviour
{
    [Header("Button Sound Settings")]
    [Tooltip("If enabled, plays sound automatically when button is clicked. If disabled, you must call PlayClick() manually.")]
    public bool playOnClick = true;
    
    private Button _button;
    
    private void Awake()
    {
        _button = GetComponent<Button>();
        
        if (_button == null)
        {
            Debug.LogError("UIButtonSound: No Button component found on " + gameObject.name);
            return;
        }
        
        // Subscribe to button click event if auto-play is enabled
        if (playOnClick)
        {
            _button.onClick.AddListener(PlayClick);
        }
    }
    
    private void OnDestroy()
    {
        // Clean up listener to prevent memory leaks
        if (_button != null && playOnClick)
        {
            _button.onClick.RemoveListener(PlayClick);
        }
    }
    
    /// <summary>
    /// Plays the button click sound.
    /// Can be called manually or automatically via button onClick event.
    /// </summary>
    public void PlayClick()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayButtonClick();
        }
        else
        {
            Debug.LogWarning("UIButtonSound: AudioManager instance not found. Make sure AudioManager exists in the scene.");
        }
    }
}

