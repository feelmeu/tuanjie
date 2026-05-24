
using UnityEngine;

public abstract class Skill : MonoBehaviour
{
    public SkillData skillData;
    protected float cooldownTimer;

    protected int upgradeLevel;
    protected int runtimeDamage;
    [SerializeField] protected float runtimeCooldown;
    protected float runtimeSlowAmount, runtimeBurnDamage, runtimeBurnDuration;
    protected int runtimePierceCount, runtimeChainBonus;
    protected float runtimeAreaRadius, runtimeHealOnKill;

    public int UpgradeLevel => upgradeLevel;

    protected virtual void Start()
    {
        if (skillData != null && Mathf.Approximately(runtimeCooldown, 0f) && runtimeDamage == 0)
        {
            Initialize(skillData);
        }
    }

    public virtual void Initialize(SkillData data)
    {
        skillData = data;
        cooldownTimer = 0f;
        upgradeLevel = 0;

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

    public void UpdateCooldown()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public bool IsReady()
    {
        return cooldownTimer <= 0f;
    }

    public abstract void Execute(Vector3 spawnPosition, Vector3 direction);

    protected void ResetCooldown()
    {
        cooldownTimer = runtimeCooldown;
    }

    protected Projectile GetProjectile(Vector3 position)
    {
        Projectile proj = PoolManager.Instance.ProjectilePool.Get();
        if (proj != null)
        {
            proj.transform.position = position;
            proj.gameObject.SetActive(true);
        }
        return proj;
    }

    public virtual void Upgrade()
    {
        if (skillData == null || skillData.upgradeSteps == null || skillData.upgradeSteps.Length == 0)
            return;

        if (upgradeLevel < skillData.upgradeSteps.Length)
        {
            var step = skillData.upgradeSteps[upgradeLevel];
            upgradeLevel++;

            runtimeDamage = Mathf.RoundToInt(runtimeDamage * step.damageMultiplier);
            runtimeCooldown *= step.cooldownMultiplier;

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
