using System;
using System.Collections;
using AssetKits.ParticleImage;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Vocabulary;


public class SpaceShooterGameManager : MonoBehaviour
{
    [Header("Lives")]
    [SerializeField] private int startingLives = 3;
    [SerializeField] private GameObject[] lifeImages; // 3 images in order

    [Header("Score")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private int coinRewardPerCorrect = 20;
    [Tooltip("UI Particle Image on the \"coins\" object. Starts inactive; plays at the hit option then attracts to the coin bar.")]
    [SerializeField] private ParticleImage coinParticle;
    [Tooltip("Fine-tune spawn position on the correct option (UI units, relative to particle parent).")]
    [SerializeField] private Vector2 coinParticleSpawnOffset;
    [SerializeField] private float coinParticlePlayDuration = 1f;
    [Tooltip("Seconds between each +1 tick on the coin text (fast count-up after particles).")]
    [SerializeField] private float coinCountTickInterval = 0.04f;
    [Header("Filled particle (overlaps end of coin reward)")]
    [Tooltip("Scene object already placed (e.g. BigStarFilled). Plays in place before coin sequence fully ends.")]
    [SerializeField] private Transform filledParticleRoot;
    [SerializeField] private float filledParticleMaxWait = 3f;
    [Tooltip("Start filled particle this many seconds before the coin particle + count-up sequence finishes.")]
    [SerializeField] private float filledParticleStartBeforeCoinEnd = 0.5f;
    [Header("Coin image breath (with filled particle)")]
    [Tooltip("Coin icon on the HUD (e.g. coinBar/logo). Pulses larger then back while filled particle plays.")]
    [SerializeField] private RectTransform coinImage;
    [SerializeField] private float coinImageBreathPeakScale = 1.2f;
    [Tooltip("Seconds for the full breath once (grow to peak, then back to normal).")]
    [SerializeField] private float coinImageBreathDuration = 0.7f;

    [Header("Panels")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject instructionPanel;
    [SerializeField] private float instructionPanelDuration = 3f;
    [SerializeField] private UIPopInTween instructionPanelTween;
    [SerializeField] private float instructionPanelReverseLeadTime = 1f;
    [Header("Instruction Panel Dependencies")]
    [SerializeField] private VocabularyMcqGame vocabularyMcqGame;
    [SerializeField] private GameObject jet;
    [Header("Game Over Animations")]
    [SerializeField] private Animator[] gameOverAnimators;
    private int _currentLives;
    private bool _isGameOver;
    private Coroutine _coinRewardRoutine;
    private Coroutine _coinImageBreathRoutine;
    private Vector3 _coinImageBaseScale = Vector3.one;
    private bool _coinImageBaseScaleCached;
    private int _displayedCoinTotal;
    public bool IsCoinRewardRunning => _coinRewardRoutine != null;
    public static SpaceShooterGameManager Instance;
    public bool IsGameOver => _isGameOver;

    public void Awake()
    {
       if(Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    private void Start()
    {
        Time.timeScale = 1f;
        ResetGameState();
        UpdateCoinUI();
        StartCoroutine(ShowInstructionPanelAtStart());
    }
  
    public void LoseLife(int amount)
    {
        if (_isGameOver)
        {
            return;
        }

        if (amount <= 0)
        {
            return;
        }

        // Losing a life always breaks "correct answers in a row" streak achievements.
        if(AudioManager.Instance != null) 
        {
            AudioManager.Instance.PlayLoseLifeSound();
        }
        AchievementManager.ResetCorrectStreak();
        Debug.Log("Reset correct answer streak due to losing a life.");
        _currentLives = Mathf.Max(0, _currentLives - amount);
        UpdateLivesUI();

        if (_currentLives <= 0)
        {
            TriggerGameOver();
        }
    }

    public void ResetGameState()
    {
        _isGameOver = false;
        _currentLives = Mathf.Max(1, startingLives);
        UpdateLivesUI();

        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }
    }

    private void TriggerGameOver()
    {
        _isGameOver = true;

        if (vocabularyMcqGame != null)
            vocabularyMcqGame.ResetOptionMoverSpeedForNewGame();

        AchievementManager.RecordSpaceShooterGameOver();
        ChallengeManager.RecordGameOver();

        Debug.Log("Game Over");

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayLoseSound();
        }

        StartCoroutine(OpenGameOverDelayed());
    }
    private System.Collections.IEnumerator OpenGameOverDelayed()
    {
        Time.timeScale = 1f;

        if (vocabularyMcqGame != null)
            yield return vocabularyMcqGame.StartCoroutine(vocabularyMcqGame.GameOverResultPanelRoutine());

        yield return new WaitForSeconds(1f);
        if(AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameoverPanelSound();
        }
        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);

        if (vocabularyMcqGame != null)
            yield return vocabularyMcqGame.StartCoroutine(vocabularyMcqGame.AnimateGameOverStatsRoutine());

        yield return StartCoroutine(PlayGameOverAnimations());
    }

    private void UpdateLivesUI()
    {
        // Disable all first
        for (int i = 0; i < lifeImages.Length; i++)
        {
            lifeImages[i].SetActive(i < _currentLives);
        }
    }
    //public void AddScore(int amount)
    //{
    //    if (amount <= 0)
    //    {
    //        return;
    //    }
    //    score += amount;
    //    UpdateScoreUI();
    //}
    public void AddCorrectAnswerCoinReward()
    {
        AddCoinsToSavedTotal(coinRewardPerCorrect);
        _displayedCoinTotal = VocabularyScore.GetScore();
        UpdateCoinUI();
    }

    /// <summary>
    /// Spawns coin particles at the center of a UI option (e.g. MCQ bubble), then counts coins on the HUD.
    /// </summary>
    public void PlayCoinRewardAtTarget(GameObject target, int amount, Action onEachCoinTick = null)
    {
        if (amount <= 0 || target == null)
            return;

        if (_coinRewardRoutine != null)
            StopCoroutine(_coinRewardRoutine);

        _coinRewardRoutine = StartCoroutine(CoinRewardRoutineHost(target, amount, onEachCoinTick));
    }

    /// <summary>
    /// Spawns coin particles at <paramref name="worldSpawnPosition"/>, then counts saved coins up on the HUD.
    /// </summary>
    public void PlayCoinRewardAtWorldPosition(Vector3 worldSpawnPosition, int amount, Action onEachCoinTick = null)
    {
        if (amount <= 0)
            return;

        if (_coinRewardRoutine != null)
            StopCoroutine(_coinRewardRoutine);

        _coinRewardRoutine = StartCoroutine(CoinRewardRoutineHost(null, amount, onEachCoinTick, worldSpawnPosition));
    }

    /// <summary>Yields until coin particles are off and the HUD count-up has finished.</summary>
    public IEnumerator RunCoinRewardSequence(Vector3 worldSpawnPosition, int amount, Action onEachCoinTick = null)
    {
        if (amount <= 0)
            yield break;

        yield return PlayCoinRewardSequence(null, amount, onEachCoinTick, worldSpawnPosition);
    }

    private IEnumerator CoinRewardRoutineHost(
        GameObject spawnTarget,
        int amount,
        Action onEachCoinTick,
        Vector3? worldSpawnPosition = null)
    {
        yield return PlayCoinRewardSequence(spawnTarget, amount, onEachCoinTick, worldSpawnPosition);
        _coinRewardRoutine = null;
    }

    private IEnumerator PlayCoinRewardSequence(
        GameObject spawnTarget,
        int amount,
        Action onEachCoinTick,
        Vector3? worldSpawnPosition = null)
    {
        _displayedCoinTotal = VocabularyScore.GetScore();
        SetCoinText(_displayedCoinTotal);

        float tickInterval = Mathf.Max(0.01f, coinCountTickInterval);
        float totalCoinDuration = Mathf.Max(0f, coinParticlePlayDuration) + amount * tickInterval;
        float filledStartDelay = Mathf.Max(
            0f,
            totalCoinDuration - Mathf.Max(0f, filledParticleStartBeforeCoinEnd));

        Coroutine filledRoutine = StartCoroutine(PlayFilledParticleAfterDelay(filledStartDelay));

        if (spawnTarget != null)
            PlayCoinParticleAtTarget(spawnTarget);
        else if (worldSpawnPosition.HasValue)
            PlayCoinParticleAtWorldPosition(worldSpawnPosition.Value);

        float particleWait = Mathf.Max(0f, coinParticlePlayDuration);
        if (particleWait > 0f)
            yield return new WaitForSeconds(particleWait);

        for (int i = 0; i < amount; i++)
        {
            AddCoinsToSavedTotal(1);
            _displayedCoinTotal = VocabularyScore.GetScore();
            SetCoinText(_displayedCoinTotal);
            onEachCoinTick?.Invoke();
            yield return new WaitForSeconds(tickInterval);
        }

        StopCoinParticle();

        if (filledRoutine != null)
            yield return filledRoutine;
    }

    private IEnumerator PlayFilledParticleAfterDelay(float delay)
    {
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        yield return PlayFilledParticleSequence();
    }

    /// <summary>Plays the pre-placed filled particle, waits until it finishes, then hides it.</summary>
    public IEnumerator PlayFilledParticleSequence()
    {
        if (filledParticleRoot == null)
            yield break;

        GameObject root = filledParticleRoot.gameObject;
        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        if (systems.Length == 0)
            yield break;

        StartCoinImageBreath();

        root.SetActive(true);
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCollectCoinSound();
        foreach (ParticleSystem ps in systems)
        {
            if (ps == null)
                continue;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.Play(true);
        }

        float elapsed = 0f;
        float maxWait = Mathf.Max(0.1f, filledParticleMaxWait);
        while (elapsed < maxWait)
        {
            bool anyAlive = false;
            foreach (ParticleSystem ps in systems)
            {
                if (ps != null && ps.IsAlive(true))
                {
                    anyAlive = true;
                    break;
                }
            }

            if (!anyAlive && elapsed > 0.05f)
                break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        foreach (ParticleSystem ps in systems)
        {
            if (ps != null)
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        
        root.SetActive(false);
        StopCoinImageBreath();
    }

    private void StartCoinImageBreath()
    {
        if (coinImage == null)
            return;

        StopCoinImageBreath();
        CacheCoinImageBaseScale();
        _coinImageBreathRoutine = StartCoroutine(CoinImageBreathRoutine());
    }

    private void StopCoinImageBreath()
    {
        if (_coinImageBreathRoutine != null)
        {
            StopCoroutine(_coinImageBreathRoutine);
            _coinImageBreathRoutine = null;
        }

        if (coinImage != null && _coinImageBaseScaleCached)
            coinImage.localScale = _coinImageBaseScale;
    }

    private void CacheCoinImageBaseScale()
    {
        if (coinImage == null || _coinImageBaseScaleCached)
            return;

        _coinImageBaseScale = coinImage.localScale;
        _coinImageBaseScaleCached = true;
    }

    private IEnumerator CoinImageBreathRoutine()
    {
        if (coinImage == null)
            yield break;

        CacheCoinImageBaseScale();

        float duration = Mathf.Max(0.05f, coinImageBreathDuration);
        float peak = Mathf.Max(1f, coinImageBreathPeakScale);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float t = elapsed / duration;
            float breath = Mathf.Sin(t * Mathf.PI);
            float scaleMultiplier = Mathf.Lerp(1f, peak, breath);
            coinImage.localScale = _coinImageBaseScale * scaleMultiplier;

            elapsed += Time.deltaTime;
            yield return null;
        }

        coinImage.localScale = _coinImageBaseScale;
        _coinImageBreathRoutine = null;
    }

    private void PlayCoinParticleAtTarget(GameObject target)
    {
        if (coinParticle == null || target == null)
            return;

        PositionCoinParticleAtUiTarget(target);
        StartCoinParticlePlayback();
    }

    private void PlayCoinParticleAtWorldPosition(Vector3 worldPosition)
    {
        if (coinParticle == null)
            return;

        PositionCoinParticleAtWorldPoint(worldPosition);
        StartCoinParticlePlayback();
    }

    private void StartCoinParticlePlayback()
    {
        if (!coinParticle.gameObject.activeSelf)
            coinParticle.gameObject.SetActive(true);

        coinParticle.Stop(true);
        coinParticle.Play();

        
    }

    private void StopCoinParticle()
    {
        if (coinParticle == null)
            return;

        coinParticle.Stop(true);
        coinParticle.gameObject.SetActive(false);
    }

    private void PositionCoinParticleAtUiTarget(GameObject target)
    {
        if (coinParticle == null || target == null)
            return;

        RectTransform sourceRect = target.transform as RectTransform;
        if (sourceRect == null)
            sourceRect = target.GetComponent<RectTransform>();

        if (sourceRect == null)
        {
            PositionCoinParticleAtWorldPoint(target.transform.position);
            return;
        }

        RectTransform particleRect = coinParticle.rectTransform;
        RectTransform parentRect = particleRect.parent as RectTransform;
        if (parentRect == null)
            return;

        Vector3 worldCenter = GetRectTransformWorldCenter(sourceRect);
        Canvas canvas = coinParticle.canvas;
        Camera eventCamera = GetCanvasEventCamera(canvas);

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, worldCenter);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, screenPoint, eventCamera, out Vector2 localPoint))
        {
            particleRect.anchoredPosition = localPoint + coinParticleSpawnOffset;
        }
    }

    private void PositionCoinParticleAtWorldPoint(Vector3 worldPosition)
    {
        if (coinParticle == null)
            return;

        RectTransform particleRect = coinParticle.rectTransform;
        RectTransform parentRect = particleRect.parent as RectTransform;
        if (parentRect == null)
            return;

        Canvas canvas = coinParticle.canvas;
        Camera eventCamera = GetCanvasEventCamera(canvas);

        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(eventCamera, worldPosition);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, screenPoint, eventCamera, out Vector2 localPoint))
        {
            particleRect.anchoredPosition = localPoint;
        }
    }

    private static Vector3 GetRectTransformWorldCenter(RectTransform rectTransform)
    {
        Vector3[] corners = new Vector3[4];
        rectTransform.GetWorldCorners(corners);
        return (corners[0] + corners[1] + corners[2] + corners[3]) * 0.25f;
    }

    private static Camera GetCanvasEventCamera(Canvas canvas)
    {
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            return null;

        return canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
    }

    private static void AddCoinsToSavedTotal(int amount)
    {
        if (amount <= 0)
            return;

        VocabularyScore score = VocabularyScore.GetInstance();
        if (score != null)
        {
            score.AddXP(amount);
            return;
        }

        int current = VocabularyScore.GetScore();
        PlayerPrefs.SetInt("Vocabulary_TotalXP", current + amount);
        PlayerPrefs.Save();
    }

    private void SetCoinText(int value)
    {
        if (coinText != null)
            coinText.text = value.ToString();
    }

    public void UpdateCoinUI()
    {
        _displayedCoinTotal = VocabularyScore.GetScore();
        SetCoinText(_displayedCoinTotal);
    }
    public void Restart()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopSFX();
            AudioManager.Instance.PlayButtonClick();
        }
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
    public void GoHome()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopSFX();
            AudioManager.Instance.PlayButtonClick();
        }
        SceneManager.LoadScene("MainMenu");
    }
    private System.Collections.IEnumerator PlayGameOverAnimations()
    {
        // Play all animators and let them loop forever
        foreach (var anim in gameOverAnimators)
        {
            if (anim != null)
            {
                anim.Play("YourAnimationStateName", 0, 0f);
            }
        }

        // No yield needed — animations loop on their own via the Animator
        yield break;
    }

    private System.Collections.IEnumerator ShowInstructionPanelAtStart()
    {
        if (instructionPanel == null)
        {
            yield break;
        }

        instructionPanel.SetActive(true);
        SetGameplayObjectsVisible(false);
        Time.timeScale = 0f;

        float totalDuration = Mathf.Max(0f, instructionPanelDuration);
        float reverseLead = Mathf.Clamp(instructionPanelReverseLeadTime, 0f, totalDuration);
        float preReverseWait = Mathf.Max(0f, totalDuration - reverseLead);

        if (preReverseWait > 0f)
        {
            yield return new WaitForSecondsRealtime(preReverseWait);
        }

        if (instructionPanelTween != null)
        {
            if (reverseLead > 0f)
            {
                instructionPanelTween.PlayPopOutOverDuration(reverseLead);
            }
            else
            {
                instructionPanelTween.PlayPopOut();
            }
        }

        if (reverseLead > 0f)
        {
            yield return new WaitForSecondsRealtime(reverseLead);
        }

        instructionPanel.SetActive(false);
        SetGameplayObjectsVisible(true);

        if (!_isGameOver)
        {
            Time.timeScale = 1f;
        }
    }

    private void SetGameplayObjectsVisible(bool isVisible)
    {
        if (vocabularyMcqGame != null)
        {
            vocabularyMcqGame.SetGameplayObjectsVisible(isVisible);
        }

        if (jet != null)
        {
            // Keep the jet object active so the Shoot button can still call JetMissileShooter.
            if (!jet.activeSelf)
                jet.SetActive(true);

            UnityEngine.UI.Image jetImage = jet.GetComponent<UnityEngine.UI.Image>();
            if (jetImage != null)
                jetImage.enabled = isVisible;

            JetHorizontalMover mover = jet.GetComponent<JetHorizontalMover>();
            if (mover != null)
                mover.enabled = isVisible;
        }
    }

}
