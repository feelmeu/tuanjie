
using UnityEngine;

public class PoolManager : MonoBehaviour
{
    public static PoolManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] Projectile projectilePrefab;
    [SerializeField] Enemy enemyPrefab;
    [SerializeField] ExperienceOrb experienceOrbPrefab;

    [Header("Pool Sizes")]
    [SerializeField] int projectilePoolSize = 15;
    [SerializeField] int enemyPoolSize = 20;
    [SerializeField] int experienceOrbPoolSize = 30;

    ObjectPool<Projectile> _projectilePool;
    ObjectPool<Enemy> _enemyPool;
    ObjectPool<ExperienceOrb> _experienceOrbPool;

    public ObjectPool<Projectile> ProjectilePool => _projectilePool;
    public ObjectPool<Enemy> EnemyPool => _enemyPool;
    public ObjectPool<ExperienceOrb> ExperienceOrbPool => _experienceOrbPool;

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

        Transform experienceOrbContainer = new GameObject("ExperienceOrbPool").transform;
        experienceOrbContainer.SetParent(transform);

        _projectilePool = new ObjectPool<Projectile>(projectilePrefab, projectileContainer, projectilePoolSize);
        _enemyPool = new ObjectPool<Enemy>(enemyPrefab, enemyContainer, enemyPoolSize);
        _experienceOrbPool = new ObjectPool<ExperienceOrb>(experienceOrbPrefab, experienceOrbContainer, experienceOrbPoolSize);
    }
}
