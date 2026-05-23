
using UnityEngine;

public abstract class Skill : MonoBehaviour
{
    public SkillData skillData;
    protected float cooldownTimer;

    public virtual void Initialize(SkillData data)
    {
        skillData = data;
        cooldownTimer = 0f;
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
        cooldownTimer = skillData.cooldown;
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
}
