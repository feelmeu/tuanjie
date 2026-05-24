// 引入Unity引擎命名空间
using UnityEngine;
// 引入泛型集合命名空间
using System.Collections.Generic;

/// <summary>
/// 自动攻击类，负责自动寻找敌人并释放技能
/// 支持摄像机视野范围内的敌人检测
/// </summary>
public class AutoAttack : MonoBehaviour
{
    [Header("Search")]
    // 搜索半径（用于筛选最近敌人）
    [SerializeField] float searchRadius = 30f;
    // 攻击范围（敌人必须在该范围内才会攻击）
    [SerializeField] float attackRange = 15f;

    // 当前攻击目标（只读属性）
    public Enemy CurrentTarget { get; private set; }

    /// <summary>
    /// 每帧更新：寻找敌人并尝试释放所有就绪的技能
    /// </summary>
    void Update()
    {
        // 寻找最近的敌人
        CurrentTarget = FindNearestEnemy();

        // 获取玩家身上所有技能组件
        Skill[] skills = GetComponents<Skill>();
        // 遍历每个技能
        foreach (Skill skill in skills)
        {
            // 跳过空引用
            if (skill == null)
                continue;

            // 更新技能冷却
            skill.UpdateCooldown();

            // 如果技能未就绪，跳过
            if (!skill.IsReady())
                continue;

            // 获取当前目标
            Enemy target = CurrentTarget;
            // 如果没有目标，跳过
            if (target == null)
                continue;

            // 计算技能发射位置（玩家前方0.5单位）
            Vector3 spawnPosition = transform.position + transform.forward * 0.5f;
            spawnPosition.y = 0.5f;
            // 计算朝向目标的方向
            Vector3 direction = target.transform.position - spawnPosition;
            direction.y = 0f;

            // 如果距离过近，使用玩家前方作为方向
            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;

            // 归一化方向向量
            direction.Normalize();

            // 执行技能
            skill.Execute(spawnPosition, direction);
        }
    }

    /// <summary>
    /// 寻找最近的敌人（在攻击范围内且在摄像机视野内）
    /// </summary>
    Enemy FindNearestEnemy()
    {
        // 获取主摄像机
        Camera cam = Camera.main;
        Plane[] planes = null;
        bool hasPlanes = false;

        // 如果摄像机存在，计算视锥体平面
        if (cam != null)
        {
            planes = GeometryUtility.CalculateFrustumPlanes(cam);
            hasPlanes = true;
        }

        // 获取场景中所有敌人
        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        // 初始化最近距离为搜索半径的平方
        float nearestSqrDist = searchRadius * searchRadius;
        // 攻击范围的平方（用于距离比较优化）
        float attackRangeSqr = attackRange * attackRange;
        Vector3 origin = transform.position;

        // 遍历所有敌人
        foreach (Enemy enemy in enemies)
        {
            // 跳过无效或未激活的敌人
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            // 计算距离（忽略Y轴）
            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            // 如果超出攻击范围，跳过
            if (sqrDist > attackRangeSqr)
                continue;

            // 获取敌人碰撞器
            Collider col = enemy.GetComponent<Collider>();
            if (col == null)
                continue;

            // 如果有摄像机，检查敌人是否在视野内
            if (hasPlanes)
            {
                if (!GeometryUtility.TestPlanesAABB(planes, col.bounds))
                    continue;
            }

            // 如果是最近的敌人，更新记录
            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        // 返回最近的敌人
        return nearest;
    }
}