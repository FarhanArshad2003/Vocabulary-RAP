using System.Collections;
using DG.Tweening;
using UnityEngine;

/// <summary>
/// Slides a <see cref="RectTransform"/> off-screen (e.g. result headline) before the panel is turned off.
/// Call <see cref="PlaySlideOut"/> or yield <see cref="SlideOutThenDeactivate"/> from a coroutine.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UISlideOutTween : MonoBehaviour
{
    public enum SlideDirection
    {
        Right,
        Left,
        Up,
        Down
    }

    [Header("Animation")]
    [SerializeField] private bool useUnscaledTime = true;
    [SerializeField] private float duration = 0.35f;
    [SerializeField] private Ease ease = Ease.InCubic;
    [SerializeField] private SlideDirection slideDirection = SlideDirection.Right;

    [Header("Distance")]
    [SerializeField] private float extraOffset = 150f;
    [Tooltip("When the panel is shown again, snap back to the anchored position from the first Awake.")]
    [SerializeField] private bool resetToRestOnEnable = true;

    private RectTransform _rectTransform;
    private Vector2 _restAnchoredPosition;
    private Tween _activeTween;

    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
        _restAnchoredPosition = _rectTransform.anchoredPosition;
    }

    private void OnEnable()
    {
        if (!resetToRestOnEnable || _rectTransform == null)
            return;

        KillTween();
        _rectTransform.anchoredPosition = _restAnchoredPosition;
    }

    private void OnDisable()
    {
        KillTween();
    }

    /// <summary>Slides from current anchored position off-screen in <see cref="slideDirection"/>.</summary>
    public void PlaySlideOut()
    {
        if (_rectTransform == null)
            _rectTransform = GetComponent<RectTransform>();

        Vector2 start = _rectTransform.anchoredPosition;
        Vector2 end = start + GetSlideDelta();

        KillTween();
        _activeTween = _rectTransform
            .DOAnchorPos(end, Mathf.Max(0.01f, duration))
            .SetEase(ease)
            .SetUpdate(useUnscaledTime);
    }

    /// <summary>Waits until the slide-out tween completes (no-op if nothing playing).</summary>
    public IEnumerator WaitForSlideOutComplete()
    {
        if (_activeTween != null && _activeTween.IsActive())
            yield return _activeTween.WaitForCompletion();
    }

    /// <summary>Play slide out, wait, then <c>SetActive(false)</c> on <paramref name="panelRoot"/> (defaults to this transform's root).</summary>
    public IEnumerator SlideOutThenDeactivate(GameObject panelRoot = null)
    {
        if (panelRoot == null)
            panelRoot = gameObject;

        PlaySlideOut();
        yield return WaitForSlideOutComplete();

        panelRoot.SetActive(false);
    }

    private Vector2 GetSlideDelta()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>();
        RectTransform canvasRect = rootCanvas != null ? rootCanvas.GetComponent<RectTransform>() : null;

        float canvasW = canvasRect != null ? canvasRect.rect.width : Screen.width;
        float canvasH = canvasRect != null ? canvasRect.rect.height : Screen.height;

        float horizontal = canvasW + _rectTransform.rect.width + extraOffset;
        float vertical = canvasH + _rectTransform.rect.height + extraOffset;

        switch (slideDirection)
        {
            case SlideDirection.Right:
                return new Vector2(horizontal, 0f);
            case SlideDirection.Left:
                return new Vector2(-horizontal, 0f);
            case SlideDirection.Up:
                return new Vector2(0f, vertical);
            case SlideDirection.Down:
                return new Vector2(0f, -vertical);
        }

        return Vector2.zero;
    }

    private void KillTween()
    {
        if (_activeTween != null && _activeTween.IsActive())
            _activeTween.Kill();
        _activeTween = null;
    }
}
