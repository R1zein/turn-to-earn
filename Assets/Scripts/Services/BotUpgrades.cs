using System;
using System.Collections.Generic;
using Zenject;

public enum BotKind
{
    Miner, Defender
}

// Levels of the helper bots, one per kind and shared by all bots of it: an upgrade
// reaches the living ones at once, and a bot bought later is born with it. Also knows
// who is alive, for the limit in ShopService. Numbers are in BalanceConfig.
public class BotUpgrades
{
    [Inject] private ResourceWallet wallet;
    [Inject] private BalanceConfig balance;

    private readonly List<NPCFacade> living = new List<NPCFacade>();
    private readonly Dictionary<BotKind, int> levels = new Dictionary<BotKind, int>
    {
        { BotKind.Miner, 1 },
        { BotKind.Defender, 1 },
    };

    // A level or the number of living bots changed.
    public event Action OnChanged;

    public static BotKind KindOf(NPCFacade bot) => bot is BotMiner ? BotKind.Miner : BotKind.Defender;

    public IReadOnlyList<NPCFacade> Living => living;

    public void RestoreLevels(int miners, int defenders)
    {
        levels[BotKind.Miner] = miners;
        levels[BotKind.Defender] = defenders;
        OnChanged?.Invoke();
    }

    public int Level(BotKind kind) => levels[kind];

    public BotLevel Current(BotKind kind) => LevelsOf(kind)[levels[kind] - 1];

    // Null at the last level.
    public BotLevel Next(BotKind kind) =>
        levels[kind] < LevelsOf(kind).Count ? LevelsOf(kind)[levels[kind]] : null;

    public int Count(BotKind kind)
    {
        int count = 0;
        foreach (NPCFacade bot in living)
            if (KindOf(bot) == kind)
                count++;
        return count;
    }

    // BotSpawner calls it for every bot it gives birth to.
    public void Add(NPCFacade bot)
    {
        living.Add(bot);
        bot.Health.OnDeath += () => Remove(bot);
        BotLevel level = Current(KindOf(bot));
        Apply(bot, level, level.Health);
        OnChanged?.Invoke();
    }

    public bool TryUpgrade(BotKind kind)
    {
        BotLevel next = Next(kind);
        if (next == null || !wallet.TrySpend(next.Price))
            return false;

        float healthGrowth = next.Health / Current(kind).Health;
        levels[kind]++;
        foreach (NPCFacade bot in living)
            if (KindOf(bot) == kind)
                Apply(bot, next, healthGrowth);
        OnChanged?.Invoke();
        return true;
    }

    private void Remove(NPCFacade bot)
    {
        living.Remove(bot);
        OnChanged?.Invoke();
    }

    private static void Apply(NPCFacade bot, BotLevel level, float healthGrowth)
    {
        bot.Health.ScaleMax(healthGrowth);
        if (bot is BotMiner miner)
            miner.Yield = level.Yield;
        else
            foreach (DamageDealer weapon in bot.GetComponentsInChildren<DamageDealer>(true))
                weapon.Multiplier = level.Damage;
    }

    private IReadOnlyList<BotLevel> LevelsOf(BotKind kind) =>
        kind == BotKind.Miner ? balance.MinerLevels : balance.DefenderLevels;
}
