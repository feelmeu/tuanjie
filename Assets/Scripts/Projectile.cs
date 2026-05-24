
using UnityEngine;

[RequireComponent(typeof(SphereCollider))]
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float speed = 8f;

    [Header("Collision")]
    [SerializeField] LayerMask obstacleLayerMask;
    public LayerMask boundaryLayerMask;

    SkillData _skillData;
    float _speed;
    Vector3 _direction;
    float _lifetime;
    int _damage;
    int _chainCount;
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
        _damage = damage;
        _active = true;
        _speed = speed;
        _lifetime = 0f;
        _chainCount = 0;

        if (_direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(_direction);
    }

    public void Initialize(SkillData data, Vector3 direction, int chainCount = -1)
    {
        _skillData = data;
        _direction = direction.normalized;
        _direction.y = 0f;
        _speed = data.projectileSpeed;
        _lifetime = data.lifetime;
        _damage = data.damage;
        _active = true;
        _chainCount = (chainCount >= 0) ? chainCount : data.chainCount;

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
            _lifetime -= Time.deltaTime;
            if (_lifetime <= 0f)
                ReturnToPool();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!_active)
            return;

        if (((1 << other.gameObject.layer) & boundaryLayerMask) != 0)
        {
            ReturnToPool();
            return;
        }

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

                    if (_chainCount > 0)
                    {
                        _chainCount--;
                        ChainToNextEnemy(enemy.transform.position);
                    }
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
    }

    void ChainToNextEnemy(Vector3 fromPosition)
    {
        if (PoolManager.Instance == null || _skillData == null)
            return;

        float chainRangeSqr = _skillData.chainRange * _skillData.chainRange;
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

            if (sqrDist > 0.01f && sqrDist < chainRangeSqr && sqrDist < nearestSqrDist)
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
            chainProjectile.Initialize(_skillData, chainDir, _chainCount);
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
