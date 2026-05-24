// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 元素类型枚举，定义技能的元素属性
/// </summary>
public enum ElementType
{
    Fire,       // 火属性：通常造成燃烧效果
    Ice,        // 冰属性：通常造成减速效果
    Lightning   // 闪电属性：通常造成连锁效果
}

/// <summary>
/// 升级步骤结构体，定义每次升级的参数变化
/// </summary>
[System.Serializable]
public struct UpgradeStep
{
    // 升级描述文本（用于 UI 显示，如"伤害+20%"）
    public string description;
    // 伤害倍率（乘算，如 1.2 表示伤害增加 20%）
    public float damageMultiplier;
    // 冷却倍率（乘算，如 0.8 表示冷却时间减少 20%）
    public float cooldownMultiplier;
    // 减速效果值（0-1 之间，如 0.3 表示减速 30%）
    public float slowAmount;
    // 每秒燃烧伤害（持续伤害）
    public float burnDamagePerSec;
    // 燃烧持续时间（秒）
    public float burnDuration;
    // 穿透敌人数量（0 表示不穿透）
    public int pierceCount;
    // 连锁次数加成（额外连锁的目标数量）
    public int chainCountBonus;
    // 范围效果半径（用于范围伤害或范围减速）
    public float areaRadius;
    // 击杀回复生命值
    public float healOnKill;
}

/// <summary>
/// 技能数据 ScriptableObject，用于配置技能的基础参数和升级路径
/// 在 Unity 编辑器中通过 Assets/Create/Skills/Skill Data 创建
/// </summary>
[CreateAssetMenu(fileName = "NewSkillData", menuName = "Skills/Skill Data", order = 1)]
public class SkillData : ScriptableObject
{
    // ==================== 基础信息 ====================
    [Header("Basic Info")]
    // 技能显示名称
    public string skillName;
    // 技能元素类型（Fire/Ice/Lightning）
    public ElementType element;
    // 1级技能基础效果描述
    public string baseDescription;

    // ==================== 战斗属性 ====================
    [Header("Combat Stats")]
    // 基础冷却时间（秒）
    public float cooldown;
    // 基础伤害值
    public int damage;
    // 射弹飞行速度（单位：米/秒）
    public float projectileSpeed;
    // 射弹存活时间（秒），超过此时间自动销毁
    public float lifetime;

    // ==================== 视觉效果 ====================
    [Header("Visuals")]
    // 射弹颜色（用于动态设置材质颜色）
    public Color projectileColor;
    // 射弹预制体引用
    public GameObject projectilePrefab;

    // ==================== 特殊效果（预留） ====================
    [Header("Special Effects (Reserved)")]
    // 基础减速效果值
    public float slowAmount;
    // 减速持续时间
    public float slowDuration;
    // 基础连锁次数
    public int chainCount;
    // 连锁范围（连锁目标之间的最大距离）
    public float chainRange = 10f;
    // 穿透伤害衰减（每次穿透后伤害乘以此值，0.7 表示衰减30%）
    [Range(0.1f, 1f)]
    public float pierceDamageFalloff = 0.7f;
    // 连锁伤害衰减（每次连锁后伤害乘以此值，0.7 表示衰减30%）
    [Range(0.1f, 1f)]
    public float chainDamageFalloff = 0.7f;

    // ==================== 升级路径 ====================
    [Header("Upgrade Path")]
    // 升级步骤数组（最多 5 个元素，对应 5 个等级）
    public UpgradeStep[] upgradeSteps;
}
