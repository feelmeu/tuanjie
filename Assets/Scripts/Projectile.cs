// 引入必要的命名空间
using UnityEngine;
// 引入哈希集合命名空间（用于记录已穿透的敌人）
using System.Collections.Generic;

/// <summary>
/// 射弹类，负责处理射弹的运动、碰撞检测和特殊效果
/// 支持链式攻击、穿透攻击和燃烧效果
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    // 默认移动速度，当SkillData未提供时使用
    [SerializeField] float speed = 8f;

    [Header("Collision")]
    // 障碍物层掩码，用于检测射弹碰撞障碍物
    [SerializeField] LayerMask obstacleLayerMask;
    // 边界层掩码，用于检测射弹飞出边界
    public LayerMask boundaryLayerMask;

    // 当前技能数据，存储伤害、速度、颜色等参数
    SkillData _skillData;
    // 当前速度（运行时从SkillData获取）
    float _speed;
    // 运动方向
    Vector3 _direction;
    // 剩余生命周期
    float _lifetime;
    // 当前伤害值
    int _damage;
    // 剩余连锁次数
    int _chainCount;
    // 射弹是否激活
    bool _active;

    // 穿透相关运行时参数
    // 剩余穿透次数（每次穿透一个敌人后减1，为0时正常回收）
    int _pierceCount;
    // 每秒燃烧伤害值
    float _burnDamagePerSec;
    // 燃烧持续时间
    float _burnDuration;
    // 已穿透过的敌人集合（防止同一敌人被多次穿透造成重复伤害）
    HashSet<Enemy> _piercedEnemies;

    /// <summary>
    /// 初始化方法：设置碰撞器属性
    /// </summary>
    void Awake()
    {
        // 获取球体碰撞器组件
        SphereCollider col = GetComponent<SphereCollider>();
        // 设置为触发器模式，用于检测碰撞事件
        col.isTrigger = true;
        // 设置碰撞器半径
        col.radius = 0.5f;
    }

    /// <summary>
    /// 发射射弹（简化版本，用于旧代码兼容）
    /// </summary>
    /// <param name="position">发射位置</param>
    /// <param name="direction">发射方向</param>
    /// <param name="damage">伤害值</param>
    public void Launch(Vector3 position, Vector3 direction, int damage)
    {
        // 设置射弹位置
        transform.position = position;
        // 归一化方向向量
        _direction = direction.normalized;
        // 确保Y轴为0（保持在地面平面）
        _direction.y = 0f;
        // 设置伤害值
        _damage = damage;
        // 激活射弹
        _active = true;
        // 使用默认速度
        _speed = speed;
        // 重置生命周期
        _lifetime = 0f;
        // 重置连锁次数
        _chainCount = 0;

        // 如果方向有效，设置射弹朝向
        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    /// <summary>
    /// 初始化射弹（完整版本，使用SkillData参数化）
    /// </summary>
    /// <param name="data">技能数据</param>
    /// <param name="direction">发射方向</param>
    /// <param name="chainCount">连锁次数（-1表示使用SkillData中的默认值）</param>
    public void Initialize(SkillData data, Vector3 direction, int chainCount = -1)
    {
        // 保存技能数据引用
        _skillData = data;
        // 归一化方向向量
        _direction = direction.normalized;
        // 确保Y轴为0
        _direction.y = 0f;
        // 从技能数据获取速度
        _speed = data.projectileSpeed;
        // 从技能数据获取生命周期
        _lifetime = data.lifetime;
        // 从技能数据获取伤害
        _damage = data.damage;
        // 激活射弹
        _active = true;
        // 设置连锁次数（如果传入有效值则使用，否则使用技能数据默认值）
        _chainCount = (chainCount >= 0) ? chainCount : data.chainCount;
        // 重置穿透次数（运行时由 SetRuntimeParams 设置）
        _pierceCount = 0;
        _burnDamagePerSec = 0f;
        _burnDuration = 0f;
        // 初始化已穿透敌人集合
        _piercedEnemies = new HashSet<Enemy>();

        // 获取渲染器组件，设置射弹颜色
        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
            rend.material.color = data.projectileColor;

        // 设置射弹朝向
        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    /// <summary>
    /// 设置运行时参数（穿透和燃烧效果）
    /// 由技能在发射时调用，传递升级后的特殊效果数值
    /// </summary>
    /// <param name="pierceCount">穿透次数</param>
    /// <param name="burnDamage">每秒燃烧伤害</param>
    /// <param name="burnDuration">燃烧持续时间</param>
    public void SetRuntimeParams(int pierceCount, float burnDamage, float burnDuration)
    {
        _pierceCount = pierceCount;
        _burnDamagePerSec = burnDamage;
        _burnDuration = burnDuration;
    }

    /// <summary>
    /// 设置伤害值（用于连锁伤害衰减）
    /// </summary>
    /// <param name="newDamage">新的伤害值</param>
    public void SetDamage(int newDamage)
    {
        _damage = newDamage;
    }

    /// <summary>
    /// 应用伤害衰减（用于穿透）
    /// </summary>
    /// <param name="falloff">衰减系数（0-1）</param>
    private void ApplyDamageFalloff(float falloff)
    {
        _damage = Mathf.RoundToInt(_damage * falloff);
    }

    /// <summary>
    /// 每帧更新：处理射弹移动和生命周期
    /// </summary>
    void Update()
    {
        // 如果射弹未激活，直接返回
        if (!_active)
            return;

        // 获取当前速度（优先使用技能数据中的速度，否则使用默认速度）
        float currentSpeed = (_speed > 0f) ? _speed : speed;
        // 根据方向和速度移动射弹
        transform.position += _direction * currentSpeed * Time.deltaTime;

        // 如果设置了生命周期，进行倒计时
        if (_lifetime > 0f)
        {
            _lifetime -= Time.deltaTime;
            // 生命周期结束，返回对象池
            if (_lifetime <= 0f)
                ReturnToPool();
        }
    }

    /// <summary>
    /// 碰撞检测：处理射弹与其他物体的碰撞
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        Debug.Log("穿透剩余次数: " + _pierceCount);
        // 如果射弹未激活，直接返回
        if (!_active)
            return;

        // 检测是否碰撞到边界层
        if (((1 << other.gameObject.layer) & boundaryLayerMask) != 0)
        {
            ReturnToPool();
            return;
        }

        // 检测是否碰撞到障碍物层
        if ((obstacleLayerMask.value & (1 << other.gameObject.layer)) != 0)
        {
            ReturnToPool();
            return;
        }

        // 检测是否碰撞到敌人
        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null)
            {
                // 检查该敌人是否已被穿透过（防止重复碰撞）
                if (_piercedEnemies != null && _piercedEnemies.Contains(enemy))
                {
                    // 该敌人已被穿透，忽略此次碰撞，不造成伤害也不回收
                    return;
                }

                // 计算要应用的伤害（确保至少为1）
                int damageToApply = (_damage > 0) ? _damage : 1;

                // ========== 穿透逻辑 ==========
                bool shouldPierce = false;
                if (_pierceCount > 0)
                {
                    // 如果该敌人尚未被穿透过
                    if (!_piercedEnemies.Contains(enemy))
                    {
                        // 对敌人造成伤害
                        enemy.TakeDamage(damageToApply);
                        // 显示伤害飘字
                        if (DamageNumberManager.Instance != null)
                        {
                            Color elementColor = (_skillData != null) ? _skillData.projectileColor : Color.white;
                            DamageNumberManager.Instance.ShowDamage(enemy.transform.position + Vector3.up * 1.5f, damageToApply, elementColor);
                        }
                        // 将敌人加入已穿透集合
                        _piercedEnemies.Add(enemy);
                        // 穿透次数减1
                        _pierceCount--;
                        // 应用穿透伤害衰减
                        if (_skillData != null)
                            ApplyDamageFalloff(_skillData.pierceDamageFalloff);
                        // 标记为穿透模式，不回收射弹
                        shouldPierce = true;

                        // 如果有技能数据，应用减速效果
                        if (_skillData != null && _skillData.slowAmount > 0)
                            enemy.ApplySlow(_skillData.slowAmount, _skillData.slowDuration);

                        // 穿透成功，直接返回继续飞行，不执行后续逻辑
                        return;
                    }
                }

                // ========== 非穿透模式：直接造成伤害 ==========
                if (!shouldPierce)
                {
                    enemy.TakeDamage(damageToApply);
                    // 显示伤害飘字
                    if (DamageNumberManager.Instance != null)
                    {
                        Color elementColor = (_skillData != null) ? _skillData.projectileColor : Color.white;
                        DamageNumberManager.Instance.ShowDamage(enemy.transform.position + Vector3.up * 1.5f, damageToApply, elementColor);
                    }

                    // 如果有技能数据，应用减速效果
                    if (_skillData != null && _skillData.slowAmount > 0)
                        enemy.ApplySlow(_skillData.slowAmount, _skillData.slowDuration);
                }

                // ========== 燃烧逻辑 ==========
                if (_burnDamagePerSec > 0 && _burnDuration > 0)
                {
                    enemy.ApplyBurn(_burnDamagePerSec, _burnDuration);
                }

                // ========== 连锁逻辑（保持原有逻辑）==========
                if (_skillData != null && _chainCount > 0)
                {
                    _chainCount--;
                    ChainToNextEnemy(enemy.transform.position);
                }

                // 非穿透模式下，执行完所有逻辑后回收射弹
                ReturnToPool();
                return;
            }
        }
    }

    /// <summary>
    /// 链式攻击：从当前位置寻找下一个目标并发射连锁射弹
    /// </summary>
    /// <param name="fromPosition">起始位置（上一个被击中敌人的位置）</param>
    void ChainToNextEnemy(Vector3 fromPosition)
    {
        // 如果对象池管理器不存在或没有技能数据，直接返回
        if (PoolManager.Instance == null || _skillData == null)
            return;

        // 计算连锁范围的平方（用于距离比较优化）
        float chainRangeSqr = _skillData.chainRange * _skillData.chainRange;
        // 获取场景中所有敌人
        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        float nearestSqrDist = float.MaxValue;
        Vector3 origin = fromPosition;

        // 遍历所有敌人，寻找最近的目标
        foreach (Enemy enemy in enemies)
        {
            // 跳过无效或未激活的敌人
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            // 计算距离（忽略Y轴）
            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            // 如果在连锁范围内且是最近的敌人，记录下来
            if (sqrDist > 0.01f && sqrDist < chainRangeSqr && sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        // 如果找到目标，创建连锁射弹
        if (nearest != null)
        {
            // 计算连锁方向
            Vector3 chainDir = nearest.transform.position - fromPosition;
            chainDir.y = 0f;
            if (chainDir.sqrMagnitude > 0.001f)
                chainDir.Normalize();

            // 从对象池获取射弹
            Projectile chainProjectile = PoolManager.Instance.ProjectilePool.Get();
            // 设置射弹位置（稍微偏移起始位置）
            chainProjectile.transform.position = fromPosition + chainDir * 0.5f;
            // 计算连锁伤害（应用衰减）
            int chainDamage = Mathf.RoundToInt(_damage * _skillData.chainDamageFalloff);
            // 初始化射弹（传递剩余连锁次数）
            chainProjectile.Initialize(_skillData, chainDir, _chainCount);
            // 设置衰减后的伤害
            chainProjectile.SetDamage(chainDamage);
        }
    }

    /// <summary>
    /// 返回对象池：停止射弹并归还到对象池
    /// </summary>
    void ReturnToPool()
    {
        // 如果已经未激活，直接返回
        if (!_active)
            return;

        // 标记为未激活
        _active = false;

        // 如果对象池管理器存在，归还到池
        if (PoolManager.Instance != null)
            PoolManager.Instance.ProjectilePool.Return(this);
        else
            // 否则直接禁用对象
            gameObject.SetActive(false);
    }

    /// <summary>
    /// 对象被禁用时调用：确保状态正确重置
    /// </summary>
    void OnDisable()
    {
        _active = false;
    }
}