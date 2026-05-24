// 引入协程支持的命名空间
using System.Collections;
// 引入Unity引擎命名空间
using UnityEngine;

/// <summary>
/// 敌人类，负责处理敌人的移动、受伤、减速效果和对象池管理
/// 包含避障逻辑和朝向玩家的行为
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Enemy : MonoBehaviour
{
    [Header("Movement")]
    // 敌人移动速度
    [SerializeField] float moveSpeed = 2f;

    [Header("Health")]
    // 最大生命值
    [SerializeField] int maxHealth = 2;

    [Header("Hit Feedback")]
    // 受伤闪烁持续时间
    [SerializeField] float flashDuration = 0.1f;

    [Header("Obstacle Avoidance")]
    // 障碍物检测半径
    [SerializeField] float obstacleCheckRadius = 0.4f;
    // 障碍物层掩码
    [SerializeField] LayerMask obstacleLayerMask;

    [Header("Separation")]
    // 推离检测半径
    float separationRadius = 1.2f;
    // 推离力度
    [SerializeField] float separationStrength = 0.3f;
    // 基于模型半径的倍率
    [SerializeField] float separationRadiusMultiplier = 2.5f;

    [Header("Unit Config")]
    // 单位配置（包含高度等数据）
    public UnitConfig unitConfig;

    // 玩家变换组件引用
    Transform _player;
    // 渲染器组件引用
    Renderer _renderer;
    // 材质实例（用于颜色修改）
    Material _materialInstance;
    // 原始颜色（用于受伤后恢复颜色）
    Color _originalColor;
    // 当前生命值
    int _currentHealth;
    // 敌人是否激活
    bool _isActive;
    // 目标高度（用于锁定Y轴）
    float _targetHeight;

    // 减速效果计时器
    float _slowTimer;
    // 减速百分比（0-1）
    float _slowPercent;
    // 原始速度（用于减速后恢复）
    float _originalSpeed;
    // 避障转向方向
    Vector3 _steerDirection;
    // 避障转向计时器
    float _steerTimer;

    // 燃烧相关字段
    // 燃烧协程引用（用于停止协程）
    Coroutine _burnCoroutine;

    // Shader颜色属性ID（用于高效修改材质颜色）
    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    /// <summary>
    /// 初始化方法：获取组件引用并保存初始状态
    /// </summary>
    void Awake()
    {
        // 获取渲染器组件
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
        {
            // 创建材质实例（避免修改共享材质）
            _materialInstance = _renderer.material;
            // 保存原始颜色
            _originalColor = GetMaterialColor();
        }
        // 保存原始速度
        _originalSpeed = moveSpeed;

        // 临时测试：让敌人减速50%，持续99秒
        //ApplySlow(0.9f, 99f);
    }

    /// <summary>
    /// 对象启用时调用：重置状态并查找玩家
    /// </summary>
    void OnEnable()
    {
        // 重置生命值为最大值
        _currentHealth = maxHealth;
        // 标记为激活状态
        _isActive = true;
        // 恢复原始速度
        moveSpeed = _originalSpeed;

        // 查找玩家对象
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        _player = playerObj != null ? playerObj.transform : null;
        
        // 初始化目标高度（从配置读取或使用默认值）
        _targetHeight = (unitConfig != null) ? unitConfig.colliderCenterY : 0.5f;
        
        // 基于模型半径自动设置分离半径
        if (unitConfig != null)
        {
            separationRadius = unitConfig.modelRadius * separationRadiusMultiplier;
        }
        else
        {
            separationRadius = 1.2f;
        }
    }

    /// <summary>
    /// 每帧更新：处理移动、减速和避障逻辑
    /// </summary>
    void Update()
    {
        // 如果未激活或找不到玩家，直接返回
        if (!_isActive || _player == null)
            return;

        // 处理减速效果
        if (_slowTimer > 0)
        {
            // 减速计时器倒计时
            _slowTimer -= Time.deltaTime;
            // 应用减速
            moveSpeed = _originalSpeed * (1f - _slowPercent);
        }
        else
        {
            // 减速结束，恢复原始速度
            moveSpeed = _originalSpeed;
        }

        // 计算朝向玩家的方向
        Vector3 dirToPlayer = (_player.position - transform.position);
        // 忽略Y轴（保持在地面平面）
        dirToPlayer.y = 0f;

        // 如果距离过近，不移动
        if (dirToPlayer.sqrMagnitude < 0.001f)
            return;

        // 归一化方向向量
        dirToPlayer.Normalize();

        // 障碍物检测：检测当前位置周围是否有障碍物
        if (Physics.CheckSphere(transform.position + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask))
        {
            // 如果需要重新选择避障方向
            if (_steerTimer <= 0f)
            {
                // 计算左右方向
                Vector3 leftDir = -transform.right;
                Vector3 rightDir = transform.right;
                leftDir.y = 0f;
                rightDir.y = 0f;
                leftDir.Normalize();
                rightDir.Normalize();

                // 检测左右两侧是否有障碍物
                bool leftBlocked = Physics.CheckSphere(transform.position + leftDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);
                bool rightBlocked = Physics.CheckSphere(transform.position + rightDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);

                // 根据障碍物情况选择转向方向
                if (!leftBlocked && !rightBlocked)
                    _steerDirection = (Random.value < 0.5f ? leftDir : rightDir);
                else if (!leftBlocked)
                    _steerDirection = leftDir;
                else if (!rightBlocked)
                    _steerDirection = rightDir;
                else
                    _steerDirection = -dirToPlayer;

                // 设置转向持续时间
                _steerTimer = 0.3f;
            }
            else
            {
                // 转向计时器倒计时
                _steerTimer -= Time.deltaTime;
            }

            // 混合避障方向和朝向玩家方向
            dirToPlayer = (_steerDirection * 0.7f + dirToPlayer * 0.3f);
            dirToPlayer.y = 0f;
            if (dirToPlayer.sqrMagnitude < 0.0001f)
                return;
            dirToPlayer.Normalize();
        }
        else
        {
            // 没有障碍物，重置转向状态
            _steerTimer = 0f;
            _steerDirection = Vector3.zero;
        }

        // 添加敌人互相推离逻辑
        Vector3 separation = GetSeparationVector();
        Vector3 finalDirection = dirToPlayer + separation;
        finalDirection.y = 0;
        finalDirection.Normalize();

        // 移动敌人
        transform.position += finalDirection * moveSpeed * Time.deltaTime;
        // 朝向移动方向
        transform.rotation = Quaternion.LookRotation(finalDirection);
        
        // 锁定 Y 坐标为目标高度（防止移动时高度变化）
        Vector3 pos = transform.position;
        pos.y = _targetHeight;
        transform.position = pos;
    }

    /// <summary>
    /// 障碍物规避方法（备用实现，当前未使用）
    /// </summary>
    void SteerAroundObstacles(ref Vector3 directionToPlayer)
    {
        directionToPlayer.y = 0f;
        if (directionToPlayer.sqrMagnitude < 0.0001f)
            return;

        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 如果没有障碍物，直接返回
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 计算左右方向
        Vector3 leftDir = -transform.right;
        Vector3 rightDir = transform.right;
        leftDir.y = 0f;
        rightDir.y = 0f;
        leftDir.Normalize();
        rightDir.Normalize();

        // 计算检测位置
        float sideCheckDistance = obstacleCheckRadius * 1.5f;
        Vector3 leftCheckCenter = checkCenter + leftDir * sideCheckDistance;
        Vector3 rightCheckCenter = checkCenter + rightDir * sideCheckDistance;

        // 检测左右两侧的障碍物
        Collider[] leftHits = Physics.OverlapSphere(leftCheckCenter, obstacleCheckRadius, obstacleLayerMask);
        Collider[] rightHits = Physics.OverlapSphere(rightCheckCenter, obstacleCheckRadius, obstacleLayerMask);

        bool leftClear = leftHits.Length == 0;
        bool rightClear = rightHits.Length == 0;

        Vector3 chosenSide = Vector3.zero;

        // 根据障碍物情况选择方向
        if (leftClear && !rightClear)
        {
            chosenSide = leftDir;
        }
        else if (rightClear && !leftClear)
        {
            chosenSide = rightDir;
        }
        else if (leftClear && rightClear)
        {
            if (leftHits.Length == rightHits.Length)
            {
                chosenSide = (Random.value < 0.5f) ? leftDir : rightDir;
            }
            else
            {
                chosenSide = (leftHits.Length < rightHits.Length) ? leftDir : rightDir;
            }
        }
        else
        {
            chosenSide = (leftHits.Length <= rightHits.Length) ? leftDir : rightDir;
        }

        if (chosenSide == Vector3.zero)
            return;

        // 混合避障方向和原始方向
        Vector3 adjusted = chosenSide + directionToPlayer * 0.5f;
        adjusted.y = 0f;
        if (adjusted.sqrMagnitude < 0.0001f)
            return;

        directionToPlayer = adjusted.normalized;
    }

    /// <summary>
    /// 应用减速效果
    /// </summary>
    /// <param name="percent">减速百分比（0-1）</param>
    /// <param name="duration">减速持续时间</param>
    public void ApplySlow(float percent, float duration)
    {
        _slowPercent = percent;
        _slowTimer = duration;
    }

    /// <summary>
    /// 应用燃烧效果：每秒造成持续伤害，持续指定时间
    /// 使用协程实现，可以叠加刷新持续时间
    /// </summary>
    /// <param name="damagePerSec">每秒造成的伤害值</param>
    /// <param name="duration">燃烧持续时间（秒）</param>
    public void ApplyBurn(float damagePerSec, float duration)
    {
        // 如果已经有燃烧协程在运行，先停止它
        if (_burnCoroutine != null)
        {
            StopCoroutine(_burnCoroutine);
        }
        // 启动新的燃烧协程
        _burnCoroutine = StartCoroutine(BurnCoroutine(damagePerSec, duration));
    }

    /// <summary>
    /// 燃烧协程：每秒造成伤害，持续指定时间
    /// </summary>
    /// <param name="damagePerSec">每秒造成的伤害值</param>
    /// <param name="duration">燃烧持续时间（秒）</param>
    IEnumerator BurnCoroutine(float damagePerSec, float duration)
    {
        // 保存初始伤害值用于计算
        float remainingDuration = duration;
        // 伤害间隔为1秒
        float tickInterval = 1f;
        // 累计已造成的伤害
        float totalDamage = 0f;

        // 循环直到燃烧持续时间结束
        while (remainingDuration > 0)
        {
            // 等待1秒（tick间隔）
            yield return new WaitForSeconds(tickInterval);

            // 如果敌人已死亡或未激活，停止协程
            if (!_isActive)
                yield break;

            // 重新检查剩余时间（可能在等待期间发生变化）
            remainingDuration -= tickInterval;
            if (remainingDuration <= 0)
                break;

            // 累计总伤害
            totalDamage += damagePerSec;
            // 调用 TakeDamage 造成伤害（使用整数伤害值）
            TakeDamage(Mathf.RoundToInt(damagePerSec));

            // 如果敌人已死亡，停止协程
            if (!_isActive)
                yield break;
        }

        // 燃烧结束，清空协程引用
        _burnCoroutine = null;
    }

    /// <summary>
    /// 受到伤害
    /// </summary>
    /// <param name="amount">伤害值</param>
    public void TakeDamage(int amount)
    {
        // 如果未激活，不处理伤害
        if (!_isActive)
            return;

        // 减少生命值
        _currentHealth -= amount;
        // 播放受伤闪烁效果
        StartCoroutine(FlashWhite());

        // 如果生命值小于等于0，返回对象池
        if (_currentHealth <= 0)
            ReturnToPool();
    }

    /// <summary>
    /// 受伤闪烁协程：闪烁白色后恢复原色
    /// </summary>
    IEnumerator FlashWhite()
    {
        // 设置为白色
        SetMaterialColor(Color.white);
        // 等待闪烁持续时间
        yield return new WaitForSeconds(flashDuration);
        // 恢复原始颜色
        SetMaterialColor(_originalColor);
    }

    /// <summary>
    /// 获取材质颜色（支持Standard和URP着色器）
    /// </summary>
    Color GetMaterialColor()
    {
        if (_materialInstance == null)
            return Color.red;

        // 优先使用_BaseColor属性（URP着色器）
        if (_materialInstance.HasProperty(BaseColorId))
            return _materialInstance.GetColor(BaseColorId);

        // 备用：使用color属性（Standard着色器）
        return _materialInstance.color;
    }

    /// <summary>
    /// 设置材质颜色
    /// </summary>
    void SetMaterialColor(Color color)
    {
        if (_materialInstance == null)
            return;

        if (_materialInstance.HasProperty(BaseColorId))
            _materialInstance.SetColor(BaseColorId, color);
        else
            _materialInstance.color = color;
    }

    /// <summary>
    /// 返回对象池：清理状态并生成经验球
    /// </summary>
    void ReturnToPool()
    {
        // 标记为未激活
        _isActive = false;
        // 重置减速状态
        _slowTimer = 0f;
        _slowPercent = 0f;
        // 停止燃烧协程
        if (_burnCoroutine != null)
        {
            StopCoroutine(_burnCoroutine);
            _burnCoroutine = null;
        }
        // 停止所有协程
        StopAllCoroutines();
        // 恢复原始颜色
        SetMaterialColor(_originalColor);

        // 如果对象池管理器存在，生成经验球
        if (PoolManager.Instance != null)
        {
            ExperienceOrb orb = PoolManager.Instance.ExperienceOrbPool.Get();
            if (orb != null)
            {
                // 设置经验球位置为敌人位置
                orb.transform.position = transform.position;
                // 激活经验球
                orb.gameObject.SetActive(true);
            }
        }

        // 返回敌人对象池
        if (PoolManager.Instance != null)
            PoolManager.Instance.EnemyPool.Return(this);
        else
            gameObject.SetActive(false);
    }

    /// <summary>
    /// 获取敌人互相推离的排斥力向量
    /// </summary>
    /// <returns>排斥力向量</returns>
    Vector3 GetSeparationVector()
    {
        Vector3 separation = Vector3.zero;
        
        // 检测附近的碰撞体
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, separationRadius);
        
        foreach (Collider col in hitColliders)
        {
            // 跳过自己
            if (col.gameObject == gameObject)
                continue;
                
            // 检查是否有 Enemy 组件
            Enemy otherEnemy = col.GetComponent<Enemy>();
            if (otherEnemy == null)
                continue;
                
            // 计算远离方向，忽略 Y 轴
            Vector3 direction = transform.position - otherEnemy.transform.position;
            direction.y = 0f;
            
            // 距离越近推力越大
            float distance = direction.magnitude;
            if (distance > 0.01f)
            {
                float weight = (separationRadius - distance) / separationRadius;
                separation += direction.normalized * weight * separationStrength;
            }
        }
        
        // 限制最大长度，防止推力过大
        if (separation.sqrMagnitude > separationStrength * separationStrength)
        {
            separation = separation.normalized * separationStrength;
        }
        
        return separation;
    }

    /// <summary>
    /// 对象被禁用时调用：确保状态正确重置
    /// </summary>
    void OnDisable()
    {
        _isActive = false;
        // 确保停止燃烧协程
        if (_burnCoroutine != null)
        {
            StopCoroutine(_burnCoroutine);
            _burnCoroutine = null;
        }
    }
}