// 引入Unity引擎命名空间
using UnityEngine;
// 引入泛型集合命名空间（用于 List 等数据结构）
using System.Collections.Generic;

/// <summary>
/// 自动攻击类，负责自动寻找敌人并释放技能
/// 支持摄像机视野范围内的敌人检测
/// </summary>
public class AutoAttack : MonoBehaviour
{
    // ==================== 搜索相关字段 ====================
    [Header("Search")]
    // 搜索半径（用于筛选最近敌人，超出此范围的敌人不会被考虑）
    [SerializeField] float searchRadius = 30f;
    // 攻击范围（敌人必须在此范围内才会被攻击）
    [SerializeField] float attackRange = 15f;

    // ==================== 单位配置相关字段 ====================
    [Header("Unit Config")]
    // 玩家单位配置（用于获取发射高度）
    public UnitConfig playerUnitConfig;

    // ==================== 公共属性 ====================
    // 当前攻击目标属性（只读，供其他脚本查询当前锁定目标）
    public Enemy CurrentTarget { get; private set; }

    /// <summary>
    /// 每帧更新：寻找敌人并尝试释放所有就绪的技能
    /// </summary>
    void Update()
    {
        // 寻找最近的敌人（根据攻击范围和视野限制）
        CurrentTarget = FindNearestEnemy();

        // 获取玩家身上所有技能组件（包括子组件）
        Skill[] skills = GetComponents<Skill>();

        // 遍历每个技能进行冷却更新和释放判断
        foreach (Skill skill in skills)
        {
            // 跳过空引用（防止已销毁的技能导致错误）
            if (skill == null)
                continue;

            // 更新技能冷却计时器
            skill.UpdateCooldown();

            // 如果技能冷却未就绪，跳过此次释放
            if (!skill.IsReady())
                continue;

            // 获取当前目标（局部变量，避免循环中修改影响其他技能）
            Enemy target = CurrentTarget;

            // 如果没有有效目标，跳过技能释放
            if (target == null)
                continue;

            // 计算技能发射位置（玩家前方 0.5 单位，Y 轴偏移从配置读取避免贴地）
            Vector3 spawnPosition = transform.position + transform.forward * 0.5f;
            spawnPosition.y = (playerUnitConfig != null) ? playerUnitConfig.colliderCenterY : 0.5f;

            // 计算从发射位置到目标的方向向量
            Vector3 direction = target.transform.position - spawnPosition;
            direction.y = 0f; // 忽略高度差，只在水平面计算方向

            // 如果距离过近（目标太接近），使用玩家前方作为发射方向
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;

            // 归一化方向向量（确保飞行速度一致，不受距离影响）
            direction.Normalize();

            // 执行技能释放（传入发射位置和方向）
            skill.Execute(spawnPosition, direction);
        }
    }

    /// <summary>
    /// 寻找最近的敌人（在攻击范围内且在摄像机视野内）
    /// </summary>
    /// <returns>最近的敌人对象，如果没有找到则返回 null</returns>
    Enemy FindNearestEnemy()
    {
        // 获取主摄像机引用（用于视锥体裁剪检测）
        Camera cam = Camera.main;
        Plane[] planes = null;
        bool hasPlanes = false;

        // 如果摄像机存在，计算视锥体的六个平面
        if (cam != null)
        {
            // GeometryUtility.CalculateFrustumPlanes 返回视锥体的六个裁剪平面
            planes = GeometryUtility.CalculateFrustumPlanes(cam);
            hasPlanes = true; // 标记表示有有效的视锥体平面
        }

        // 获取场景中所有激活的敌人对象
        Enemy[] enemies = FindObjectsOfType<Enemy>();

        // 用于存储最近的敌人
        Enemy nearest = null;
        // 初始化最近距离为搜索半径的平方（使用平方比较避免开方运算）
        float nearestSqrDist = searchRadius * searchRadius;
        // 计算攻击范围的平方（用于快速距离比较）
        float attackRangeSqr = attackRange * attackRange;
        // 记录玩家位置作为搜索原点
        Vector3 origin = transform.position;

        // 遍历所有敌人进行筛选
        foreach (Enemy enemy in enemies)
        {
            // 跳过无效引用或未激活的敌人对象
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            // 计算敌人与玩家之间的距离（忽略 Y 轴高度差）
            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            // 如果超出攻击范围，跳过此敌人（使用平方比较优化性能）
            if (sqrDist > attackRangeSqr)
                continue;

            // 获取敌人的碰撞器组件（用于视锥体检测）
            Collider col = enemy.GetComponent<Collider>();
            if (col == null)
                continue;

            // 如果有有效的视锥体平面，检测敌人是否在摄像机视野内
            if (hasPlanes)
            {
                // TestPlanesAABB 检测敌人的包围盒是否与视锥体相交
                if (!GeometryUtility.TestPlanesAABB(planes, col.bounds))
                    continue; // 敌人在视野外，跳过
            }

            // 如果当前敌人比之前记录的距离更近，更新最近敌人
            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        // 返回最近的敌人对象（可能为 null）
        return nearest;
    }
}
