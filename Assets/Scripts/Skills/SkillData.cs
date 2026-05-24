
using UnityEngine;

public enum ElementType
{
    Fire,
    Ice,
    Lightning
}

[System.Serializable]
public struct UpgradeStep
{
    public string description;
    public float damageMultiplier;
    public float cooldownMultiplier;
    public float slowAmount;
    public float burnDamagePerSec;
    public float burnDuration;
    public int pierceCount;
    public int chainCountBonus;
    public float areaRadius;
    public float healOnKill;
}

[CreateAssetMenu(fileName = "NewSkillData", menuName = "Skills/Skill Data", order = 1)]
public class SkillData : ScriptableObject
{
    [Header("Basic Info")]
    public string skillName;
    public ElementType element;

    [Header("Combat Stats")]
    public float cooldown;
    public int damage;
    public float projectileSpeed;
    public float lifetime;

    [Header("Visuals")]
    public Color projectileColor;
    public GameObject projectilePrefab;

    [Header("Special Effects (Reserved)")]
    public float slowAmount;
    public float slowDuration;
    public int chainCount;
    public float chainRange = 10f;

    [Header("Upgrade Path")]
    public UpgradeStep[] upgradeSteps;
}
