// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 敌人生成器类：负责在战场边缘（摄像机视野外）生成敌人
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // ==================== 生成相关字段 ====================
    [Header("Spawn")]
    [SerializeField] float spawnInterval = 2f;        // 生成间隔时间（秒）
    [SerializeField] float arenaHalfSize = 15f;      // 战场半尺寸（从中心到边缘的距离）
    [SerializeField] float spawnOffset = 2f;          // 生成位置偏移（生成在战场边缘外）

    // ==================== 摄像机可见性相关字段 ====================
    [Header("Camera Visibility")]
    [SerializeField] int maxSpawnAttempts = 100;      // 最大尝试次数（确保生成在视野外）
    [SerializeField] Vector3 enemyBoundsSize = new Vector3(1f, 1f, 1f); // 敌人边界大小（用于视锥体检测）

    // ==================== 私有运行时变量 ====================
    // 生成计时器（每帧递减，达到0时触发生成）
    float _spawnTimer;

    /// <summary>
    /// 每帧更新：计时并触发生成
    /// </summary>
    void Update()
    {
        // 如果池管理器不存在，跳过生成（避免空引用）
        if (PoolManager.Instance == null)
            return;

        // 减少生成计时器（减去本帧耗时）
        _spawnTimer -= Time.deltaTime;
        // 如果计时器还未到0，跳过本次生成
        if (_spawnTimer > 0f)
            return;

        // 执行敌人生成
        SpawnEnemy();
        // 重置生成计时器
        _spawnTimer = spawnInterval;
    }

    /// <summary>
    /// 生成单个敌人：获取生成位置并从对象池取出敌人
    /// </summary>
    void SpawnEnemy()
    {
        // 获取战场边缘的随机位置
        Vector3 spawnPos = GetRandomEdgePosition();
        // 设置敌人 Y 轴高度（战场地面为 y=0）
        spawnPos.y = 0.5f;

        // 获取主摄像机用于视锥体检测
        Camera cam = Camera.main;
        if (cam != null)
        {
            // 计算摄像机视锥体的六个平面
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(cam);
            // 创建用于检测的包围盒
            Bounds testBounds = new Bounds(spawnPos, enemyBoundsSize);

            // 尝试找到不在摄像机视野内的位置
            int attempts = 0;
            // 循环直到找到视野外位置或达到最大尝试次数
            while (GeometryUtility.TestPlanesAABB(planes, testBounds) && attempts < maxSpawnAttempts)
            {
                // 重新获取随机边缘位置
                spawnPos = GetRandomEdgePosition();
                spawnPos.y = 0.5f;
                // 更新检测包围盒的中心
                testBounds.center = spawnPos;
                attempts++;
            }
        }

        // 从对象池获取可用的敌人对象
        Enemy enemy = PoolManager.Instance.EnemyPool.Get();
        // 设置敌人位置
        enemy.transform.position = spawnPos;
        // 重置敌人旋转（面朝正 Z 方向）
        enemy.transform.rotation = Quaternion.identity;
    }

    /// <summary>
    /// 获取战场四条边缘之一的随机位置
    /// </summary>
    /// <returns>战场边缘的世界坐标</returns>
    Vector3 GetRandomEdgePosition()
    {
        // 随机选择四条边之一：0=北边，1=南边，2=东边，3=西边
        int edge = Random.Range(0, 4);
        // 在选定边上随机生成一个位置
        float pos = Random.Range(-arenaHalfSize, arenaHalfSize);
        // 计算边缘的实际位置（战场边缘 + 偏移量）
        float offset = arenaHalfSize + spawnOffset;

        // 根据选中的边返回对应的位置
        // 使用 switch 表达式简洁处理四种情况
        return edge switch
        {
            0 => new Vector3(pos, 0f, offset),      // 北边（Z 正方向）
            1 => new Vector3(pos, 0f, -offset),    // 南边（Z 负方向）
            2 => new Vector3(offset, 0f, pos),      // 东边（X 正方向）
            _ => new Vector3(-offset, 0f, pos)     // 西边（X 负方向）
        };
    }
}
