// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 等级进度数据 ScriptableObject，用于定义升级所需经验值曲线
/// 在 Unity 编辑器中通过 Assets/Create/Data/Level Progression 创建
/// </summary>
[CreateAssetMenu(menuName = "Data/Level Progression")]
public class LevelProgressionData : ScriptableObject
{
    // 每级所需经验数组，索引 0 表示 1→2 级所需经验，索引 1 表示 2→3 级所需经验，以此类推
    // 数组长度代表最大可升级到的等级数（数组长度 + 1）
    public int[] experienceRequired;
}
