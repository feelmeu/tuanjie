// 引入Unity引擎命名空间，提供所有Unity API的访问权限
using UnityEngine;

// 相机跟随类，负责让相机平滑跟随目标物体（玩家）
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    // 需要跟随的目标变换组件，通常是玩家对象
    [SerializeField] Transform target;

    [Header("Follow")]
    // 相机相对于目标的偏移量，决定相机的位置（高度和距离）
    [SerializeField] Vector3 offset = new Vector3(0f, 12f, -6f);
    // 平滑移动速度，值越大跟随越灵敏，值越小越平滑
    [SerializeField] float smoothSpeed = 8f;

    [Header("View Angle")]
    // 相机的欧拉角旋转值，决定俯视视角的角度
    [SerializeField] Vector3 eulerAngles = new Vector3(60f, 0f, 0f);

    /// <summary>
    /// 初始化方法：在游戏开始时设置相机的初始状态
    /// 主要职责是找到玩家目标并设置初始旋转角度
    /// </summary>
    void Start()
    {
        // 如果Inspector中没有指定目标，需要自动查找玩家
        if (target == null)
        {
            // 通过"Player"标签查找玩家游戏对象
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            // 如果找到玩家，将其transform赋值给target
            if (player != null)
                target = player.transform;
        }

        // 设置相机初始旋转角度为预设的俯视角度
        transform.rotation = Quaternion.Euler(eulerAngles);
    }

    /// <summary>
    /// 延迟更新方法：在所有Update执行完毕后执行，确保目标位置已更新
    /// 主要职责是每帧计算相机应该到达的位置，并平滑移动到该位置
    /// </summary>
    void LateUpdate()
    {
        // 如果没有目标，直接返回不执行任何操作
        if (target == null)
            return;

        // 计算相机期望到达的位置：目标位置加上偏移量
        // 这样相机始终保持在玩家的上方和后方
        Vector3 desiredPosition = target.position + offset;

        // 使用线性插值(Lerp)实现平滑跟随效果
        // 参数：当前位置 → 目标位置 → 插值因子（受速度和时间影响）
        // Time.deltaTime确保移动速度与帧率无关
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        // 每帧更新旋转角度，确保相机始终保持俯视角度
        // 即使目标旋转也不会改变相机视角
        transform.rotation = Quaternion.Euler(eulerAngles);
    }
}