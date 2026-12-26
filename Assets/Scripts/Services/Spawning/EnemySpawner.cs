using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Zenject;

// The one place enemies are born, so that they go through the container.
public class EnemySpawner
{
    private const int SpawnAttempts = 6;
    [Inject] private DiContainer container;

    public Enemy Spawn(Enemy prefab, Vector3 position) => Spawn(prefab, position, Quaternion.identity);

    public Enemy Spawn(Enemy prefab, Vector3 position, Quaternion rotation) =>
        container.InstantiatePrefabForComponent<Enemy>(prefab, position, rotation, null);

    // The multipliers are how much tougher than its prefab the enemy is.
    // Null when there is no NavMesh to stand on.
    public Enemy SpawnFromPortal(Enemy prefab, Portal portal, float health, float damage)
    {
        Vector3 position = portal.SpawnPosition;
        NPCMotor motor = prefab.GetComponent<NPCMotor>();
        NavMeshHit hit;
        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            Vector2 heading = Random.insideUnitCircle.normalized * Random.Range(1f, 3f);
            Vector3 candidate = position + new Vector3(heading.x, 0f, heading.y);
            if (!motor.TrySample(candidate, 4f, out hit))
                continue;

            float offset = Vector3.ProjectOnPlane(hit.position - position, Vector3.up).sqrMagnitude;
            if (offset is >= 1f and <= 9f)
                return SpawnAtPortal(prefab, portal, hit.position, health, damage);
        }

        if (motor.TrySample(position, 6f, out hit))
            return SpawnAtPortal(prefab, portal, hit.position, health, damage);

        Debug.LogWarning($"No NavMesh near enemy portal at {position}");
        return null;
    }

    // One that lives on the map and walks its own route. Null when there is no NavMesh there.
    public Enemy SpawnRoaming(Enemy prefab, IReadOnlyList<Vector3> route, TargetProfile profile)
    {
        if (!prefab.GetComponent<NPCMotor>().TrySample(route[0], 6f, out NavMeshHit hit))
            return null;

        Enemy enemy = Spawn(prefab, hit.position);
        enemy.Roam(route, profile);
        return enemy;
    }

    private Enemy SpawnAtPortal(Enemy prefab, Portal portal, Vector3 point, float health, float damage)
    {
        Enemy enemy = Spawn(prefab, point);
        Scale(enemy, health, damage);
        if (portal.ApproachPoint is Vector3 waypoint)
            enemy.GetComponent<NPCMotor>().SetPortalExit(waypoint);
        return enemy;
    }

    public void Scale(Enemy enemy, float health, float damage)
    {
        enemy.Health.ScaleMax(health);
        if (enemy is NightCreature creature)
            creature.DamageMultiplier = damage;
        foreach (DamageDealer dealer in enemy.GetComponentsInChildren<DamageDealer>(true))
            dealer.Multiplier = damage;
    }
}
