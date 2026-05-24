// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 火球技能类：发射火球攻击敌人
/// 继承自Skill基类，实现Execute方法
/// </summary>
public class FireballSkill : Skill
{
    /// <summary>
    /// 执行火球技能：生成射弹并发射
    /// </summary>
    /// <param name="spawnPosition">发射位置</param>
    /// <param name="direction">发射方向</param>
    public override void Execute(Vector3 spawnPosition, Vector3 direction)
    {
        // 从对象池获取射弹
        Projectile proj = GetProjectile(spawnPosition);
        if (proj != null)
        {
            // 使用技能数据初始化射弹
            proj.Initialize(skillData, direction);
        }
        // 重置冷却时间
        ResetCooldown();
    }
}