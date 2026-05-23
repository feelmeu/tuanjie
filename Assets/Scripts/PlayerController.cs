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

    CharacterController _controller;
    int _currentHealth;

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
        HandleMovement();
        HandleRotation();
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
