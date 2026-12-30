using DG.Tweening;
using UnityEngine;

/// <summary>
/// Play / Word Lab DOTween intro delays: long on first main-menu visit (splash sync),
/// short when returning from gameplay in the same app session.
/// </summary>
[DefaultExecutionOrder(-100)]
public class MainMenuButtonIntroDelays : MonoBehaviour
{
    [SerializeField] private DOTweenAnimation playButtonTween;
    [SerializeField] private DOTweenAnimation wordLabButtonTween;

    [Header("First main menu visit this session (splash timing)")]
    [SerializeField] private float splashSyncedPlayDelay = 5.1f;
    [SerializeField] private float splashSyncedWordLabDelay = 5.4f;

    [Header("Return visits (after gameplay)")]
    [SerializeField] private float returnPlayDelay;
    [SerializeField] private float returnWordLabDelay = 0.3f;

    private static int _mainMenuEntryCount;

    private void Awake()
    {
        _mainMenuEntryCount++;
        bool firstVisitThisSession = _mainMenuEntryCount == 1;

        ApplyButtonDelay(
            playButtonTween,
            firstVisitThisSession ? splashSyncedPlayDelay : returnPlayDelay);
        ApplyButtonDelay(
            wordLabButtonTween,
            firstVisitThisSession ? splashSyncedWordLabDelay : returnWordLabDelay);
    }

    private static void ApplyButtonDelay(DOTweenAnimation tween, float delay)
    {
        if (tween == null)
            return;

        tween.delay = Mathf.Max(0f, delay);
    }
}
