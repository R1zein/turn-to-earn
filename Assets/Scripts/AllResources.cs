using System;

// The game's currency: a count per ResourceKind. Comparison operators hold only when
// they hold for ALL components, so `wallet >= price` reads "can afford".
// It is a partial order: two amounts can be neither >= nor <= each other.
// The fields keep their old names (tree is wood, ore is stone): prefabs store prices by them.
[Serializable]
public class AllResources : IEquatable<AllResources>
{
    public static readonly ResourceKind[] Kinds = (ResourceKind[])Enum.GetValues(typeof(ResourceKind));

    public int iron;
    public int tree;
    public int ore;
    public int gold;
    public int copper;
    public int coal;
    public int ironIngot;
    public int copperIngot;
    public int goldIngot;

    public AllResources()
    {
    }

    public AllResources(int iron, int tree, int ore, int gold, int copper = 0)
    {
        this.iron = iron;
        this.tree = tree;
        this.ore = ore;
        this.gold = gold;
        this.copper = copper;
    }

    public AllResources(ResourceKind kind, int amount) => this[kind] = amount;

    public int this[ResourceKind kind]
    {
        get => kind switch
        {
            ResourceKind.Wood => tree,
            ResourceKind.Stone => ore,
            ResourceKind.Iron => iron,
            ResourceKind.Copper => copper,
            ResourceKind.Gold => gold,
            ResourceKind.Coal => coal,
            ResourceKind.IronIngot => ironIngot,
            ResourceKind.CopperIngot => copperIngot,
            ResourceKind.GoldIngot => goldIngot,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        set
        {
            switch (kind)
            {
                case ResourceKind.Wood: tree = value; break;
                case ResourceKind.Stone: ore = value; break;
                case ResourceKind.Iron: iron = value; break;
                case ResourceKind.Copper: copper = value; break;
                case ResourceKind.Gold: gold = value; break;
                case ResourceKind.Coal: coal = value; break;
                case ResourceKind.IronIngot: ironIngot = value; break;
                case ResourceKind.CopperIngot: copperIngot = value; break;
                case ResourceKind.GoldIngot: goldIngot = value; break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }
    }

    public bool IsZero => Array.TrueForAll(Kinds, kind => this[kind] == 0);

    // What is left of this amount when no kind may exceed `cap`.
    public AllResources CappedBy(AllResources cap) => Combine(this, cap, Math.Min);

    // This part of it, 0..1, rounded down.
    public AllResources Share(float part) => Combine(this, this, (a, _) => (int)(a * part));

    public static bool operator >(AllResources left, AllResources right) => right < left;

    public static bool operator <(AllResources left, AllResources right) =>
        Array.TrueForAll(Kinds, kind => left[kind] < right[kind]);

    public static bool operator >=(AllResources left, AllResources right) => right <= left;

    public static bool operator <=(AllResources left, AllResources right) =>
        Array.TrueForAll(Kinds, kind => left[kind] <= right[kind]);

    public static bool operator ==(AllResources left, AllResources right)
    {
        if (ReferenceEquals(left, right))
            return true;
        if (left is null || right is null)
            return false;
        return left.Equals(right);
    }

    public static bool operator !=(AllResources left, AllResources right) => !(left == right);

    public static AllResources operator +(AllResources left, AllResources right) =>
        Combine(left, right, (a, b) => a + b);

    public static AllResources operator -(AllResources left, AllResources right) =>
        Combine(left, right, (a, b) => a - b);

    public static AllResources operator *(AllResources amount, int times) =>
        Combine(amount, amount, (a, _) => a * times);

    private static AllResources Combine(AllResources left, AllResources right, Func<int, int, int> join)
    {
        var result = new AllResources();
        foreach (ResourceKind kind in Kinds)
            result[kind] = join(left[kind], right[kind]);
        return result;
    }

    public bool Equals(AllResources other) =>
        !(other is null) && Array.TrueForAll(Kinds, kind => this[kind] == other[kind]);

    public override bool Equals(object obj) => Equals(obj as AllResources);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (ResourceKind kind in Kinds)
            hash.Add(this[kind]);
        return hash.ToHashCode();
    }

    public override string ToString() =>
        string.Join(", ", Array.ConvertAll(Kinds, kind => $"{kind} {this[kind]}"));
}
