using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class UIPopInTween : MonoBehaviour
{
    [SerializeField] private bool playOnEnable = true;
    [SerializeField] private bool useUnscaledTime = true;

    [Header("Pop-in")]
    [SerializeField] private float delayBeforePlay = 1f;
    [SerializeField] private float startScale = 0f;
    [SerializeField] private float overshootScale = 1f;
    [SerializeField] private float entryDuration = 0.55f;
    [SerializeField] private float settleDuration = 0.35f;
    [SerializeField] private Vector3 originalScaleOverride = Vector3.zero;
    [Header("Pop-out")]
    [SerializeField] private float exitDuration = 0.2f;
    [SerializeField] private Ease exitEase = Ease.InCubic;

    private Vector3 _originalScale;
    private bool _originalScaleCached;
    private Tween _activeTween;

    private void Awake()
    {
        CacheOriginalScale();
    }

    private void OnEnable()
    {
        // Hide immediately so nothing is visible during the delay
        transform.localScale = Vector3.zero;

        if (playOnEnable)
            PlayPopIn();
    }

    private void OnDisable()
    {
        KillTween();
        transform.localScale = _originalScale;
    }

    public void PlayPopIn()
    {
        KillTween();
        CacheOriginalScale();

        transform.localScale = Vector3.zero;

        Sequence seq = DOTween.Sequence();

        if (delayBeforePlay > 0f)
            seq.AppendInterval(delayBeforePlay);

        // One continuous ease, same idea as the pop-out. A second tween here
        // starts after the first has already stopped and makes the open hitch.
        float duration = Mathf.Max(0.05f, entryDuration + Mathf.Max(0f, settleDuration));
        Ease popInEase = overshootScale > 1.001f ? Ease.OutBack : Ease.OutCubic;
        seq.Append(
            transform.DOScale(_originalScale, duration)
                .SetEase(popInEase)
        );

        seq.SetUpdate(useUnscaledTime);
        seq.OnComplete(() => _activeTween = null);

        _activeTween = seq;
    }

    public float GetTotalDuration() =>
        delayBeforePlay + Mathf.Max(0.05f, entryDuration + Mathf.Max(0f, settleDuration));

    public float GetExitDuration() => exitDuration;

    public void PlayPopOut()
    {
        KillTween();
        CacheOriginalScale();

        // ✅ Start from current scale, not from overshootScale
        Vector3 toScale = _originalScale * startScale;

        Tween tween = transform
            .DOScale(toScale, exitDuration)
            .SetEase(exitEase)
            .SetUpdate(useUnscaledTime);

        tween.OnComplete(() => _activeTween = null);
        _activeTween = tween;
    }

    public void PlayPopOutOverDuration(float duration)
    {
        float safeDuration = Mathf.Max(0.01f, duration);
        float previousExitDuration = exitDuration;
        exitDuration = safeDuration;
        PlayPopOut();
        exitDuration = previousExitDuration;
    }

    private void KillTween()
    {
        _activeTween?.Kill();
        _activeTween = null;
    }

    private void CacheOriginalScale()
    {
        if (originalScaleOverride != Vector3.zero)
        {
            _originalScale = originalScaleOverride;
            _originalScaleCached = true;
            return;
        }

        Vector3 current = transform.localScale;
        if (current.sqrMagnitude > 0.0001f)
        {
            _originalScale = current;
            _originalScaleCached = true;
            return;
        }

        // Scale is zero while the pop is hidden. Keep the size captured in Awake.
        if (!_originalScaleCached)
            _originalScale = Vector3.one;
    }
}