
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float speed = 8f;
    [SerializeField] float maxDistance = 20f;

    [Header("Collision")]
    [SerializeField] LayerMask obstacleLayerMask;

    SkillData _skillData;
    float _speed;
    Vector3 _direction;
    float _lifetime;
    int _damage;
    Vector3 _spawnPosition;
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
        _speed = speed;

        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    public void Initialize(SkillData data, Vector3 direction)
    {
        _skillData = data;
        _direction = direction.normalized;
        _direction.y = 0f;
        _speed = data.projectileSpeed;
        _lifetime = data.lifetime;
        _damage = data.damage;
        _spawnPosition = transform.position;
        _active = true;

        Renderer rend = GetComponent<Renderer>();
        if (rend != null)
            rend.material.color = data.projectileColor;

        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    void Update()
    {
        if (!_active)
            return;

        float currentSpeed = (_speed > 0f) ? _speed : speed;
        transform.position += _direction * currentSpeed * Time.deltaTime;

        if (_lifetime > 0f)
        {
            Vector3 delta = transform.position - _spawnPosition;
            delta.y = 0f;
            if (delta.sqrMagnitude >= _lifetime * _lifetime)
                ReturnToPool();
        }
        else
        {
            Vector3 delta = transform.position - _spawnPosition;
            delta.y = 0f;
            if (delta.sqrMagnitude >= maxDistance * maxDistance)
                ReturnToPool();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_active)
            return;

        if (other.CompareTag("Enemy"))
        {
            Enemy enemy = other.GetComponent<Enemy>();
            if (enemy != null)
            {
                int damageToApply = (_damage > 0) ? _damage : 1;
                enemy.TakeDamage(damageToApply);

                if (_skillData != null)
                {
                    if (_skillData.slowAmount > 0)
                        enemy.ApplySlow(_skillData.slowAmount, _skillData.slowDuration);

                    if (_skillData.chainCount > 0)
                        ChainToNextEnemy(enemy.transform.position);
                }
            }

            ReturnToPool();
            return;
        }

        if ((obstacleLayerMask.value & (1 << other.gameObject.layer)) != 0)
        {
            ReturnToPool();
            return;
        }

        if (other.CompareTag("Boundary"))
            ReturnToPool();
    }

    void ChainToNextEnemy(Vector3 fromPosition)
    {
        if (PoolManager.Instance == null)
            return;

        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        float nearestSqrDist = float.MaxValue;
        Vector3 origin = fromPosition;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            if (sqrDist < nearestSqrDist && sqrDist > 0.01f)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        if (nearest != null)
        {
            Vector3 chainDir = nearest.transform.position - fromPosition;
            chainDir.y = 0f;
            if (chainDir.sqrMagnitude > 0.001f)
                chainDir.Normalize();

            Projectile chainProjectile = PoolManager.Instance.ProjectilePool.Get();
            chainProjectile.transform.position = fromPosition + chainDir * 0.5f;
            chainProjectile.Initialize(_skillData, chainDir);
        }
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
