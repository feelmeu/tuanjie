// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 技能基类，定义技能的核心行为和升级系统
/// 所有具体技能（如火球、冰锥、闪电）都继承此类
/// </summary>
public abstract class Skill : MonoBehaviour
{
    // 技能数据配置（ScriptableObject）
    public SkillData skillData;
    // 冷却计时器
    protected float cooldownTimer;

    // 当前升级等级
    protected int upgradeLevel;
    // 运行时伤害值（受升级影响）
    protected int runtimeDamage;
    // 运行时冷却时间（受升级影响）
    [SerializeField] protected float runtimeCooldown;
    // 运行时特殊效果参数（减速、燃烧等）
    protected float runtimeSlowAmount, runtimeBurnDamage, runtimeBurnDuration;
    protected int runtimePierceCount, runtimeChainBonus;
    protected float runtimeAreaRadius, runtimeHealOnKill;

    // 当前升级等级属性（只读）
    public int UpgradeLevel => upgradeLevel;

    /// <summary>
    /// 自动初始化：当手动挂载技能组件时自动调用初始化
    /// </summary>
    protected virtual void Start()
    {
        // 如果已设置skillData但未初始化（runtimeCooldown为默认0且runtimeDamage为0），则自动初始化
        if (skillData != null && Mathf.Approximately(runtimeCooldown, 0f) && runtimeDamage == 0)
        {
            Initialize(skillData);
        }
    }

    /// <summary>
    /// 初始化技能：设置初始参数
    /// </summary>
    /// <param name="data">技能数据</param>
    public virtual void Initialize(SkillData data)
    {
        // 保存技能数据引用
        skillData = data;
        // 重置冷却计时器
        cooldownTimer = 0f;
        // 重置升级等级
        upgradeLevel = 0;

        // 初始化运行时参数（从技能数据获取初始值）
        runtimeDamage = data.damage;
        runtimeCooldown = data.cooldown;
        runtimeSlowAmount = data.slowAmount;
        runtimeBurnDamage = 0f;
        runtimeBurnDuration = 0f;
        runtimePierceCount = 0;
        runtimeChainBonus = 0;
        runtimeAreaRadius = 0f;
        runtimeHealOnKill = 0f;
    }

    /// <summary>
    /// 更新冷却时间（每帧调用）
    /// </summary>
    public void UpdateCooldown()
    {
        // 如果冷却计时器大于0，减少冷却时间
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    /// <summary>
    /// 检查技能是否就绪（冷却完成）
    /// </summary>
    public bool IsReady()
    {
        return cooldownTimer <= 0f;
    }

    /// <summary>
    /// 执行技能（抽象方法，由子类实现）
    /// </summary>
    /// <param name="spawnPosition">发射位置</param>
    /// <param name="direction">发射方向</param>
    public abstract void Execute(Vector3 spawnPosition, Vector3 direction);

    /// <summary>
    /// 重置冷却时间（技能释放后调用）
    /// </summary>
    protected void ResetCooldown()
    {
        cooldownTimer = runtimeCooldown;
    }

    /// <summary>
    /// 从对象池获取射弹
    /// </summary>
    /// <param name="position">射弹生成位置</param>
    /// <returns>射弹对象</returns>
    protected Projectile GetProjectile(Vector3 position)
    {
        // 从对象池获取射弹
        Projectile proj = PoolManager.Instance.ProjectilePool.Get();
        if (proj != null)
        {
            // 设置射弹位置
            proj.transform.position = position;
            // 激活射弹
            proj.gameObject.SetActive(true);
        }
        return proj;
    }

    /// <summary>
    /// 升级技能：应用升级步骤的参数修改
    /// </summary>
    public virtual void Upgrade()
    {
        // 如果没有技能数据或升级步骤，直接返回
        if (skillData == null || skillData.upgradeSteps == null || skillData.upgradeSteps.Length == 0)
            return;

        // 如果当前等级小于最大升级次数
        if (upgradeLevel < skillData.upgradeSteps.Length)
        {
            // 获取当前升级步骤
            var step = skillData.upgradeSteps[upgradeLevel];
            // 升级等级加1
            upgradeLevel++;

            // 应用升级修改
            runtimeDamage = Mathf.RoundToInt(runtimeDamage * step.damageMultiplier);
            runtimeCooldown *= step.cooldownMultiplier;

            // 更新特殊效果参数
            runtimeSlowAmount = step.slowAmount;
            runtimeBurnDamage = step.burnDamagePerSec;
            runtimeBurnDuration = step.burnDuration;
            runtimePierceCount = step.pierceCount;
            runtimeChainBonus = step.chainCountBonus;
            runtimeAreaRadius = step.areaRadius;
            runtimeHealOnKill = step.healOnKill;
        }
    }
}