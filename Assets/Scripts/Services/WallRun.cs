using System.Collections.Generic;
using UnityEngine;
using Zenject;

// A line of two-cell squares. Its first square is fixed by the first F;
// every preview and every occupied footprint uses the same integer coordinates.
public class WallRun
{
    [Inject] private BuildGrid grid;
    [Inject] private GameConfig config;
    [Inject] private BuildingPlacer placer;

    private readonly List<Ghost> ghosts = new();
    private readonly Vector2Int square = new(2, 2);
    private Ghost template;
    private Vector2Int start, step;
    private GridBuilding neighbour;
    private Vector2Int towardNeighbour, intoNeighbour;
    private int turns;
    private bool flip;
    private int count;

    public bool Active => template != null;
    public bool Drawing { get; private set; }
    public int Count => count;
    public int Cost => count * template.requiredResources.tree;
    public Vector3 Last => ghosts[count - 1].transform.position;

    public void Begin(Ghost prefab, Ghost first)
    {
        template = prefab;
        ghosts.Add(first);
        first.transform.localScale = new Vector3(0.5f, 1f, 1f);
        count = 1;
    }

    public void Clear()
    {
        for (int i = 1; i < ghosts.Count; i++)
            Object.Destroy(ghosts[i].gameObject);
        ghosts.Clear();
        template = null;
        neighbour = null;
        Drawing = false;
        flip = false;
        count = 0;
    }

    public void Pin() => Drawing = true;
    public void Flip() => flip = !flip;

    private bool Free(Vector2Int min)
    {
        for (int x = 0; x < 2; x++)
            for (int z = 0; z < 2; z++)
                if (grid.At(min + new Vector2Int(x, z)) != null)
                    return false;
        return true;
    }

    private void FindStart(Vector3 point)
    {
        start = grid.FootprintAt(point, square).Min;
        neighbour = null;
        float best = config.BuildSnapDistance;
        foreach (GridBuilding body in grid.Placed)
        {
            if (body.Sockets.Count == 0)
                continue;
            bool wall = body.TryGetComponent<WallSegment>(out _);
            foreach (GridSocket socket in body.Sockets)
            {
                Vector2Int outward = body.SocketOutward(socket);
                Vector2Int side = new(-outward.y, outward.x);
                Vector2Int edge = body.SocketCell(socket);
                if (!wall)
                {
                    if (body.JoinedAt(socket) == null)
                        Consider(edge + outward + Vector2Int.Min(outward, Vector2Int.zero)
                            + Vector2Int.Min(side, Vector2Int.zero), -outward);
                    continue;
                }

                // Lower-left cell of the terminal square, independent of rotation.
                Vector2Int block = body.Footprint.Min + Vector2Int.Scale(
                    Vector2Int.Max(outward, Vector2Int.zero), body.Footprint.Size - square);
                if (body.JoinedAt(socket) != null)
                    continue;
                Consider(block + outward * 2, -outward);
                Consider(block + side * 2, -side);
                Consider(block - side * 2, side);

                void Consider(Vector2Int min, Vector2Int toward)
                {
                    Vector3 d = grid.Centre(new GridFootprint(min, square)) - point;
                    float distance = new Vector2(d.x, d.z).magnitude;
                    if (distance >= best || !Free(min))
                        return;
                    best = distance;
                    neighbour = body;
                    start = min;
                    towardNeighbour = toward;
                    intoNeighbour = -outward;
                }
            }
        }
    }

    private int Dot(Vector2Int a, Vector2Int b) => a.x * b.x + a.y * b.y;

    private int Facing(Vector2Int axis, int manual)
    {
        int turn = axis.x != 0 ? 0 : 1;
        Vector2Int forward = turn == 0 ? Vector2Int.up : Vector2Int.right;
        if (neighbour == null)
            return turn + (manual >= 2 ? 2 : 0);

        Vector3 normal = neighbour.transform.forward;
        Vector2Int otherFront = new(Mathf.RoundToInt(normal.x), Mathf.RoundToInt(normal.z));
        Vector2Int wanted;
        if (Dot(axis, intoNeighbour) == 0)
        {
            // The wall ending against the side of the other wall determines
            // whether both walkways run inside or outside the bend.
            if (Dot(towardNeighbour, axis) != 0)
                wanted = Dot(otherFront, -towardNeighbour) > 0 ? intoNeighbour : -intoNeighbour;
            else
                wanted = Dot(otherFront, axis) > 0 ? towardNeighbour : -towardNeighbour;
        }
        else
            wanted = otherFront;
        return turn + (Dot(wanted, forward) < 0 ? 2 : 0);
    }

    public GridFootprint Aim(Vector3 point, int manual, int heightSteps)
    {
        if (!Drawing)
            FindStart(point);
        Vector3 delta = (point - grid.Centre(new GridFootprint(start, square))) / grid.CellSize;
        bool horizontal = Mathf.Abs(delta.x) >= Mathf.Abs(delta.z);
        float distance = horizontal ? delta.x : delta.z;
        int length = Drawing ? Mathf.RoundToInt(Mathf.Abs(distance) / 2f) : 0;
        Vector2Int axis = length == 0 ? (manual % 2 == 0 ? Vector2Int.right : Vector2Int.up)
            : (horizontal ? Vector2Int.right : Vector2Int.up) * (distance < 0 ? -1 : 1);
        step = axis * 2;
        Vector2Int terminal = start + step * length;
        if (length > 0 && grid.At(terminal) is GridBuilding end
            && grid.At(terminal + Vector2Int.one) == end && end.TryGetComponent<WallSegment>(out _))
            length--;
        count = length + 1;
        turns = (Facing(axis, manual) + (flip ? 2 : 0)) % 4;
        Quaternion rotation = Quaternion.Euler(0, 90 * turns, 0);
        while (ghosts.Count < count)
        {
            Ghost extra = placer.SpawnGhost(template);
            extra.transform.localScale = ghosts[0].transform.localScale;
            ghosts.Add(extra);
        }
        float previous = neighbour != null ? neighbour.transform.position.y : float.NaN;
        var source = template.prefab.GetComponent<GridBuilding>();
        for (int i = 0; i < ghosts.Count; i++)
        {
            ghosts[i].gameObject.SetActive(i < count);
            if (i >= count)
                continue;
            GridFootprint cells = Cells(i);
            float height = grid.BaseHeight(cells);
            if (Mathf.Abs(height - previous) <= config.BuildHeightStep + 0.01f)
                height = previous;
            previous = height;
            Vector3 position = source.PivotFor(grid.Centre(cells), rotation);
            position.y = height + heightSteps * config.BuildHeightStep;
            ghosts[i].transform.SetPositionAndRotation(position, rotation);
        }
        Vector2Int last = start + step * length;
        return new GridFootprint(Vector2Int.Min(start, last),
            square + Vector2Int.Max(last, start) - Vector2Int.Min(last, start));
    }

    private GridFootprint Cells(int i) => new(start + step * i, square);

    public void Place(BuildService builder)
    {
        for (int i = 0; i < count; i++)
        {
            Transform preview = ghosts[i].transform;
            GameObject body = placer.PlaceStructure(template.prefab, preview.position, preview.rotation);
            builder.Settle(body.GetComponent<GridBuilding>(), Cells(i), turns, template.requiredResources);
        }
    }
}
