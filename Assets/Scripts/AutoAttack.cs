using UnityEngine;

public class AutoAttack : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] float cooldown = 0.8f;
    [SerializeField] float searchRadius = 30f;
    [SerializeField] int damage = 1;

    float _cooldownTimer;

    void Update()
    {
        _cooldownTimer -= Time.deltaTime;
        if (_cooldownTimer > 0f)
            return;

        Enemy target = FindNearestEnemy();
        if (target == null)
            return;

        FireAt(target);
        _cooldownTimer = cooldown;
    }

    Enemy FindNearestEnemy()
    {
        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        float nearestSqrDist = searchRadius * searchRadius;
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

    void FireAt(Enemy target)
    {
        if (PoolManager.Instance == null)
            return;

        Vector3 direction = target.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = transform.forward;

        direction.Normalize();

        Vector3 spawnPos = transform.position + direction * 0.8f;
        spawnPos.y = 1f;

        Projectile projectile = PoolManager.Instance.ProjectilePool.Get();
        projectile.Launch(spawnPos, direction, damage);
    }
}
