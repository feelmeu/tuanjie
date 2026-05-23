using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float speed = 8f;
    [SerializeField] float maxDistance = 20f;

    [Header("Collision")]
    [SerializeField] LayerMask obstacleLayerMask;

    Vector3 _direction;
    Vector3 _spawnPosition;
    int _damage;
    bool _active;

    void Awake()
    {
        SphereCollider col = GetComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.5f;
    }

    public void Launch(Vector3 position, Vector3 direction, int damage)
    {
        transform.position = position;
        _direction = direction.normalized;
        _direction.y = 0f;
        _spawnPosition = position;
        _damage = damage;
        _active = true;

        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    void Update()
    {
        if (!_active)
            return;

        transform.position += _direction * speed * Time.deltaTime;

        Vector3 delta = transform.position - _spawnPosition;
        delta.y = 0f;
        if (delta.sqrMagnitude >= maxDistance * maxDistance)
            ReturnToPool();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_active)
            return;

        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null)
                enemy.TakeDamage(_damage);

            ReturnToPool();
            return;
        }

        // 如果碰到障碍物层，回收子弹（不造成伤害）
        if ((obstacleLayerMask.value & (1 << other.gameObject.layer)) != 0)
        {
            ReturnToPool();
            return;
        }

        if (other.CompareTag("Boundary"))
            ReturnToPool();
    }

    void ReturnToPool()
    {
        if (!_active)
            return;

        _active = false;

        if (PoolManager.Instance != null)
            PoolManager.Instance.ProjectilePool.Return(this);
        else
            gameObject.SetActive(false);
    }

    void OnDisable()
    {
        _active = false;
    }
}
