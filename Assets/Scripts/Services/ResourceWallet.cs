using System;
using Zenject;

// The player's resources for the current scene and how many of each fit. What does not
// fit is lost, so mining checks IsFull first. Storages add their capacity while they
// stand; losing one never takes what is already stored. Lives in the scene container,
// so reloading the scene starts over from BalanceConfig.StartResources.
public class ResourceWallet : IInitializable
{
    [Inject] private BalanceConfig balance;

    public AllResources Current { get; private set; } = new AllResources();
    public AllResources Capacity { get; private set; } = new AllResources();

    // Amounts or capacity changed.
    public event Action<AllResources> OnChanged;

    public void Initialize()
    {
        Capacity += balance.BaseCapacity;
        Current += balance.StartResources;
        OnChanged?.Invoke(Current);
    }

    public void Restore(AllResources saved)
    {
        Current = saved;
        OnChanged?.Invoke(Current);
    }

    public bool IsFull(ResourceKind kind) => Current[kind] >= Capacity[kind];

    public void Add(AllResources amount)
    {
        var next = new AllResources();
        foreach (ResourceKind kind in AllResources.Kinds)
            next[kind] = Math.Max(Current[kind], Math.Min(Current[kind] + amount[kind], Capacity[kind]));
        Current = next;
        OnChanged?.Invoke(Current);
    }

    // Check and spend in one call, so the balance can never go negative.
    public bool TrySpend(AllResources price)
    {
        if (!(Current >= price))
            return false;

        Current -= price;
        OnChanged?.Invoke(Current);
        return true;
    }

    public void AddCapacity(AllResources amount)
    {
        Capacity += amount;
        OnChanged?.Invoke(Current);
    }

    public void RemoveCapacity(AllResources amount)
    {
        Capacity -= amount;
        OnChanged?.Invoke(Current);
    }
}
