using System.Collections.Generic;
using UnityEngine;

// A place on the map with its own enemies, apart from the waves. Its children are the
// route: with two or more points the enemies patrol them in a circle, with one or none
// they stand guard. When they appear is CampService's decision.
public class EnemyCamp : MonoBehaviour
{
    [SerializeField] private Enemy enemy;
    [SerializeField, Min(1)] private int count = 3;
    [Tooltip("How far from a point of the route each enemy keeps its own place, m")]
    [SerializeField, Min(0f)] private float spread = 3f;

    public Enemy Enemy => enemy;
    public int Count => count;
    public float Spread => spread;

    public IReadOnlyList<Vector3> Route
    {
        get
        {
            var points = new List<Vector3>();
            foreach (Transform point in transform)
                points.Add(point.position);
            if (points.Count == 0)
                points.Add(transform.position);
            return points;
        }
    }

    private void OnDrawGizmos()
    {
        IReadOnlyList<Vector3> route = Route;
        Gizmos.color = route.Count > 1 ? Color.yellow : Color.red;
        for (int i = 0; i < route.Count; i++)
        {
            Gizmos.DrawWireSphere(route[i], Mathf.Max(1f, spread));
            Gizmos.DrawLine(route[i], route[(i + 1) % route.Count]);
        }
    }
}
