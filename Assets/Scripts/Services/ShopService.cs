using UnityEngine;
using Zenject;

// Rules of buying helper bots: each kind has a limit of living ones. The shop panel
// only forwards the player's choice.
public class ShopService
{
    [Inject] private ResourceWallet wallet;
    [Inject] private BotSpawner spawner;
    [Inject] private BotUpgrades bots;
    [Inject] private BalanceConfig balance;

    public int Limit(BotKind kind) => kind == BotKind.Miner ? balance.MaxMiners : balance.MaxDefenders;

    public bool HasRoom(BotKind kind) => bots.Count(kind) < Limit(kind);

    public bool TryBuyBot(NPCFacade prefab, Vector3 position)
    {
        if (!HasRoom(BotUpgrades.KindOf(prefab)) || !wallet.TrySpend(prefab.requiredResources))
            return false;

        spawner.Spawn(prefab, position);
        return true;
    }
}
