// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 经验球类：表示从死亡敌人掉落的经验值拾取物
/// 玩家靠近时会被吸引，接触时给予玩家经验值
/// </summary>
public class ExperienceOrb : MonoBehaviour
{
    // ==================== 吸引相关字段 ====================
    [Header("Attraction")]
    [SerializeField] float attractRange = 3f;      // 吸引范围（玩家进入此范围后经验球被吸引）
    [SerializeField] float moveSpeed = 8f;          // 吸引移动速度
    [SerializeField] int experienceAmount = 10;     // 给予的经验值数量

    // ==================== 浮动动画字段 ====================
    [Header("Float Animation")]
    [SerializeField] float floatAmplitude = 0.1f;   // 浮动振幅（上下浮动的高度）
    [SerializeField] float floatFrequency = 2f;     // 浮动频率（每秒完整波动次数）

    // ==================== 私有运行时变量 ====================
    // 玩家 Transform 引用（用于计算距离和吸引方向）
    Transform _player;
    // 初始位置（浮动动画的基准点）
    Vector3 _startPosition;
    // 随机相位偏移（让多个经验球浮动不同步，更自然）
    float _floatOffset;

    /// <summary>
    /// 当对象从对象池取出激活时调用
    /// </summary>
    void OnEnable()
    {
        // 查找玩家对象并获取其 Transform
        _player = GameObject.FindGameObjectWithTag("Player")?.transform;
        // 记录当前全局位置作为浮动基准
        _startPosition = transform.position;
        // 生成随机相位偏移（0 到 2π 之间，避免所有球同步浮动）
        _floatOffset = Random.Range(0f, Mathf.PI * 2f);
    }

    /// <summary>
    /// 每帧更新：检测玩家距离，执行吸引或浮动动画
    /// </summary>
    void Update()
    {
        // 如果玩家引用无效（玩家死亡或不存在），执行浮动动画后返回
        if (_player == null)
        {
            FloatAnimation();
            return;
        }

        // 获取玩家和经验球的水平位置（忽略 Y 轴高度）
        Vector3 playerPos = _player.position;
        playerPos.y = 0f;
        Vector3 myPos = transform.position;
        myPos.y = 0f;

        // 计算两者之间的水平距离
        float distance = Vector3.Distance(myPos, playerPos);

        // 如果玩家在吸引范围内，被吸引向玩家移动
        if (distance <= attractRange)
        {
            // 计算朝向玩家的方向向量
            Vector3 direction = playerPos - myPos;
            direction.y = 0f;

            // 归一化方向向量
            if (direction.sqrMagnitude > 0.001f)
                direction.Normalize();

            // 使用 transform.position += 移动（符合不使用物理的规则）
            transform.position += direction * moveSpeed * Time.deltaTime;
            // 保持 Y 轴为初始高度（只在水平面移动）
            transform.position = new Vector3(transform.position.x, _startPosition.y, transform.position.z);

            // 如果距离足够近（接触判定），吸收经验球
            if (distance < 0.3f)
            {
                // 获取玩家控制器并给予经验
                PlayerController playerController = _player.GetComponent<PlayerController>();
                if (playerController != null)
                {
                    playerController.GainExperience(experienceAmount);
                }
                // 将经验球归还到对象池
                if (PoolManager.Instance != null)
                    PoolManager.Instance.ExperienceOrbPool.Return(this);
                else
                    // 如果池管理器无效，直接禁用对象
                    gameObject.SetActive(false);
            }
        }
        // 如果玩家不在吸引范围内，执行浮动动画
        else
        {
            FloatAnimation();
        }
    }

    /// <summary>
    /// 浮动动画：在初始位置上下轻微浮动
    /// 使用正弦函数实现平滑的上下浮动效果
    /// </summary>
    void FloatAnimation()
    {
        // 计算浮动后的 Y 轴位置：基准高度 + 正弦波动
        // Time.time * floatFrequency 控制波动速度
        // _floatOffset 提供随机起始相位
        float floatY = _startPosition.y + Mathf.Sin(Time.time * floatFrequency + _floatOffset) * floatAmplitude;
        // 更新全局位置（X 和 Z 保持为初始位置）
        transform.position = new Vector3(_startPosition.x, floatY, _startPosition.z);
    }
}
