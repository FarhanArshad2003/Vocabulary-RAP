using UnityEngine;

public class McqOptionMover : MonoBehaviour
{
    [SerializeField] private VocabularyMcqGame mcqGame;
    [SerializeField] private float downwardSpeed = 10f;
    [SerializeField] private float maxOptionSpeed = 120f;
    private float _baselineDownwardSpeed;
    private float _runtimeDownwardSpeed;
    [Header("Spawn Randomization")]
    [SerializeField] private bool randomizeSpawnY = true;
    [SerializeField] private float minSpawnYOffset = -50f;
    [SerializeField] private float maxSpawnYOffset = 50f;
    [Header("Lateral Movement")]
    [SerializeField] private float lateralAmplitude = 25f;
    [SerializeField] private float lateralFrequency = 2f;
    [SerializeField] private Transform endPoint;
    [SerializeField] private float startDelay = 1f;
    private RectTransform _rectTransform;
    private Vector3 _startWorldPosition;
    private Vector2 _startAnchoredPosition;
    private Vector3 _spawnWorldPosition;
    private Vector2 _spawnAnchoredPosition;
    private bool _isUiElement;
    private bool _isMoving;
    private bool _hasReachedShootPoint;
    private Coroutine _startDelayCoroutine;
    private float _movementElapsedTime;
    private float _lateralPhaseOffset;

    private void Awake()
    {
        _baselineDownwardSpeed = downwardSpeed;
        _runtimeDownwardSpeed = downwardSpeed;

        _rectTransform = GetComponent<RectTransform>();
        _isUiElement = _rectTransform != null;

        if (_isUiElement)
        {
            _startAnchoredPosition = _rectTransform.anchoredPosition;
        }
        else
        {
            _startWorldPosition = transform.position;
        }
    }

    private void OnEnable()
    {
        ApplyRandomSpawnYOffset();
        CacheSpawnPosition();
        _isMoving = false;
        _hasReachedShootPoint = false;
        _movementElapsedTime = 0f;
        _lateralPhaseOffset = Random.Range(0f, Mathf.PI * 2f);
        StartDelayedMovement();
    }
    private System.Collections.IEnumerator StartMovementWithDelay()
    {
        yield return new WaitForSeconds(startDelay);
        _isMoving = true;
        _startDelayCoroutine = null;
    }
    private void Update()
    {
        if (!_isMoving)
        {
            return;
        }

        if (_isUiElement)
        {
            Vector2 currentPosition = _rectTransform.anchoredPosition;
            currentPosition += Vector2.down * _runtimeDownwardSpeed * Time.deltaTime;
            currentPosition.x = _spawnAnchoredPosition.x + GetLateralOffset();
            _rectTransform.anchoredPosition = currentPosition;
            if (_hasReachedShootPoint || _rectTransform.position.y > endPoint.position.y)
            {
                return;
            }
        }
        else
        {
            Vector3 currentPosition = transform.position;
            currentPosition += Vector3.down * _runtimeDownwardSpeed * Time.deltaTime;
            currentPosition.x = _spawnWorldPosition.x + GetLateralOffset();
            transform.position = currentPosition;
            if (_hasReachedShootPoint || transform.position.y > endPoint.position.y)
            {
                return;
            }
        }

        if (_hasReachedShootPoint)
        {
            return;
        }

        _hasReachedShootPoint = true;
        _isMoving = false;
        mcqGame?.HandleOptionsReachedShootPoint();
    }

    public void Configure(VocabularyMcqGame game)
    {
        mcqGame = game;
    }

    public void ResetToStart()
    {
        if (_isUiElement)
        {
            _rectTransform.anchoredPosition = _startAnchoredPosition;
        }
        else
        {
            transform.position = _startWorldPosition;
        }

        ApplyRandomSpawnYOffset();
        _isMoving = false;
        _hasReachedShootPoint = false;
        _movementElapsedTime = 0f;
        _lateralPhaseOffset = Random.Range(0f, Mathf.PI * 2f);
        CacheSpawnPosition();
        StartDelayedMovement();
    }

    private void StartDelayedMovement()
    {
        if (_startDelayCoroutine != null)
        {
            StopCoroutine(_startDelayCoroutine);
        }

        _startDelayCoroutine = StartCoroutine(StartMovementWithDelay());
    }
    /// <summary>Raises fall speed (capped by max). Speed is kept for the rest of the round until <see cref="ResetSpeedForNewGame"/>.</summary>
    public void IncreaseSpeed(float increment)
    {
        if (increment <= 0f || _runtimeDownwardSpeed >= maxOptionSpeed)
            return;

        _runtimeDownwardSpeed = Mathf.Min(_runtimeDownwardSpeed + increment, maxOptionSpeed);
    }

    /// <summary>Restores starting fall speed (call on game over / full restart only).</summary>
    public void ResetSpeedForNewGame()
    {
        _runtimeDownwardSpeed = _baselineDownwardSpeed;
    }

    private void CacheSpawnPosition()
    {
        if (_isUiElement)
        {
            _spawnAnchoredPosition = _rectTransform.anchoredPosition;
            return;
        }

        _spawnWorldPosition = transform.position;
    }

    private float GetLateralOffset()
    {
        _movementElapsedTime += Time.deltaTime;
        return Mathf.Sin((_movementElapsedTime * lateralFrequency) + _lateralPhaseOffset) * lateralAmplitude;
    }

    private void ApplyRandomSpawnYOffset()
    {
        if (!randomizeSpawnY)
        {
            return;
        }

        float yOffset = Random.Range(minSpawnYOffset, maxSpawnYOffset);

        if (_isUiElement)
        {
            Vector2 position = _rectTransform.anchoredPosition;
            position.y += yOffset;
            _rectTransform.anchoredPosition = position;
            return;
        }

        Vector3 worldPosition = transform.position;
        worldPosition.y += yOffset;
        transform.position = worldPosition;
    }
}
