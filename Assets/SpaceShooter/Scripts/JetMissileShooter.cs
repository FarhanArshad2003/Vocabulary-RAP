using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
public class JetMissileShooter : MonoBehaviour
{
    [SerializeField] private Transform shootPoint;
    [SerializeField] private Transform missileParent;
    [SerializeField] private PooledMissile missilePrefab;
    [SerializeField] private int poolSize = 12;
    [SerializeField] private Image reloadImage; // radial UI image
    [SerializeField] private float reloadTime = 3f;

    private bool isReloading = false;
    private readonly Queue<PooledMissile> availableMissiles = new Queue<PooledMissile>();

    private void Awake()
    {
        if (missileParent == null)
        {
            GameObject parentObj = new GameObject("MissileParent");
            missileParent = parentObj.transform;
        }
        if (shootPoint == null)
        {
            Transform child = transform.Find("shootPoint");
            if (child != null)
            {
                shootPoint = child;
            }
        }

        CreatePool();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
            return;

        if (Time.timeScale <= 0f)
            return;

        if (SpaceShooterGameManager.Instance != null && SpaceShooterGameManager.Instance.IsGameOver)
            return;

        Shoot();
    }

    public void Shoot()
    {
        if (isReloading) return;

        if (!gameObject.activeInHierarchy)
            gameObject.SetActive(true);

        if(AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayShootButtonClick();
        }
        if (shootPoint == null || missilePrefab == null)
        {
            Debug.LogWarning("JetMissileShooter: Assign Shoot Point and Missile Prefab.");
            return;
        }

        if (availableMissiles.Count == 0)
        {
            ExpandPool(1);
        }

        PooledMissile missile = availableMissiles.Dequeue();
        missile.Activate(shootPoint.position);

        // Start reload
        StartCoroutine(ReloadCoroutine());
    }
    private IEnumerator ReloadCoroutine()
    {
        isReloading = true;

        if (reloadImage != null)
            reloadImage.fillAmount = 0f;

        float timer = 0f;

        while (timer < reloadTime)
        {
            timer += Time.deltaTime;
            if (reloadImage != null)
                reloadImage.fillAmount = timer / reloadTime;
            yield return null;
        }

        if (reloadImage != null)
            reloadImage.fillAmount = 1f;
        isReloading = false;
    }
    public void ReturnMissile(PooledMissile missile)
    {
        missile.gameObject.SetActive(false);
        availableMissiles.Enqueue(missile);
    }

    private void CreatePool()
    {
        if (missilePrefab == null)
        {
            return;
        }

        ExpandPool(poolSize);
    }

    private void ExpandPool(int count)
    {
        for (int i = 0; i < count; i++)
        {
            PooledMissile missile = Instantiate(missilePrefab, transform.position,transform.rotation, missileParent);
            missile.Init(this);
            missile.gameObject.SetActive(false);
            availableMissiles.Enqueue(missile);
        }
    }
}
