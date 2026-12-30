using DG.Tweening;
using UnityEngine;

/// <summary>
/// Shows the splash fade only on the first main-menu load per app session.
/// When the main menu scene reloads (e.g. after gameplay), splash stays off.
/// </summary>
[DefaultExecutionOrder(-200)]
public class SplashController : MonoBehaviour
{
    private static bool _splashPlayedThisSession;

    public static bool HasPlayedThisSession => _splashPlayedThisSession;

    private void Awake()
    {
        if (_splashPlayedThisSession)
        {
            SkipSplash();
            return;
        }

        _splashPlayedThisSession = true;
    }

    private void SkipSplash()
    {
        DOTweenAnimation[] tweens = GetComponents<DOTweenAnimation>();
        for (int i = 0; i < tweens.Length; i++)
        {
            if (tweens[i] == null)
                continue;

            tweens[i].autoPlay = false;
            tweens[i].isActive = false;
            tweens[i].DOKill();
        }

        gameObject.SetActive(false);
    }
}
