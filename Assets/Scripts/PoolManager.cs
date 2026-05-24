// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 对象池管理器，负责管理游戏中所有需要复用的对象池
/// 使用单例模式确保全局唯一访问点
/// </summary>
public class PoolManager : MonoBehaviour
{
    // 单例实例，提供全局访问
    public static PoolManager Instance { get; private set; }

    [Header("Prefabs")]
    // 射弹预制体，用于创建射弹对象池
    [SerializeField] Projectile projectilePrefab;
    // 敌人预制体，用于创建敌人对象池
    [SerializeField] Enemy enemyPrefab;
    // 经验球预制体，用于创建经验球对象池
    [SerializeField] ExperienceOrb experienceOrbPrefab;

    [Header("Pool Sizes")]
    // 射弹池初始容量
    [SerializeField] int projectilePoolSize = 15;
    // 敌人池初始容量
    [SerializeField] int enemyPoolSize = 20;
    // 经验球池初始容量
    [SerializeField] int experienceOrbPoolSize = 30;

    // 射弹对象池实例
    ObjectPool<Projectile> _projectilePool;
    // 敌人对象池实例
    ObjectPool<Enemy> _enemyPool;
    // 经验球对象池实例
    ObjectPool<ExperienceOrb> _experienceOrbPool;

    // 射弹池公共访问属性
    public ObjectPool<Projectile> ProjectilePool => _projectilePool;
    // 敌人池公共访问属性
    public ObjectPool<Enemy> EnemyPool => _enemyPool;
    // 经验球池公共访问属性
    public ObjectPool<ExperienceOrb> ExperienceOrbPool => _experienceOrbPool;

    /// <summary>
    /// 初始化方法：在对象唤醒时设置单例并创建所有对象池
    /// </summary>
    void Awake()
    {
        // 单例模式：如果已有实例存在，销毁当前对象
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 将当前实例设置为单例
        Instance = this;

        // 创建射弹池容器对象，用于存放所有射弹实例
        Transform projectileContainer = new GameObject("ProjectilePool").transform;
        // 将容器设为当前对象的子物体，保持场景层级整洁
        projectileContainer.SetParent(transform);

        // 创建敌人池容器对象
        Transform enemyContainer = new GameObject("EnemyPool").transform;
        enemyContainer.SetParent(transform);

        // 创建经验球池容器对象
        Transform experienceOrbContainer = new GameObject("ExperienceOrbPool").transform;
        experienceOrbContainer.SetParent(transform);

        // 创建射弹对象池，传入预制体、容器和初始容量
        _projectilePool = new ObjectPool<Projectile>(projectilePrefab, projectileContainer, projectilePoolSize);
        // 创建敌人对象池
        _enemyPool = new ObjectPool<Enemy>(enemyPrefab, enemyContainer, enemyPoolSize);
        // 创建经验球对象池
        _experienceOrbPool = new ObjectPool<ExperienceOrb>(experienceOrbPrefab, experienceOrbContainer, experienceOrbPoolSize);
    }
}