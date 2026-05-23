using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 5f;

    [Header("Rotation")]
    [SerializeField] float rotationSpeed = 10f;

    [Header("Health")]
    [SerializeField] int maxHealth = 10;

    [Header("Obstacle Avoidance")]
    [SerializeField] float obstacleCheckRadius = 0.3f;
    [SerializeField] LayerMask obstacleLayerMask;

    CharacterController _controller;
    int _currentHealth;

    Vector3 _previousPosition;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;

    void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _controller.height = 2f;
        _controller.radius = 0.5f;
        _controller.center = Vector3.zero;
        _currentHealth = maxHealth;

        Vector3 pos = transform.position;
        pos.y = 1f;
        transform.position = pos;
    }

    void Update()
    {
        // 记录移动前位置（上一帧或移动前的位置）
        _previousPosition = transform.position;

        HandleMovement();
        HandleRotation();

        // 边界限制 (场地 90x90，半场 45)
        float halfBoundary = 45f;
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -halfBoundary, halfBoundary);
        clampedPosition.z = Mathf.Clamp(clampedPosition.z, -halfBoundary, halfBoundary);
        transform.position = clampedPosition;

        // 在移动与边界钳制之后执行障碍物回避
        AvoidObstacles();
    }

    protected virtual Vector3 ReadMoveInput()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDir = new Vector3(horizontal, 0f, vertical);
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        return moveDir;
    }

    void HandleMovement()
    {
        Vector3 moveDir = ReadMoveInput();
        _controller.Move(moveDir * moveSpeed * Time.deltaTime);
    }

    void HandleRotation()
    {
        Enemy nearest = FindNearestEnemy();
        if (nearest == null)
            return;

        Vector3 direction = nearest.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime);
    }

    void AvoidObstacles()
    {
        // 保持原始 Y 值
        float originalY = transform.position.y;
        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        // 初次检测：如果当前位置没有与障碍物重叠，则无需回退
        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        // 若重叠，则逐步回退到移动前位置，直至不重叠或超过最大尝试次数
        const int maxAttempts = 5;

        // 使用插值从当前位置逐步回退到 _previousPosition
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            float t = (float)attempt / (float)maxAttempts;
            Vector3 candidate = Vector3.Lerp(transform.position, _previousPosition, t);
            candidate.y = originalY;

            Vector3 candidateCenter = candidate + Vector3.up * 0.5f;
            if (!Physics.CheckSphere(candidateCenter, obstacleCheckRadius, obstacleLayerMask))
            {
                transform.position = candidate;
                return;
            }
        }

        // 达到最大尝试次数后，回退到移动前位置（作为最终回退）
        Vector3 finalPos = _previousPosition;
        finalPos.y = originalY;
        transform.position = finalPos;
    }

    Enemy FindNearestEnemy()
    {
        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        float nearestSqrDist = float.MaxValue;
        Vector3 origin = transform.position;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        return nearest;
    }

    public void TakeDamage(int amount)
    {
        _currentHealth -= amount;
        if (_currentHealth <= 0)
            Die();
    }

    void Die()
    {
        enabled = false;
        Debug.Log("Player defeated!");
    }
}
