using System.Collections.Generic;
using UnityEngine;
using Zenject;

// Keeps every resource area filled: each interval one random free point of the
// area gets a random node from that area's list. A mined-out node frees its point, which
// grows a new one after BalanceConfig.NodeRespawnSeconds.
public class ResourceNodeSpawner : IInitializable, ITickable
{
    [Inject] private DiContainer container;
    [Inject] private LevelAnchors anchors;
    [Inject] private BuildGrid grid;
    [Inject] private BalanceConfig balance;

    private class AreaState
    {
        public ResourceArea Area;
        public readonly List<SpawnSlot> FreePoints = new List<SpawnSlot>();
        public float Timer;
    }

    private class SpawnSlot
    {
        public string Key;
        public int Remaining;
        public Transform Point;
        public GameObject Prefab;
        public float ReadyAt;   // Time.time from which it may grow again
    }

    private readonly List<AreaState> areas = new List<AreaState>();
    private readonly Dictionary<ResourceController, (AreaState area, SpawnSlot slot)> occupied =
        new Dictionary<ResourceController, (AreaState area, SpawnSlot slot)>();

    public void Initialize()
    {
        foreach (ResourceArea area in anchors.ResourceAreas)
        {
            var state = new AreaState { Area = area };
            var bag = new List<GameObject>();
            foreach (Transform point in area.Points)
            {
                GameObject prefab = point.TryGetComponent(out ResourceSpawnPoint explicitPoint) ? explicitPoint.Prefab : null;
                if (prefab == null)
                {
                    if (bag.Count == 0)
                        bag.AddRange(area.NodePrefabs);
                    if (bag.Count == 0)
                        continue;

                    int pick = Random.Range(0, bag.Count);
                    prefab = bag[pick];
                    bag.RemoveAt(pick);
                }

                state.FreePoints.Add(new SpawnSlot
                {
                    Point = point, Prefab = prefab,
                    Key = area.name + "/" + point.GetSiblingIndex()
                });
            }
            areas.Add(state);
        }
    }

    public void Capture(WorldSave save)
    {
        foreach (AreaState area in areas)
            foreach (SpawnSlot slot in area.FreePoints)
                save.nodes.Add(new NodeState { key = slot.Key, prefab = slot.Prefab.name,
                    delay = Mathf.Max(0, slot.ReadyAt - Time.time), remaining = slot.Remaining });
        foreach (var pair in occupied)
        {
            SpawnSlot slot = pair.Value.slot;
            int amount = pair.Key.Remaining;
            save.nodes.Add(new NodeState { key = slot.Key, prefab = slot.Prefab.name,
                remaining = amount, delay = amount == 0 ? balance.NodeRespawnSeconds : 0f });
        }
    }

    public void Restore(WorldSave save)
    {
        var index = new Dictionary<string, NodeState>();
        foreach (NodeState node in save.nodes)
            index.Add(node.key, node);
        foreach (AreaState area in areas)
            foreach (SpawnSlot slot in area.FreePoints)
            {
                if (!index.TryGetValue(slot.Key, out NodeState node))
                    continue;
                foreach (GameObject prefab in area.Area.NodePrefabs)
                    if (prefab.name == node.prefab)
                        slot.Prefab = prefab;
                slot.ReadyAt = Time.time + node.delay;
                slot.Remaining = node.remaining;
            }
    }

    public void Tick()
    {
        if (Time.timeScale == 0f)
            return;
        foreach (AreaState state in areas)
        {
            state.Timer += Time.deltaTime;
            if (state.Timer < state.Area.SpawnInterval)
                continue;
            state.Timer = 0f;

            if (state.FreePoints.Count > 0)
                SpawnAtRandomFreePoint(state);
        }
    }

    // Called by a node when it is mined out.
    public void Release(ResourceController node)
    {
        if (occupied.Remove(node, out var slot))
        {
            slot.slot.ReadyAt = Time.time + balance.NodeRespawnSeconds;
            slot.area.FreePoints.Add(slot.slot);
        }
    }

    private void SpawnAtRandomFreePoint(AreaState state)
    {
        List<SpawnSlot> free = state.FreePoints;
        int start = Random.Range(0, free.Count);
        for (int offset = 0; offset < free.Count; offset++)
        {
            int index = (start + offset) % free.Count;
            if (Time.time < free[index].ReadyAt)
                continue;
            Vector2Int cell = grid.FootprintAt(free[index].Point.position, Vector2Int.one).Min;
            if (grid.At(cell) != null)
                continue;

            Spawn(state, index);
            return;
        }
    }

    private void Spawn(AreaState state, int index)
    {
        List<SpawnSlot> free = state.FreePoints;
        SpawnSlot slot = free[index];
        var node = container.InstantiatePrefabForComponent<ResourceController>(slot.Prefab,
            slot.Point.position, slot.Point.rotation, state.Area.transform);
        if (slot.Remaining > 0)
        {
            node.RestoreRemaining(slot.Remaining);
            slot.Remaining = 0;
        }
        free[index] = free[free.Count - 1];
        free.RemoveAt(free.Count - 1);
        occupied.Add(node, (state, slot));
    }
}
