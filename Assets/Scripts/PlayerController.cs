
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

    [Header("Experience")]
    [SerializeField] int baseMaxExperience = 100;
    [SerializeField] float experienceGrowthRate = 1.2f;
    int maxExperience;
    [SerializeField] int currentExperience = 0;

    [Header("Obstacle Avoidance")]
    [SerializeField] float obstacleCheckRadius = 0.3f;
    [SerializeField] LayerMask obstacleLayerMask;

    CharacterController _controller;
    int _currentHealth;

    Vector3 _previousPosition;
    Vector3 _lastMoveDirection;

    public int CurrentHealth => _currentHealth;
    public int MaxHealth => maxHealth;
    public int CurrentExperience => currentExperience;
    public int MaxExperience => maxExperience;

    void Awake()
    {
        _controller = GetComponent<CharacterController>();
        _controller.height = 2f;
        _controller.radius = 0.5f;
        _controller.center = Vector3.zero;
        _currentHealth = maxHealth;
        maxExperience = baseMaxExperience;

        Vector3 pos = transform.position;
        pos.y = 1f;
        transform.position = pos;
    }

    void Update()
    {
        _previousPosition = transform.position;

        HandleMovement();
        HandleRotation();

        float halfBoundary = 45f;
        Vector3 clampedPosition = transform.position;
        clampedPosition.x = Mathf.Clamp(clampedPosition.x, -halfBoundary, halfBoundary);
        clampedPosition.z = Mathf.Clamp(clampedPosition.z, -halfBoundary, halfBoundary);
        transform.position = clampedPosition;

        AvoidObstacles();
    }

    protected virtual Vector3 ReadMoveInput()
    {
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        Vector3 moveDir = new Vector3(horizontal, 0f, vertical);
        if (moveDir.sqrMagnitude > 1f)
            moveDir.Normalize();

        // ========== 方案 A：键盘优先，摇杆备用（默认启用）==========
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

    void HandleMovement()
    {
        Vector3 moveDir = ReadMoveInput();
        if (moveDir.sqrMagnitude > 0.001f)
            _lastMoveDirection = moveDir;
        _controller.Move(moveDir * moveSpeed * Time.deltaTime);
    }

    void HandleRotation()
    {
        AutoAttack autoAttack = GetComponent<AutoAttack>();

        if (autoAttack != null && autoAttack.CurrentTarget != null)
        {
            Vector3 direction = autoAttack.CurrentTarget.transform.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
            return;
        }

        if (_lastMoveDirection.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(_lastMoveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }
    }

    void AvoidObstacles()
    {
        float originalY = transform.position.y;
        Vector3 checkCenter = transform.position + Vector3.up * 0.5f;

        if (!Physics.CheckSphere(checkCenter, obstacleCheckRadius, obstacleLayerMask))
            return;

        const int maxAttempts = 5;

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

        Vector3 finalPos = _previousPosition;
        finalPos.y = originalY;
        transform.position = finalPos;
    }

    public void GainExperience(int amount)
    {
        currentExperience += amount;
        Debug.Log($"经验 +{amount}，当前 {currentExperience}/{maxExperience}");
        while (currentExperience >= maxExperience)
        {
            Debug.Log("升级！");
            currentExperience -= maxExperience;
            maxExperience = Mathf.RoundToInt(maxExperience * experienceGrowthRate);
            if (UpgradeManager.Instance != null)
                UpgradeManager.Instance.ShowUpgradePanel();
        }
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
