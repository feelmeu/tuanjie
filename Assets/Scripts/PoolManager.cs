using UnityEngine;

/// <summary>
/// Scene singleton that owns projectile and enemy object pools.
/// </summary>
public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] Projectile projectilePrefab;
    [SerializeField] Enemy enemyPrefab;

    [Header("Pool Sizes")]
    [SerializeField] int projectilePoolSize = 15;
    [SerializeField] int enemyPoolSize = 20;

    ObjectPool<Projectile> _projectilePool;
    ObjectPool<Enemy> _enemyPool;

    public ObjectPool<Projectile> ProjectilePool => _projectilePool;
    public ObjectPool<Enemy> EnemyPool => _enemyPool;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Transform projectileContainer = new GameObject("ProjectilePool").transform;
        projectileContainer.SetParent(transform);

        Transform enemyContainer = new GameObject("EnemyPool").transform;
        enemyContainer.SetParent(transform);

        _projectilePool = new ObjectPool<Projectile>(projectilePrefab, projectileContainer, projectilePoolSize);
        _enemyPool = new ObjectPool<Enemy>(enemyPrefab, enemyContainer, enemyPoolSize);
    }
}
