using System.Collections;
using TMPro;
using UnityEngine;

public class TextFade : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private float fadeDuration = 1f;

    public void FadeOut()
    {
        StartCoroutine(FadeText(1, 0));
    }

    public void OnEnable()
    {
        StartCoroutine(FadeText(0, 1));
    }

    private IEnumerator FadeText(float startAlpha, float endAlpha)
    {
        float time = 0;
        Color color = text.color;

        while (time < fadeDuration)
        {
            float t = time / fadeDuration;
            color.a = Mathf.Lerp(startAlpha, endAlpha, t);
            text.color = color;

            time += Time.deltaTime;
            yield return null;
        }

        color.a = endAlpha;
        text.color = color;
    }
}