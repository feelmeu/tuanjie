
using UnityEngine;

public class IceBoltSkill : Skill
{
    public override void Execute(Vector3 spawnPosition, Vector3 direction)
    {
        Projectile proj = GetProjectile(spawnPosition);
        if (proj != null)
        {
            proj.Initialize(skillData, direction);
        }
        ResetCooldown();
    }
}
