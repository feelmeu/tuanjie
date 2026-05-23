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

        Vector3 direction = _player.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        direction.Normalize();
        transform.position += direction * moveSpeed * Time.deltaTime;
        transform.rotation = Quaternion.LookRotation(direction);

        // 在移动（及任何分离逻辑之后）执行障碍物回避
        AvoidObstacles();
    }

    void AvoidObstacles()
    {
        // 保持原始 Y 值
        float originalY = transform.position.y;
        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 如果当前位置没有与障碍物重叠，则无需处理
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 尝试沿敌人面向方向的反方向回退（即向玩家相反方向）
        Vector3 awayDir = -transform.forward;
        awayDir.y = 0f;

        // 如果 forward 不可用（零向量），回退为基于玩家位置的方向
        if (awayDir.sqrMagnitude < 0.0001f)
        {
            if (_player != null)
            {
                awayDir = (transform.position - _player.position);
                awayDir.y = 0f;
                if (awayDir.sqrMagnitude < 0.0001f)
                    return;
            }
            else
            {
                return;
            }
        }
        awayDir.Normalize();

        const float baseStep = 0.3f;
        // 最多尝试 3 次：0.3f, 0.6f, 0.9f
        for (int attempt = 1; attempt <= 3; attempt++)
        {
            float dist = baseStep * attempt;
            Vector3 candidate = transform.position + awayDir * dist;
            candidate.y = originalY;

            Vector3 candidateCenter = candidate + Vector3.up * 0.5f;
            if (!Physics.CheckSphere(candidateCenter, obstacleCheckRadius, obstacleLayerMask))
            {
                transform.position = candidate;
                return;
            }
        }
        // 若三次都仍然重叠，则保持当前位置（不修改其他逻辑）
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
