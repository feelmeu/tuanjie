// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 玩家控制器类，负责处理玩家的移动、旋转、经验系统和碰撞规避
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    // 玩家移动速度
    [SerializeField] float moveSpeed = 5f;

    [Header("Rotation")]
    // 玩家旋转速度
    [SerializeField] float rotationSpeed = 10f;

    [Header("Health")]
    // 最大生命值
    [SerializeField] int maxHealth = 10;

    [Header("Experience")]
    // 基础最大经验值（升级所需经验）
    [SerializeField] int baseMaxExperience = 100;
    // 经验增长倍率（每级所需经验的增长系数）
    [SerializeField] float experienceGrowthRate = 1.2f;
    // 当前等级所需的最大经验值
    int maxExperience;
    // 当前经验值
    [SerializeField] int currentExperience = 0;

    [Header("Obstacle Avoidance")]
    // 障碍物检测半径
    [SerializeField] float obstacleCheckRadius = 0.3f;
    // 障碍物层掩码
    [SerializeField] LayerMask obstacleLayerMask;

    // 角色控制器组件引用
    CharacterController _controller;
    // 当前生命值
    int _currentHealth;

    // 上一帧的位置（用于障碍物规避）
    Vector3 _previousPosition;
    // 最后移动方向（用于无目标时的朝向）
    Vector3 _lastMoveDirection;

    // 当前生命值属性（只读）
    public int CurrentHealth => _currentHealth;
    // 最大生命值属性（只读）
    public int MaxHealth => maxHealth;
    // 当前经验值属性（只读）
    public int CurrentExperience => currentExperience;
    // 当前等级最大经验属性（只读）
    public int MaxExperience => maxExperience;

    /// <summary>
    /// 初始化方法：设置角色控制器和初始状态
    /// </summary>
    void Awake()
    {
        // 获取角色控制器组件
        _controller = GetComponent<CharacterController>();
        // 设置角色控制器高度
        _controller.height = 2f;
        // 设置角色控制器半径
        _controller.radius = 0.5f;
        // 设置角色控制器中心位置
        _controller.center = Vector3.zero;
        // 初始化生命值为最大值
        _currentHealth = maxHealth;
        // 初始化最大经验值为基础值
        maxExperience = baseMaxExperience;

        // 设置玩家初始高度为1（避免陷入地面）
        Vector3 pos = transform.position;
        pos.y = 1f;
        transform.position = pos;
    }

    /// <summary>
    /// 每帧更新：处理移动、旋转和边界限制
    /// </summary>
    void Update()
    {
        // 记录当前位置用于障碍物规避
        _previousPosition = transform.position;

        // 处理移动逻辑
        HandleMovement();
        // 处理旋转逻辑
        HandleRotation();

        // 边界限制：将玩家限制在-45到45的范围内
        float halfBoundary = 45f;
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -halfBoundary, halfBoundary);
        clampedPosition.z = Mathf.Clamp(clampedPosition.z, -halfBoundary, halfBoundary);
        transform.position = clampedPosition;

        // 处理障碍物规避
        AvoidObstacles();
    }

    /// <summary>
    /// 读取移动输入：支持键盘和虚拟摇杆双输入
    /// </summary>
    protected virtual Vector3 ReadMoveInput()
    {
        // 获取键盘水平轴输入（A/D或方向键）
        float horizontal = Input.GetAxis("Horizontal");
        // 获取键盘垂直轴输入（W/S或方向键）
        float vertical = Input.GetAxis("Vertical");

        // 创建移动方向向量
        Vector3 moveDir = new Vector3(horizontal, 0f, vertical);
        // 归一化处理（防止斜向移动速度过快）
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        // ========== 方案 A：键盘优先，摇杆备用（默认启用）==========
        // 如果键盘输入接近零，尝试使用虚拟摇杆输入
        if (moveDir.sqrMagnitude < 0.01f && VirtualJoystick.Instance != null)
        {
            Vector2 joystickInput = VirtualJoystick.Instance.InputDirection;
            if (joystickInput.sqrMagnitude > 0.01f)
            {
                moveDir = new Vector3(joystickInput.x, 0f, joystickInput.y);
            }
        }

        // ========== 方案 B：输入叠加（取消注释下方代码，注释上方方案 A）==========
        // Vector2 joystickInput = Vector2.zero;
        // if (VirtualJoystick.Instance != null)
        //     joystickInput = VirtualJoystick.Instance.InputDirection;
        //
        // Vector3 keyboardInput = moveDir;
        // Vector3 combined = keyboardInput + new Vector3(joystickInput.x, 0f, joystickInput.y);
        // moveDir = combined.sqrMagnitude > 1f ? combined.normalized : combined;

        return moveDir;
    }

    /// <summary>
    /// 处理玩家移动
    /// </summary>
    void HandleMovement()
    {
        // 获取移动输入
        Vector3 moveDir = ReadMoveInput();
        // 记录最后移动方向（用于无目标时的朝向）
        if (moveDir.sqrMagnitude > 0.001f)
            _lastMoveDirection = moveDir;
        // 使用角色控制器移动
        _controller.Move(moveDir * moveSpeed * Time.deltaTime);
    }

    /// <summary>
    /// 处理玩家旋转：攻击时面向敌人，无目标时面向移动方向
    /// </summary>
    void HandleRotation()
    {
        // 获取自动攻击组件
        AutoAttack autoAttack = GetComponent<AutoAttack>();

        // 如果有自动攻击组件且有当前目标
        if (autoAttack != null && autoAttack.CurrentTarget != null)
        {
            // 计算朝向目标的方向
            Vector3 direction = autoAttack.CurrentTarget.transform.position - transform.position;
            direction.y = 0f;

            // 如果距离过近，不旋转
            if (direction.sqrMagnitude < 0.001f)
                return;

            // 计算目标旋转
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            // 平滑旋转
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
            return;
        }

        // 如果没有目标但有移动方向，朝向移动方向
        if (_lastMoveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(_lastMoveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }

    /// <summary>
    /// 障碍物规避：检测碰撞并回退到安全位置
    /// </summary>
    void AvoidObstacles()
    {
        // 保存原始Y坐标
        float originalY = transform.position.y;
        // 检测中心位置（角色中心偏上）
        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 如果当前位置没有障碍物，直接返回
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 最大尝试次数
        const int maxAttempts = 5;

        // 尝试在当前位置和上一帧位置之间找到安全位置
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            float t = (float)attempt / (float)maxAttempts;
            // 在当前位置和上一帧位置之间插值
            Vector3 candidate = Vector3.Lerp(transform.position, _previousPosition, t);
            candidate.y = originalY;

            // 检查候选位置是否安全
            Vector3 candidateCenter = candidate + Vector3.up * 0.5f;
            if (!Physics.CheckSphere(candidateCenter, obstacleCheckRadius, obstacleLayerMask))
            {
                // 找到安全位置，移动过去
                transform.position = candidate;
                return;
            }
        }

        // 如果所有尝试都失败，回退到上一帧位置
        Vector3 finalPos = _previousPosition;
        finalPos.y = originalY;
        transform.position = finalPos;
    }

    /// <summary>
    /// 获取经验值：处理升级逻辑和经验溢出
    /// </summary>
    /// <param name="amount">获得的经验值</param>
    public void GainExperience(int amount)
    {
        // 添加经验值
        currentExperience += amount;
        // 输出调试信息
        Debug.Log($"经验 +{amount}，当前 {currentExperience}/{maxExperience}");
        
        // 循环检查是否可以升级（支持连续升级）
        while (currentExperience >= maxExperience)
        {
            Debug.Log("升级！");
            // 扣除升级所需经验（保留溢出经验）
            currentExperience -= maxExperience;
            // 计算下一级所需经验（递增）
            maxExperience = Mathf.RoundToInt(maxExperience * experienceGrowthRate);
            // 显示升级面板
            if (UpgradeManager.Instance != null)
                UpgradeManager.Instance.ShowUpgradePanel();
        }
    }

    /// <summary>
    /// 受到伤害
    /// </summary>
    /// <param name="amount">伤害值</param>
    public void TakeDamage(int amount)
    {
        // 减少生命值
        _currentHealth -= amount;
        // 如果生命值小于等于0，死亡
        if (_currentHealth <= 0)
            Die();
    }

    /// <summary>
    /// 死亡处理
    /// </summary>
    void Die()
    {
        // 禁用组件
        enabled = false;
        // 输出调试信息
        Debug.Log("Player defeated!");
    }
}