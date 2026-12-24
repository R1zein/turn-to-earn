using System;
using Zenject;

// How much the standing storages add to the wallet's capacity and what their next
// level costs. Numbers are BalanceConfig.StorageLevels, one ladder for every storage.
public class StorageService
{
    [Inject] private ResourceWallet wallet;
    [Inject] private BalanceConfig balance;

    public event Action<Storage> OnUpgraded;

    public int MaxLevel => balance.StorageLevels.Count;

    public AllResources CapacityOf(Storage storage) => balance.StorageLevels[storage.Level - 1].Capacity;

    // Null at the last level.
    public StorageLevel NextOf(Storage storage) =>
        storage.Level < MaxLevel ? balance.StorageLevels[storage.Level] : null;

    public void Add(Storage storage) => wallet.AddCapacity(CapacityOf(storage));

    public void Remove(Storage storage) => wallet.RemoveCapacity(CapacityOf(storage));

    public bool TryUpgrade(Storage storage)
    {
        StorageLevel next = NextOf(storage);
        if (next == null || !wallet.TrySpend(next.Price))
            return false;

        AllResources gain = next.Capacity - CapacityOf(storage);
        storage.Level++;
        storage.UpgradeCost += next.Price;
        wallet.AddCapacity(gain);
        OnUpgraded?.Invoke(storage);
        return true;
    }
}
