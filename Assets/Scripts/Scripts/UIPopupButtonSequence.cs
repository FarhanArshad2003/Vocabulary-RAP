using System.Collections;
using UnityEngine;

public class UIPopupButtonSequence : MonoBehaviour
{
    [Header("Buttons Order")]
    //[SerializeField] private UIButtonBreathTween firstButtonTween;
    //[SerializeField] private UIButtonBreathTween secondButtonTween;
    [SerializeField] private float firstButtonStartDelay = 1f;
    [SerializeField] private float gapBetweenButtons = 0f;

    private Coroutine _sequenceRoutine;

    private void OnEnable()
    {
        if (_sequenceRoutine != null)
        {
            StopCoroutine(_sequenceRoutine);
        }

        _sequenceRoutine = StartCoroutine(PlaySequence());
    }

    private void OnDisable()
    {
        if (_sequenceRoutine != null)
        {
            StopCoroutine(_sequenceRoutine);
            _sequenceRoutine = null;
        }
    }

    private IEnumerator PlaySequence()
    {
        float startDelay = Mathf.Max(0f, firstButtonStartDelay);
        if (startDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(startDelay);
        }

        //if (firstButtonTween != null)
        //{
        //    firstButtonTween.PlayBreath();
        //    float waitTime = firstButtonTween.GetSinglePlayDuration() + Mathf.Max(0f, gapBetweenButtons);
        //    if (waitTime > 0f)
        //    {
        //        yield return new WaitForSecondsRealtime(waitTime);
        //    }
        //}
        
        //if (secondButtonTween != null)
        //{
        //    secondButtonTween.PlayBreath();
        //}

        _sequenceRoutine = null;
    }
}
