
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Spawn")]
    [SerializeField] float spawnInterval = 2f;
    [SerializeField] float arenaHalfSize = 15f;
    [SerializeField] float spawnOffset = 2f;

    [Header("Camera Visibility")]
    [SerializeField] int maxSpawnAttempts = 100;
    [SerializeField] Vector3 enemyBoundsSize = new Vector3(1f, 1f, 1f);

    float _spawnTimer;

    void Update()
    {
        if (PoolManager.Instance == null)
            return;

        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer > 0f)
            return;

        SpawnEnemy();
        _spawnTimer = spawnInterval;
    }

    void SpawnEnemy()
    {
        Vector3 spawnPos = GetRandomEdgePosition();
        spawnPos.y = 0.5f;

        Camera cam = Camera.main;
        if (cam != null)
        {
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(cam);
            Bounds testBounds = new Bounds(spawnPos, enemyBoundsSize);

            int attempts = 0;
            while (GeometryUtility.TestPlanesAABB(planes, testBounds) && attempts < maxSpawnAttempts)
            {
                spawnPos = GetRandomEdgePosition();
                spawnPos.y = 0.5f;
                testBounds.center = spawnPos;
                attempts++;
            }
        }

        Enemy enemy = PoolManager.Instance.EnemyPool.Get();
        enemy.transform.position = spawnPos;
        enemy.transform.rotation = Quaternion.identity;
    }

    Vector3 GetRandomEdgePosition()
    {
        int edge = Random.Range(0, 4);
        float pos = Random.Range(-arenaHalfSize, arenaHalfSize);
        float offset = arenaHalfSize + spawnOffset;

        return edge switch
        {
            0 => new Vector3(pos, 0f, offset),
            1 => new Vector3(pos, 0f, -offset),
            2 => new Vector3(offset, 0f, pos),
            _ => new Vector3(-offset, 0f, pos)
        };
    }
}
