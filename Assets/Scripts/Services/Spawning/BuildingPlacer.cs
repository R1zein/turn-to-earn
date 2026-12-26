using System.Collections.Generic;
using UnityEngine;
using Zenject;

// The one place buildings and their ghosts are born. Both go through the
// container: walls inject WallCorners and WallStairs, and the table ghost nests a Table.
public class BuildingPlacer
{
    [Inject] private DiContainer container;

    private readonly List<GameObject> structures = new();

    public IEnumerable<GameObject> Standing()
    {
        structures.RemoveAll(body => body == null || !body.activeInHierarchy || body.GetComponent<StatsHandler>().IsDead);
        return structures;
    }

    // Only independent buildings, not procedural corners, steps or tower attachments.
    public GameObject PlaceStructure(GameObject prefab, Vector3 position, Quaternion rotation)
    {
        GameObject body = Place(prefab, position, rotation);
        structures.Add(body);
        return body;
    }

    public Ghost SpawnGhost(Ghost prefab) =>
        container.InstantiatePrefabForComponent<Ghost>(prefab);

    public GameObject Place(GameObject prefab, Vector3 position, Quaternion rotation) =>
        container.InstantiatePrefab(prefab, position, rotation, null);
}
