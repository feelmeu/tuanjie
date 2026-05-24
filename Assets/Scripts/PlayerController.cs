// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 玩家控制器类，负责处理玩家的移动、旋转、经验系统和碰撞规避
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    // ==================== 移动相关字段 ====================
    [Header("Movement")]
    // 玩家移动速度（单位：米/秒）
    [SerializeField] float moveSpeed = 5f;

    // ==================== 旋转相关字段 ====================
    [Header("Rotation")]
    // 玩家旋转速度（用于平滑转向）
    [SerializeField] float rotationSpeed = 10f;

    // ==================== 生命值相关字段 ====================
    [Header("Health")]
    // 最大生命值
    [SerializeField] int maxHealth = 10;

    // ==================== 经验系统相关字段 ====================
    [Header("Experience")]
    // 等级进度数据 ScriptableObject 引用
    public LevelProgressionData levelProgressionData;
    // 当前等级所需的最大经验值（运行时从 levelProgressionData 获取）
    int currentMaxExperience;
    // 当前已获得的经验值
    [SerializeField] int currentExperience = 0;

    // ==================== 单位配置相关字段 ====================
    [Header("Unit Config")]
    // 单位配置（包含高度等数据）
    public UnitConfig unitConfig;
    // 目标高度（用于锁定Y轴）
    float _targetHeight;

    // ==================== 障碍物规避相关字段 ====================
    [Header("Obstacle Avoidance")]
    // 障碍物检测半径（球形检测的范围）
    [SerializeField] float obstacleCheckRadius = 0.3f;
    // 障碍物层掩码（用于识别哪些是障碍物）
    [SerializeField] LayerMask obstacleLayerMask;

    // ==================== 私有运行时变量 ====================
    // 角色控制器组件引用
    CharacterController _controller;
    // 当前生命值（运行时可变）
    int _currentHealth;
    // 上一帧的位置（用于障碍物规避时的回退）
    Vector3 _previousPosition;
    // 最后移动方向（用于无目标时的朝向保持）
    Vector3 _lastMoveDirection;
    // 待处理的升级次数计数（用于连续升级）
    private int pendingUpgradeCount = 0;

    // ==================== 公共属性（供其他脚本访问） ====================
    // 当前生命值属性（只读，外部只能通过 TakeDamage 减少）
    public int CurrentHealth => _currentHealth;
    // 最大生命值属性（只读）
    public int MaxHealth => maxHealth;
    // 当前经验值属性（只读）
    public int CurrentExperience => currentExperience;
    // 当前等级最大经验属性（只读）
    public int MaxExperience => currentMaxExperience;
    // 玩家等级属性（可读，内部可写）
    public int PlayerLevel { get; private set; } = 1;
    // 是否有待处理的升级
    public bool HasPendingUpgrade => pendingUpgradeCount > 0;

    /// <summary>
    /// 初始化方法：游戏启动时调用一次，设置角色控制器和初始状态
    /// </summary>
    void Awake()
    {
        // 获取角色控制器组件（需要提前挂载在同一游戏对象上）
        _controller = GetComponent<CharacterController>();
        // 设置角色控制器胶囊高度为2米
        _controller.height = 2f;
        // 设置角色控制器胶囊半径为0.5米
        _controller.radius = 0.5f;
        // 设置角色控制器中心位置为本地坐标原点（胶囊居中）
        _controller.center = Vector3.zero;
        // 初始化当前生命值为最大生命值
        _currentHealth = maxHealth;
        // 根据等级进度数据初始化当前最大经验值
        if (levelProgressionData != null && levelProgressionData.experienceRequired != null &&
            PlayerLevel - 1 < levelProgressionData.experienceRequired.Length)
        {
            currentMaxExperience = levelProgressionData.experienceRequired[PlayerLevel - 1];
        }
        else
        {
            currentMaxExperience = 100;
        }

        // 初始化目标高度（从配置读取或使用默认值）
        _targetHeight = (unitConfig != null) ? unitConfig.colliderCenterY : 1f;
        
        // 设置玩家初始高度（避免角色陷入地面）
        Vector3 pos = transform.position;
        pos.y = _targetHeight;
        transform.position = pos;
    }

    /// <summary>
    /// 每帧更新：处理移动、旋转和边界限制
    /// </summary>
    void Update()
    {
        // 记录当前位置用于后续障碍物规避（如果被卡住可以回退）
        _previousPosition = transform.position;

        // 处理移动逻辑（从键盘或虚拟摇杆获取输入并移动）
        HandleMovement();
        // 处理旋转逻辑（面向敌人或移动方向）
        HandleRotation();

        // 边界限制：将玩家限制在 -45 到 45 的正方形范围内
        float halfBoundary = 45f;
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -halfBoundary, halfBoundary);
        clampedPosition.z = Mathf.Clamp(clampedPosition.z, -halfBoundary, halfBoundary);
        transform.position = clampedPosition;

        // 处理障碍物规避（检测是否卡在障碍物中，如果是则回退）
        AvoidObstacles();

#if UNITY_EDITOR
        // 按 R 键快速获得 1000 经验值（仅在编辑器中生效，用于测试升级）
        if (Input.GetKeyDown(KeyCode.R))
        {
            GainExperience(1000);
        }
#endif

        // 锁定 Y 坐标为目标高度（防止移动时高度变化）
        Vector3 pos = transform.position;
        pos.y = _targetHeight;
        transform.position = pos;
    }

    /// <summary>
    /// 读取移动输入：支持键盘和虚拟摇杆双输入自动切换
    /// </summary>
    /// <returns>归一化的移动方向向量（仅在 XZ 平面上有值）</returns>
    protected virtual Vector3 ReadMoveInput()
    {
        // 获取键盘水平轴输入（A/D 或方向键左右，返回 -1 到 1）
        float horizontal = Input.GetAxis("Horizontal");
        // 获取键盘垂直轴输入（W/S 或方向键上下，返回 -1 到 1）
        float vertical = Input.GetAxis("Vertical");

        // 创建移动方向向量（Y 轴为 0，保持在水平面上移动）
        Vector3 moveDir = new Vector3(horizontal, 0f, vertical);
        // 归一化处理（防止斜向移动时速度过快，保持和对角线方向速度一致）
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        // ========== 方案 A：键盘优先，摇杆备用（默认启用）==========
        // 如果键盘输入接近零（没有按下移动键），则尝试使用虚拟摇杆输入
        if (moveDir.sqrMagnitude < 0.01f && VirtualJoystick.Instance != null)
        {
            // 获取虚拟摇杆的输入方向
            Vector2 joystickInput = VirtualJoystick.Instance.InputDirection;
            // 如果摇杆输入有效（摇杆被推动）
            if (joystickInput.sqrMagnitude > 0.01f)
            {
                // 将摇杆的 2D 输入转换为 3D 移动方向（X 为水平，Z 为前后）
                moveDir = new Vector3(joystickInput.x, 0f, joystickInput.y);
            }
        }

        // ========== 方案 B：输入叠加（取消注释下方代码，注释上方方案 A）==========
        // 如果需要键盘和摇杆同时生效，可以使用叠加方案
        // Vector2 joystickInput = Vector2.zero;
        // if (VirtualJoystick.Instance != null)
        //     joystickInput = VirtualJoystick.Instance.InputDirection;
        //
        // Vector3 keyboardInput = moveDir;
        // Vector3 combined = keyboardInput + new Vector3(joystickInput.x, 0f, joystickInput.y);
        // moveDir = combined.sqrMagnitude > 1f ? combined.normalized : combined;

        // 返回最终的移动方向向量
        return moveDir;
    }

    /// <summary>
    /// 处理玩家移动：读取输入并使用角色控制器移动
    /// </summary>
    void HandleMovement()
    {
        // 获取移动输入（键盘或虚拟摇杆）
        Vector3 moveDir = ReadMoveInput();
        // 记录最后有效移动方向（用于无目标时保持朝向）
        if (moveDir.sqrMagnitude > 0.001f)
            _lastMoveDirection = moveDir;
        // 使用角色控制器的 Move 方法移动（乘以速度和时间增量）
        _controller.Move(moveDir * moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// 处理玩家旋转：攻击时面向敌人，无目标时面向移动方向
    /// </summary>
    void HandleRotation()
    {
        // 获取自动攻击组件（用于检测是否有攻击目标）
        AutoAttack autoAttack = GetComponent<AutoAttack>();

        // 如果存在自动攻击组件且当前有攻击目标
        if (autoAttack != null && autoAttack.CurrentTarget != null)
        {
            // 计算朝向目标的方向向量
            Vector3 direction = autoAttack.CurrentTarget.transform.position - transform.position;
            direction.y = 0f; // 忽略高度差，只在水平面上转向

            // 如果距离过近（平方小于 0.001），不旋转避免抖动
            if (direction.sqrMagnitude < 0.001f)
                return;

            // 根据方向计算目标旋转（四元数，朝向目标）
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            // 使用 SLerp 平滑旋转到目标方向（rotationSpeed 控制旋转速度）
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
            return; // 有目标时直接返回，不处理无目标的情况
        }

        // 如果没有攻击目标但有移动方向，朝向移动方向旋转
        if (_lastMoveDirection.sqrMagnitude > 0.001f)
        {
            // 计算面向移动方向的目标旋转
            Quaternion targetRotation = Quaternion.LookRotation(_lastMoveDirection);
            // 平滑旋转到移动方向
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// 障碍物规避：检测碰撞并回退到安全位置
    /// 当玩家卡在障碍物中时，尝试回退到上一帧的位置
    /// </summary>
    void AvoidObstacles()
    {
        // 保存原始 Y 坐标（高度），因为回退时需要保持原高度
        float originalY = transform.position.y;
        // 检测中心位置（角色中心偏上 0.5 米，避免只检测脚部）
        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 如果当前位置没有障碍物，直接返回（不需要规避）
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 最大尝试次数（逐次从近到远尝试回退位置）
        const int maxAttempts = 5;

        // 尝试在当前位置和上一帧位置之间找到安全位置
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            // 计算插值因子（1/maxAttempts 最远，attempt/maxAttempts 越来越近）
            float t = (float)attempt / (float)maxAttempts;
            // 在上一帧位置和当前位置之间线性插值
            Vector3 candidate = Vector3.Lerp(transform.position, _previousPosition, t);
            candidate.y = originalY; // 保持原始高度

            // 检查候选位置是否安全（无障碍物）
            Vector3 candidateCenter = candidate + Vector3.up * 0.5f;
            if (!Physics.CheckSphere(candidateCenter, obstacleCheckRadius, obstacleLayerMask))
            {
                // 找到安全位置，移动过去
                transform.position = candidate;
                return;
            }
        }

        // 如果所有尝试都失败（都被障碍物阻挡），强制回退到上一帧位置
        Vector3 finalPos = _previousPosition;
        finalPos.y = originalY;
        transform.position = finalPos;
    }

    /// <summary>
    /// 获取经验值：处理升级逻辑和经验溢出
    /// 当经验值达到当前等级上限时，自动触发升级
    /// </summary>
    /// <param name="amount">获得的经验值数量</param>
    public void GainExperience(int amount)
    {
        // 添加经验值
        currentExperience += amount;
        // 输出调试信息
        Debug.Log($"经验 +{amount}，当前 {currentExperience}/{currentMaxExperience}");

        // 循环检查是否可以升级（支持连续升级，经验溢出时可能一次升多级）
        while (currentExperience >= currentMaxExperience)
        {
            Debug.Log("升级！");
            // 扣除升级所需经验（保留溢出经验用于下一级）
            currentExperience -= currentMaxExperience;
            // 玩家等级提升
            PlayerLevel++;
            // 根据新的玩家等级重新计算所需经验
            if (levelProgressionData != null && levelProgressionData.experienceRequired != null &&
                PlayerLevel - 1 < levelProgressionData.experienceRequired.Length)
            {
                currentMaxExperience = levelProgressionData.experienceRequired[PlayerLevel - 1];
            }
            else
            {
                currentMaxExperience = Mathf.RoundToInt(currentMaxExperience * 1.2f);
            }
            // 每升一级，计数加1
            pendingUpgradeCount++;
        }

        // 循环结束后，如果有待处理升级，调用升级面板
        if (pendingUpgradeCount > 0 && UpgradeManager.Instance != null)
        {
            UpgradeManager.Instance.ShowUpgradePanel();
        }
    }

    /// <summary>
    /// 完成升级：当升级面板关闭时调用，减少待处理计数
    /// </summary>
    public void CompleteUpgrade()
    {
        pendingUpgradeCount--;
    }

    /// <summary>
    /// 受到伤害：减少生命值，如果生命值归零则死亡
    /// </summary>
    /// <param name="amount">伤害值（正值）</param>
    public void TakeDamage(int amount)
    {
        // 减少生命值
        _currentHealth -= amount;
        // 输出调试信息
        Debug.Log($"受到伤害 {amount}，剩余生命 {_currentHealth}");
        // 如果生命值小于等于 0，触发死亡
        if (_currentHealth <= 0)
            Die();
    }

    /// <summary>
    /// 死亡处理：禁用玩家控制器
    /// </summary>
    void Die()
    {
        // 禁用组件（停止 Update 执行）
        enabled = false;
        // 输出调试信息
        Debug.Log("Player defeated!");
        // TODO: 未来可扩展：播放死亡动画、显示游戏结束界面等
    }
}
