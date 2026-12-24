using System;
using System.Collections.Generic;
using Zenject;

// Which tier of each tool the player owns. Starts at tier 0 of every kind; the numbers
// of a tier are in BalanceConfig, here is only how far the player got.
public class Equipment
{
    [Inject] private BalanceConfig balance;

    private readonly int[] levels = new int[Enum.GetValues(typeof(ToolKind)).Length];

    // This tool got better.
    public event Action<ToolKind> OnChanged;

    public int Level(ToolKind kind) => levels[(int)kind];

    public ToolTier Tier(ToolKind kind) => TiersOf(kind)[Level(kind)];

    // A better tool of this kind can mine it, the one the player has cannot.
    public bool NeedsBetter(ToolKind kind, MineableResource resource) =>
        !CanMine(Tier(kind), resource)
        && TiersOf(kind).FindIndex(Level(kind) + 1, tier => CanMine(tier, resource)) >= 0;

    public bool CanMine(ToolKind kind, MineableResource resource) => CanMine(Tier(kind), resource);

    // Tiers are taken one by one, none is skipped.
    public bool TryRaise(ToolKind kind, int level)
    {
        if (level != Level(kind) + 1 || level >= TiersOf(kind).Count)
            return false;

        levels[(int)kind] = level;
        OnChanged?.Invoke(kind);
        return true;
    }

    private static bool CanMine(ToolTier tier, MineableResource resource) =>
        Array.IndexOf(tier.Mines, resource) >= 0;

    private List<ToolTier> TiersOf(ToolKind kind)
    {
        var tiers = new List<ToolTier>();
        foreach (ToolTier tier in balance.ToolTiers)
            if (tier.Kind == kind)
                tiers.Add(tier);
        return tiers;
    }
}
