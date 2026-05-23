
using UnityEngine;
using System.Collections.Generic;

public class AutoAttack : MonoBehaviour
{
    [Header("Skills")]
    public List<Skill> activeSkills = new List<Skill>();

    [Header("Search")]
    [SerializeField] float searchRadius = 30f;
    [SerializeField] float attackRange = 15f;

    public Enemy CurrentTarget { get; private set; }

    void Update()
    {
        CurrentTarget = FindNearestEnemy();

        foreach (Skill skill in activeSkills)
        {
            if (skill == null)
                continue;

            skill.UpdateCooldown();

            if (!skill.IsReady())
                continue;

            Enemy target = CurrentTarget;
            if (target == null)
                continue;

            Vector3 spawnPosition = transform.position + transform.forward * 0.5f;
            spawnPosition.y = 0.5f;
            Vector3 direction = target.transform.position - spawnPosition;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                direction = transform.forward;

            direction.Normalize();

            skill.Execute(spawnPosition, direction);
        }
    }

    Enemy FindNearestEnemy()
    {
        Camera cam = Camera.main;
        Plane[] planes = null;
        bool hasPlanes = false;

        if (cam != null)
        {
            planes = GeometryUtility.CalculateFrustumPlanes(cam);
            hasPlanes = true;
        }

        Enemy[] enemies = FindObjectsOfType<Enemy>();
        Enemy nearest = null;
        float nearestSqrDist = searchRadius * searchRadius;
        float attackRangeSqr = attackRange * attackRange;
        Vector3 origin = transform.position;

        foreach (Enemy enemy in enemies)
        {
            if (enemy == null || !enemy.gameObject.activeInHierarchy)
                continue;

            Vector3 delta = enemy.transform.position - origin;
            delta.y = 0f;
            float sqrDist = delta.sqrMagnitude;

            if (sqrDist > attackRangeSqr)
                continue;

            Collider col = enemy.GetComponent<Collider>();
            if (col == null)
                continue;

            if (hasPlanes)
            {
                if (!GeometryUtility.TestPlanesAABB(planes, col.bounds))
                    continue;
            }

            if (sqrDist < nearestSqrDist)
            {
                nearestSqrDist = sqrDist;
                nearest = enemy;
            }
        }

        return nearest;
    }
}
