using UnityEngine;

[CreateAssetMenu(menuName = "Data/Unit Config")]
public class UnitConfig : ScriptableObject
{
    [Header("Height")]
    public float modelHeight = 1f;    // 模型视觉高度（用于锁定Y轴）
    public float colliderCenterY = 1f; // 碰撞体中心高度（用于Y轴锁定）
}