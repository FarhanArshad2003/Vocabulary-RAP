using System.Collections;
using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class UISlideFromRightTween : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool useUnscaledTime = true;
    [SerializeField] private float duration = 0.45f;
    [SerializeField] private float delay = 0f;
    [SerializeField] private Ease ease = Ease.OutCubic;

    [Header("Start Position")]
    [SerializeField] private float extraOffset = 150f;

    [Header("Result panel (optional)")]
    [Tooltip("When true: OnEnable does not auto-play. Use RunResultPanelShowStayHide from code — slide in, stay, slide out, then deactivate panel root.")]
    [SerializeField] private bool resultPanelBehavior;
    [SerializeField] private float slideOutDuration = 0.28f;

    private RectTransform _rectTransform;
    private Vector2 _targetAnchoredPos;
    private Tween _activeTween;

    public bool ResultPanelBehavior => resultPanelBehavior;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _targetAnchoredPos = _rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        if (resultPanelBehavior)
            return;

        if (playOnEnable)
            PlayIn();
    }

    private void OnDisable()
    {
        KillTween();
    }

    /// <summary>
    /// Result panel flow: activate <paramref name="panelRoot"/>, slide in from right, wait <paramref name="staySeconds"/>, slide out to the right, then deactivate <paramref name="panelRoot"/>.
    /// </summary>
    public IEnumerator RunResultPanelShowStayHide(float staySeconds, GameObject panelRoot)
    {
        if (panelRoot == null)
            panelRoot = gameObject;

        panelRoot.SetActive(true);
        yield return null;

        PlayIn();
        if (_activeTween != null && _activeTween.IsActive())
            yield return _activeTween.WaitForCompletion();

        float stay = Mathf.Max(0f, staySeconds);
        if (stay > 0f)
        {
            if (useUnscaledTime)
                yield return new WaitForSecondsRealtime(stay);
            else
                yield return new WaitForSeconds(stay);
        }

        PlayOutRight(slideOutDuration);
        if (_activeTween != null && _activeTween.IsActive())
            yield return _activeTween.WaitForCompletion();

        panelRoot.SetActive(false);
    }

    public void PlayIn()
    {
        if (_rectTransform == null)
        {
            _rectTransform = GetComponent<RectTransform>();
        }
        if(AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySqueezeSound();
        }
        Vector2 startPos = _targetAnchoredPos;
        startPos.x += GetSlideDistance();
        _rectTransform.anchoredPosition = startPos;

        KillTween();
        _activeTween = _rectTransform
            .DOAnchorPos(_targetAnchoredPos, duration)
            .SetEase(ease)
            .SetDelay(delay)
            .SetUpdate(useUnscaledTime);
    }

    public void PlayOutRight(float outDuration = 0.25f)
    {
        if (_rectTransform == null)
        {
            _rectTransform = GetComponent<RectTransform>();
        }

        Vector2 endPos = _targetAnchoredPos;
        endPos.x += GetSlideDistance();

        KillTween();
        _activeTween = _rectTransform
            .DOAnchorPos(endPos, outDuration)
            .SetEase(Ease.InCubic)
            .SetUpdate(useUnscaledTime);
    }

    private float GetSlideDistance()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        RectTransform canvasRect = rootCanvas != null ? rootCanvas.GetComponent<RectTransform>() : null;
        float canvasWidth = canvasRect != null ? canvasRect.rect.width : Screen.width;
        return canvasWidth + _rectTransform.rect.width + extraOffset;
    }

    private void KillTween()
    {
        if (_activeTween != null && _activeTween.IsActive())
        {
            _activeTween.Kill();
        }
        _activeTween = null;
    }
}
