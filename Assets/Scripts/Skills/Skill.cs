// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 技能基类，定义技能的核心行为和升级系统
/// 所有具体技能（如火球、冰锥、闪电）都继承此类
/// </summary>
public abstract class Skill : MonoBehaviour
{
    // ==================== 技能数据字段 ====================
    // 技能数据配置（从 ScriptableObject 引用，包含技能的基础参数和升级步骤）
    public SkillData skillData;
    // 冷却计时器（运行时使用，记录距离下次可释放的剩余时间）
    protected float cooldownTimer;

    // ==================== 运行时数值字段 ====================
    // 当前升级等级（1-5，对应 upgradeSteps 数组索引 0-4）
    protected int upgradeLevel;
    // 运行时伤害值（受升级影响，会根据 upgradeSteps 中的伤害倍率计算）
    protected int runtimeDamage;
    // 运行时冷却时间（受升级影响，会根据 upgradeSteps 中的冷却倍率计算）
    [SerializeField] protected float runtimeCooldown;
    // 运行时特殊效果参数（减速、燃烧等效果的值）
    protected float runtimeSlowAmount;        // 减速百分比（0-1 之间）
    protected float runtimeBurnDamage;        // 每秒燃烧伤害
    protected float runtimeBurnDuration;      // 燃烧持续时间
    protected int runtimePierceCount;         // 穿透敌人数量
    protected int runtimeChainBonus;         // 连锁次数加成
    protected float runtimeAreaRadius;        // 范围效果半径
    protected float runtimeHealOnKill;       // 击杀回复生命值

    // ==================== 公共属性 ====================
    // 当前升级等级属性（只读，供外部查询技能升级状态）
    public int UpgradeLevel => upgradeLevel;

    /// <summary>
    /// 自动初始化：当手动挂载技能组件时自动调用初始化
    /// 检测技能数据是否存在但运行时参数未初始化时，自动执行初始化
    /// </summary>
    protected virtual void Start()
    {
        // 如果已设置 skillData 但未初始化（runtimeCooldown 为默认 0 且 runtimeDamage 为 0），则自动初始化
        // 使用 Mathf.Approximately 进行浮点数比较，检测是否未修改过
        if (skillData != null && Mathf.Approximately(runtimeCooldown, 0f) && runtimeDamage == 0)
        {
            Initialize(skillData);
        }
    }

    /// <summary>
    /// 初始化技能：设置初始参数，建立与 SkillData 的连接
    /// </summary>
    /// <param name="data">技能数据 ScriptableObject</param>
    public virtual void Initialize(SkillData data)
    {
        // 保存技能数据引用
        skillData = data;
        // 重置冷却计时器为 0（表示技能初始就绪）
        cooldownTimer = 0f;
        // 重置升级等级为 0（表示还未升级，使用的是基础数值）
        upgradeLevel = 0;

        // 从技能数据获取初始值，初始化运行时参数
        runtimeDamage = data.damage;                 // 基础伤害
        runtimeCooldown = data.cooldown;              // 基础冷却时间
        runtimeSlowAmount = data.slowAmount;          // 基础减速值（如果有）
        runtimeBurnDamage = 0f;                       // 初始无燃烧伤害
        runtimeBurnDuration = 0f;                     // 初始无燃烧持续时间
        runtimePierceCount = 0;                       // 初始无穿透
        runtimeChainBonus = 0;                        // 初始无连锁加成
        runtimeAreaRadius = 0f;                       // 初始无范围效果
        runtimeHealOnKill = 0f;                       // 初始无击杀回复
    }

    /// <summary>
    /// 更新冷却时间（每帧调用）
    /// 在 AutoAttack 的 Update 中被调用，减少冷却计时器
    /// </summary>
    public void UpdateCooldown()
    {
        // 如果冷却计时器大于 0，减少冷却时间（减去本帧耗时）
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    /// <summary>
    /// 检查技能是否就绪（冷却完成）
    /// </summary>
    /// <returns>如果冷却计时器 <= 0，返回 true，表示可以释放</returns>
    public bool IsReady()
    {
        return cooldownTimer <= 0f;
    }

    /// <summary>
    /// 执行技能（抽象方法，由子类实现具体发射逻辑）
    /// </summary>
    /// <param name="spawnPosition">射弹生成位置</param>
    /// <param name="direction">发射方向（归一化向量）</param>
    public abstract void Execute(Vector3 spawnPosition, Vector3 direction);

    /// <summary>
    /// 重置冷却时间（技能释放后调用）
    /// 将计时器设置为运行时冷却值，开始下一轮冷却
    /// </summary>
    protected void ResetCooldown()
    {
        cooldownTimer = runtimeCooldown;
    }

    /// <summary>
    /// 从对象池获取射弹（工厂方法，封装对象池获取逻辑）
    /// </summary>
    /// <param name="position">射弹生成位置</param>
    /// <returns>可用的射弹对象，如果池为空则返回 null</returns>
    protected Projectile GetProjectile(Vector3 position)
    {
        // 从 PoolManager 单例的对象池获取射弹
        Projectile proj = PoolManager.Instance.ProjectilePool.Get();
        if (proj != null)
        {
            // 设置射弹位置为指定位置
            proj.transform.position = position;
            // 激活射弹游戏对象（开始飞行）
            proj.gameObject.SetActive(true);
        }
        return proj;
    }

    /// <summary>
    /// 将运行时参数（穿透、燃烧等）应用到射弹上
    /// 由子类重写以实现特定的参数传递逻辑
    /// </summary>
    /// <param name="proj">目标射弹</param>
    protected virtual void ApplyRuntimeParams(Projectile proj)
    {
        // 将当前技能组件上的运行时参数传递给射弹
        proj.SetRuntimeParams(runtimePierceCount, runtimeBurnDamage, runtimeBurnDuration);
    }

    /// <summary>
    /// 升级技能：应用当前升级步骤的参数修改
    /// 根据 upgradeLevel 从 upgradeSteps 数组获取对应的升级配置
    /// </summary>
    public virtual void Upgrade()
    {
        // 安全检查：如果没有技能数据或升级步骤数组为空，直接返回
        if (skillData == null || skillData.upgradeSteps == null || skillData.upgradeSteps.Length == 0)
            return;

        // 如果当前等级小于最大升级次数（数组长度），可以继续升级
        if (upgradeLevel < skillData.upgradeSteps.Length)
        {
            // 获取当前升级步骤（数组索引 = 等级 - 1）
            var step = skillData.upgradeSteps[upgradeLevel];
            // 升级等级加 1
            upgradeLevel++;

            // 应用升级修改：伤害使用乘算（叠加效果）
            runtimeDamage = Mathf.RoundToInt(runtimeDamage * step.damageMultiplier);
            // 冷却使用乘算（降低冷却时间）
            runtimeCooldown *= step.cooldownMultiplier;

            // 更新特殊效果参数（烬步提供的是绝对值或增量）
            runtimeSlowAmount = step.slowAmount;           // 减速效果
            runtimeBurnDamage = step.burnDamagePerSec;     // 每秒燃烧伤害
            runtimeBurnDuration = step.burnDuration;      // 燃烧持续时间
            runtimePierceCount = step.pierceCount;         // 穿透数量
            runtimeChainBonus = step.chainCountBonus;      // 连锁次数加成
            runtimeAreaRadius = step.areaRadius;           // 范围半径
            runtimeHealOnKill = step.healOnKill;          // 击杀回复生命值
        }
    }
}
