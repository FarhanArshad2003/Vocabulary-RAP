using UnityEngine;

public class PooledMissile : MonoBehaviour
{
    [SerializeField] private float speed = 12f;
    [SerializeField] private float maxLifeTime = 3f;

    [SerializeField] private GameObject hitParticlePrefab;
    [SerializeField] private float particleDestroyTime = 1.5f;

    private float lifeTimer;
    private JetMissileShooter ownerPool;
    private RectTransform rectTransform;
    private Rigidbody2D body;
    private Camera worldCamera;
    private bool isActiveMissile;

    private void Awake()
    {
        rectTransform = transform as RectTransform;
        body = GetComponent<Rigidbody2D>();
        worldCamera = Camera.main;
    }

    public void Init(JetMissileShooter owner)
    {
        ownerPool = owner;
    }

    public void Activate(Vector3 spawnPosition)
    {
        isActiveMissile = true;
        lifeTimer = maxLifeTime;

        gameObject.SetActive(true);
        SetWorldPosition(spawnPosition);
    }

    private void Update()
    {
        if (!isActiveMissile)
            return;

        lifeTimer -= Time.deltaTime;
        if (lifeTimer <= 0f || IsOffScreen())
        {
            ReturnToPool();
            return;
        }

        CheckForOptionHit();
    }

    private void CheckForOptionHit()
    {
        Collider2D self = GetComponent<Collider2D>();
        if (self == null)
            return;

        ContactFilter2D filter = new ContactFilter2D();
        filter.NoFilter();
        filter.useTriggers = true;

        Collider2D[] hits = new Collider2D[8];
        int count = self.Overlap(filter, hits);
        for (int i = 0; i < count; i++)
        {
            if (hits[i] == null)
                continue;

            HandleHit(hits[i].GetComponentInParent<McqAnswerTarget>());
            if (!isActiveMissile)
                return;
        }
    }

    private void FixedUpdate()
    {
        if (!isActiveMissile)
            return;

        Vector2 nextPosition = GetWorldPosition() + Vector2.up * speed * Time.fixedDeltaTime;
        SetWorldPosition(nextPosition);
    }

    private void SpawnHitEffect()
    {
        if (hitParticlePrefab == null) return;

        GameObject effect = Instantiate(hitParticlePrefab, transform.position, Quaternion.identity);

        Destroy(effect, particleDestroyTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleHit(other != null ? other.GetComponentInParent<McqAnswerTarget>() : null);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        HandleHit(collision.collider != null ? collision.collider.GetComponentInParent<McqAnswerTarget>() : null);
    }

    private void HandleHit(McqAnswerTarget target)
    {
        if (!isActiveMissile || target == null)
            return;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMissileHit();

        SpawnHitEffect();
        target.OnMissileHit();
        ReturnToPool();
    }

    private Vector2 GetWorldPosition()
    {
        if (body != null)
            return body.position;

        return transform.position;
    }

    private void SetWorldPosition(Vector3 worldPosition)
    {
        if (rectTransform != null)
            rectTransform.position = worldPosition;
        else
            transform.position = worldPosition;

        if (body != null)
        {
            body.position = worldPosition;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
    }

    private bool IsOffScreen()
    {
        if (worldCamera == null)
            worldCamera = Camera.main;

        if (worldCamera == null)
            return false;

        Vector3 viewport = worldCamera.WorldToViewportPoint(transform.position);
        return viewport.y > 1.15f || viewport.y < -0.15f || viewport.x < -0.15f || viewport.x > 1.15f;
    }

    private void ReturnToPool()
    {
        if (!isActiveMissile)
            return;

        isActiveMissile = false;

        if (ownerPool != null)
            ownerPool.ReturnMissile(this);
        else
            gameObject.SetActive(false);
    }
}
