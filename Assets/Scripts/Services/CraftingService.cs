using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

// What the stations are making. Each has its own queue and makes one thing at a time,
// also while its window is closed. The price is taken when the recipe is ordered. What
// is made goes to the wallet, a tool to Equipment; if the storage has no room for it,
// the station holds it and waits instead of losing it.
public class CraftingService : ITickable
{
    private class Line
    {
        public readonly List<Recipe> Queue = new List<Recipe>();
        public float Elapsed;
        public bool IsWaiting;
    }

    [Inject] private BalanceConfig balance;
    [Inject] private ResourceWallet wallet;
    [Inject] private Equipment equipment;
    [Inject] private Notices notices;

    private readonly Dictionary<CraftStation, Line> lines = new Dictionary<CraftStation, Line>();

    // The station's queue changed, or it began to wait for room. Progress is not
    // announced: whoever draws it reads Progress every frame.
    public event Action<CraftStation> OnChanged;

    // The first one is being made.
    public IReadOnlyList<Recipe> Queue(CraftStation station) =>
        lines.TryGetValue(station, out Line line) ? line.Queue : (IReadOnlyList<Recipe>)Array.Empty<Recipe>();

    // 0..1 of the first in the queue.
    public float Progress(CraftStation station) =>
        lines.TryGetValue(station, out Line line) ? Mathf.Clamp01(line.Elapsed / line.Queue[0].Seconds) : 0f;

    // Made, but there is no room for it in the storage.
    public bool IsWaiting(CraftStation station) => lines.TryGetValue(station, out Line line) && line.IsWaiting;

    public bool IsQueueFull(CraftStation station) => Queue(station).Count >= balance.CraftQueueSize;

    // Tools are offered one tier ahead of what the player has.
    public bool IsOffered(CraftStation station, Recipe recipe) =>
        recipe.Station == station.Kind
        && (!recipe.MakesTool || recipe.ToolTier == equipment.Level(recipe.Tool) + 1);

    // A tool is made once, whichever station it was ordered at.
    public bool IsToolOrdered(Recipe recipe)
    {
        if (!recipe.MakesTool)
            return false;

        foreach (Line line in lines.Values)
            if (line.Queue.Exists(other => other.MakesTool && other.Tool == recipe.Tool && other.ToolTier == recipe.ToolTier))
                return true;
        return false;
    }

    public void Restore(CraftStation station, List<Recipe> orders, float progress)
    {
        var line = new Line { Elapsed = Mathf.Clamp01(progress) * orders[0].Seconds };
        line.Queue.AddRange(orders);
        lines.Add(station, line);
        station.SetWorking(true);
        OnChanged?.Invoke(station);
    }

    public bool TryEnqueue(CraftStation station, Recipe recipe)
    {
        if (!IsOffered(station, recipe) || IsToolOrdered(recipe) || IsQueueFull(station)
            || !wallet.TrySpend(recipe.Price))
            return false;

        if (!lines.TryGetValue(station, out Line line))
        {
            line = new Line();
            lines.Add(station, line);
            station.SetWorking(true);
        }
        line.Queue.Add(recipe);
        OnChanged?.Invoke(station);
        return true;
    }

    // The station is gone: pays back everything it has not handed over.
    public void Cancel(CraftStation station)
    {
        if (!lines.Remove(station, out Line line))
            return;

        var refund = new AllResources();
        foreach (Recipe recipe in line.Queue)
            refund += recipe.Price;
        wallet.Add(refund);
        OnChanged?.Invoke(station);
    }

    public void Tick()
    {
        if (Time.timeScale == 0f)
            return;
        // A copy: a station that runs out of work leaves the dictionary.
        foreach (var (station, line) in new List<KeyValuePair<CraftStation, Line>>(lines))
            Advance(station, line);
    }

    private void Advance(CraftStation station, Line line)
    {
        Recipe recipe = line.Queue[0];
        line.Elapsed += Time.deltaTime;
        if (line.Elapsed < recipe.Seconds)
            return;

        if (!recipe.MakesTool && !HasRoomFor(recipe.Output))
        {
            if (line.IsWaiting)
                return;
            line.IsWaiting = true;
            station.SetWorking(false);
            notices.Show("STORAGE IS FULL - CRAFTING WAITS");
            OnChanged?.Invoke(station);
            return;
        }

        line.Queue.RemoveAt(0);
        line.Elapsed = 0f;
        line.IsWaiting = false;
        if (line.Queue.Count == 0)
            lines.Remove(station);
        station.SetWorking(line.Queue.Count > 0);

        if (recipe.MakesTool)
        {
            equipment.TryRaise(recipe.Tool, recipe.ToolTier);
            notices.Show(recipe.Title + " IS READY");
        }
        else
            wallet.Add(recipe.Output);
        OnChanged?.Invoke(station);
    }

    // Only the kinds it makes: another kind may be over its capacity after a storage was lost.
    private bool HasRoomFor(AllResources output) =>
        Array.TrueForAll(AllResources.Kinds, kind =>
            output[kind] == 0 || wallet.Current[kind] + output[kind] <= wallet.Capacity[kind]);
}
