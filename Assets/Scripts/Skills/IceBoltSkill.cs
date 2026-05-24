// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 冰锥技能类：发射冰锥攻击敌人
/// 继承自 Skill 基类，实现具体的冰锥发射逻辑
/// </summary>
public class IceBoltSkill : Skill
{
    /// <summary>
    /// 执行冰锥技能：从对象池获取射弹并发射
    /// </summary>
    /// <param name="spawnPosition">射弹生成位置（玩家前方）</param>
    /// <param name="direction">发射方向（朝向目标）</param>
    public override void Execute(Vector3 spawnPosition, Vector3 direction)
    {
        // 从对象池获取可用射弹
        Projectile proj = GetProjectile(spawnPosition);
        if (proj != null)
        {
            // 使用技能数据初始化射弹（冰锥会应用减速效果）
            proj.Initialize(skillData, direction);
            // 应用运行时参数（穿透、燃烧等）
            ApplyRuntimeParams(proj);
        }
        // 重置冷却计时器，开始下一轮冷却
        ResetCooldown();
    }
}
