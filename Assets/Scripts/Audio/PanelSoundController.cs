using UnityEngine;

/// <summary>
/// Component to attach to UI Panels for automatic open/close sound playback.
/// Add this script to any Panel GameObject and call OpenPanel() / ClosePanel() methods.
/// </summary>
public class PanelSoundController : MonoBehaviour
{
    [Header("Panel Sound Settings")]
    [Tooltip("If enabled, automatically plays sounds when panel is enabled/disabled")]
    public bool playOnStateChange = true;
    
    private bool _wasActiveLastFrame;
    
    private void Start()
    {
        _wasActiveLastFrame = gameObject.activeSelf;
    }
    
    private void Update()
    {
        if (playOnStateChange)
        {
            bool isCurrentlyActive = gameObject.activeSelf;
            
            // Panel was just opened
            if (isCurrentlyActive && !_wasActiveLastFrame)
            {
                OpenPanel();
            }
            // Panel was just closed
            else if (!isCurrentlyActive && _wasActiveLastFrame)
            {
                ClosePanel();
            }
            
            _wasActiveLastFrame = isCurrentlyActive;
        }
    }
    
    /// <summary>
    /// Opens the panel and plays the open sound.
    /// Call this method when showing a panel.
    /// </summary>
    public void OpenPanel()
    {
        gameObject.SetActive(true);
        
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPanelOpen();
        }
    }
    
    /// <summary>
    /// Closes the panel and plays the close sound.
    /// Call this method when hiding a panel.
    /// </summary>
    public void ClosePanel()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPanelClose();
        }
        
        gameObject.SetActive(false);
    }
}

