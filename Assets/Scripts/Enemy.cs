using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Enemy : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 2f;

    [Header("Health")]
    [SerializeField] int maxHealth = 2;

    [Header("Hit Feedback")]
    [SerializeField] float flashDuration = 0.1f;

    [Header("Obstacle Avoidance")]
    [SerializeField] float obstacleCheckRadius = 0.4f;
    [SerializeField] LayerMask obstacleLayerMask;

    Transform _player;
    Renderer _renderer;
    Material _materialInstance;
    Color _originalColor;
    int _currentHealth;
    bool _isActive;

    // 绕行惯性字段
    private Vector3 _steerDirection;
    [SerializeField] private float _steerTimer;

    static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null)
        {
            _materialInstance = _renderer.material;
            _originalColor = GetMaterialColor();
        }
    }

    void OnEnable()
    {
        _currentHealth = maxHealth;
        _isActive = true;

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        _player = playerObj != null ? playerObj.transform : null;
    }

    void Update()
    {
        if (!_isActive || _player == null)
            return;

        // 基础方向：朝向玩家
        Vector3 dirToPlayer = (_player.position - transform.position);
        dirToPlayer.y = 0f;

        if (dirToPlayer.sqrMagnitude < 0.001f)
            return;

        dirToPlayer.Normalize();

        // 障碍物绕行（带惯性）
        if (Physics.CheckSphere(transform.position + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask))
        {
            if (_steerTimer <= 0f)
            {
                Vector3 leftDir = -transform.right;
                Vector3 rightDir = transform.right;
                leftDir.y = 0f;
                rightDir.y = 0f;
                leftDir.Normalize();
                rightDir.Normalize();

                bool leftBlocked = Physics.CheckSphere(transform.position + leftDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);
                bool rightBlocked = Physics.CheckSphere(transform.position + rightDir * obstacleCheckRadius * 1.5f + Vector3.up * 0.5f, obstacleCheckRadius, obstacleLayerMask);

                if (!leftBlocked && !rightBlocked)
                    _steerDirection = (Random.value < 0.5f ? leftDir : rightDir);
                else if (!leftBlocked)
                    _steerDirection = leftDir;
                else if (!rightBlocked)
                    _steerDirection = rightDir;
                else
                    _steerDirection = -dirToPlayer;

                _steerTimer = 0.3f;
            }
            else
            {
                _steerTimer -= Time.deltaTime;
            }

            dirToPlayer = (_steerDirection * 0.7f + dirToPlayer * 0.3f);
            dirToPlayer.y = 0f;
            if (dirToPlayer.sqrMagnitude < 0.0001f)
                return;
            dirToPlayer.Normalize();
        }
        else
        {
            _steerTimer = 0f;
            _steerDirection = Vector3.zero;
        }

        // 应用移动（保持原有的移动方式）
        transform.position += dirToPlayer * moveSpeed * Time.deltaTime;
        transform.rotation = Quaternion.LookRotation(dirToPlayer);
    }

    void SteerAroundObstacles(ref Vector3 directionToPlayer)
    {
        // 所有计算仅在 XZ 平面
        directionToPlayer.y = 0f;
        if (directionToPlayer.sqrMagnitude < 0.0001f)
            return;

        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 若当前位置没有障碍，保持直行
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 侧向方向（XZ 平面）
        Vector3 leftDir = -transform.right;
        Vector3 rightDir = transform.right;
        leftDir.y = 0f;
        rightDir.y = 0f;
        leftDir.Normalize();
        rightDir.Normalize();

        // 在两侧稍远一点的位置检测空隙
        float sideCheckDistance = obstacleCheckRadius * 1.5f;
        Vector3 leftCheckCenter = checkCenter + leftDir * sideCheckDistance;
        Vector3 rightCheckCenter = checkCenter + rightDir * sideCheckDistance;

        // 使用 OverlapSphere 以统计侧向的重叠情况（层掩码限制）
        Collider[] leftHits = Physics.OverlapSphere(leftCheckCenter, obstacleCheckRadius, obstacleLayerMask);
        Collider[] rightHits = Physics.OverlapSphere(rightCheckCenter, obstacleCheckRadius, obstacleLayerMask);

        bool leftClear = leftHits.Length == 0;
        bool rightClear = rightHits.Length == 0;

        Vector3 chosenSide = Vector3.zero;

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
            // 两侧都清闲，选择重叠最少的一侧（实际都为 0 时随机）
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
            // 两侧都被占据：尝试选择重叠较少的一侧（即较小的重叠数量）
            chosenSide = (leftHits.Length <= rightHits.Length) ? leftDir : rightDir;
        }

        if (chosenSide == Vector3.zero)
            return;

        // 调整移动方向为侧向 + 原方向的一半，实现绕行（XZ 面）
        Vector3 adjusted = chosenSide + directionToPlayer * 0.5f;
        adjusted.y = 0f;
        if (adjusted.sqrMagnitude < 0.0001f)
            return;

        directionToPlayer = adjusted.normalized;
    }

    public void TakeDamage(int amount)
    {
        if (!_isActive)
            return;

        _currentHealth -= amount;
        StartCoroutine(FlashWhite());

        if (_currentHealth <= 0)
            ReturnToPool();
    }

    IEnumerator FlashWhite()
    {
        SetMaterialColor(Color.white);
        yield return new WaitForSeconds(flashDuration);
        SetMaterialColor(_originalColor);
    }

    Color GetMaterialColor()
    {
        if (_materialInstance == null)
            return Color.red;

        if (_materialInstance.HasProperty(BaseColorId))
            return _materialInstance.GetColor(BaseColorId);

        return _materialInstance.color;
    }

    void SetMaterialColor(Color color)
    {
        if (_materialInstance == null)
            return;

        if (_materialInstance.HasProperty(BaseColorId))
            _materialInstance.SetColor(BaseColorId, color);
        else
            _materialInstance.color = color;
    }

    void ReturnToPool()
    {
        _isActive = false;
        StopAllCoroutines();
        SetMaterialColor(_originalColor);

        if (PoolManager.Instance != null)
            PoolManager.Instance.EnemyPool.Return(this);
        else
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        _isActive = false;
    }
}
