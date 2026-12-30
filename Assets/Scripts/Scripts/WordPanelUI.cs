using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vocabulary;

public class WordPanelUI : MonoBehaviour
{
    [Header("UI References")]
    public TextMeshProUGUI wordText;
    public TextMeshProUGUI partOfSpeechText;
    public TextMeshProUGUI definationText;
    public TextMeshProUGUI synonymsText;
    public TextMeshProUGUI antonymsText;
    public TextMeshProUGUI sentenceText;

    public GameObject panel;

    [Header("Buttons")]
    public Button prevButton;
    public Button nextButton;
    
    [Header("Paper Fold Animation")]
    [Tooltip("Duration of the fold/unfold animation in seconds")]
    [SerializeField] private float animationDuration = 0.6f;
    [Tooltip("Use easing for smoother animation")]
    [SerializeField] private bool useEasing = true;

    private List<WordData> shownWords = new List<WordData>();
    private int currentIndex = -1;
    private bool _isAnimating;
    private RectTransform _panelRectTransform;
    private CanvasGroup _panelCanvasGroup;

    private void Awake()
    {
        // Get panel components for animation
        if (panel != null)
        {
            _panelRectTransform = panel.GetComponent<RectTransform>();
            _panelCanvasGroup = panel.GetComponent<CanvasGroup>();
            
            // Add CanvasGroup if not present (needed for fade)
            if (_panelCanvasGroup == null)
            {
                _panelCanvasGroup = panel.AddComponent<CanvasGroup>();
            }
        }
    }

    private void Start()
    {
        // Disable prev at start
        prevButton.interactable = false;

    }

    // -------------------------------
    // NEXT BUTTON
    // -------------------------------
    public void ShowNextWord()
    {
        // If next index exists in history -> show it
        if (currentIndex + 1 < shownWords.Count)
        {
            currentIndex++;
            UpdateUI(shownWords[currentIndex]);
        }
        else
        {
            // Otherwise get new random word
            WordData wd = DictionaryManager.Instance.GetRandomWord();

            if (wd == null)
            {
                Debug.LogError("No word found!");
                return;
            }

            shownWords.Add(wd);
            currentIndex = shownWords.Count - 1;

            UpdateUI(wd);
        }

        prevButton.interactable = currentIndex > 0;
    }

    // -------------------------------
    // PREVIOUS BUTTON
    // -------------------------------
    public void ShowPrevWord()
    {
        if (currentIndex <= 0) return;

        currentIndex--;
        UpdateUI(shownWords[currentIndex]);

        prevButton.interactable = currentIndex > 0;
    }

    // -------------------------------
    // UPDATE UI
    // -------------------------------
    private void UpdateUI(WordData wd)
    {
        wordText.text = wd.word;
        partOfSpeechText.text = wd.part_of_speech ?? "";
        definationText.text = wd.definition;
        synonymsText.text = string.Join(", ", wd.synonyms);
        antonymsText.text = string.Join(", ", wd.antonyms);
        sentenceText.text = wd.sentence;
    }
    
    /// <summary>
    /// Shows the panel with unfold animation.
    /// </summary>
    private void ShowPanelAnimated()
    {
        if (_isAnimating) return;
        
        panel.SetActive(true);
        AudioManager.Instance?.PlayPanelOpen();
        StartCoroutine(PlayUnfoldAnimation());
    }

    /// <summary>
    /// Hides the panel with fold animation.
    /// </summary>
    public void HidePanel()
    {
        if (_isAnimating) return;
        
        AudioManager.Instance?.PlayPanelClose();
        StartCoroutine(PlayFoldAnimation(() =>
        {
            HidePanelImmediate();
        }));
    }
    
    /// <summary>
    /// Immediately hides the panel without animation.
    /// </summary>
    private void HidePanelImmediate()
    {
        panel.SetActive(false);
        
        // Reset transform for next show
        if (_panelRectTransform != null)
        {
            _panelRectTransform.localScale = Vector3.one;
            _panelRectTransform.localEulerAngles = Vector3.zero;
        }
        if (_panelCanvasGroup != null)
        {
            _panelCanvasGroup.alpha = 1f;
        }
    }
    
    public void OpenWordPanelFromMenu()
    {
        List<GameObject> wordList = transform.GetComponent<MainmenuManager>().wordList;
        GameObject wordLabHolder = transform.GetComponent<MainmenuManager>().wordLabHolder;
        foreach (Transform child in wordLabHolder.transform)
            {
                wordList.Add(child.gameObject);
            }
        wordLabHolder.transform.position = new Vector3(0, -6.103516e-05f, 0);
        ShowNextWord();            // load first random word
        ShowPanelAnimated();       // show UI panel with animation
    }
    
    // ====================================
    // PAPER FOLD ANIMATION
    // ====================================
    
    /// <summary>
    /// Plays the paper unfold animation (panel appearing).
    /// </summary>
    private IEnumerator PlayUnfoldAnimation()
    {
        if (_panelRectTransform == null)
            yield break;
            
        _isAnimating = true;
        
        float elapsed = 0f;
        Vector3 startScale = new Vector3(1f, 0f, 1f); // Folded
        Vector3 endScale = Vector3.one; // Unfolded
        
        Vector3 startRotation = new Vector3(90f, 0f, 0f); // Folded back
        Vector3 endRotation = Vector3.zero; // Flat
        
        // Set initial state
        _panelRectTransform.localScale = startScale;
        _panelRectTransform.localEulerAngles = startRotation;
        if (_panelCanvasGroup != null)
            _panelCanvasGroup.alpha = 0f;
        
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / animationDuration;
            
            if (useEasing)
                t = EaseOutBack(t);
            
            _panelRectTransform.localScale = Vector3.Lerp(startScale, endScale, t);
            _panelRectTransform.localEulerAngles = Vector3.Lerp(startRotation, endRotation, t);
            
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = t;
            
            yield return null;
        }
        
        // Ensure final state
        _panelRectTransform.localScale = endScale;
        _panelRectTransform.localEulerAngles = endRotation;
        if (_panelCanvasGroup != null)
            _panelCanvasGroup.alpha = 1f;
        
        _isAnimating = false;
    }
    
    /// <summary>
    /// Plays the paper fold animation (panel disappearing).
    /// </summary>
    private IEnumerator PlayFoldAnimation(System.Action onComplete)
    {
        if (_panelRectTransform == null)
        {
            onComplete?.Invoke();
            yield break;
        }
            
        _isAnimating = true;
        
        float elapsed = 0f;
        Vector3 startScale = Vector3.one; // Unfolded
        Vector3 endScale = new Vector3(1f, 0f, 1f); // Folded
        
        Vector3 startRotation = Vector3.zero; // Flat
        Vector3 endRotation = new Vector3(-90f, 0f, 0f); // Folding away
        
        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = elapsed / animationDuration;
            
            if (useEasing)
                t = EaseInBack(t);
            
            _panelRectTransform.localScale = Vector3.Lerp(startScale, endScale, t);
            _panelRectTransform.localEulerAngles = Vector3.Lerp(startRotation, endRotation, t);
            
            if (_panelCanvasGroup != null)
                _panelCanvasGroup.alpha = 1f - t;
            
            yield return null;
        }
        
        // Ensure final state
        _panelRectTransform.localScale = endScale;
        _panelRectTransform.localEulerAngles = endRotation;
        if (_panelCanvasGroup != null)
            _panelCanvasGroup.alpha = 0f;
        
        _isAnimating = false;
        onComplete?.Invoke();
    }
    
    private float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    
    private float EaseInBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return c3 * t * t * t - c1 * t * t;
    }
}

