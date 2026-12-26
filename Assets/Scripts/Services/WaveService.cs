using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

// Each time the wave period begins, every portal opens and releases enemies one
// by one: base count + 2 per wave so far. From wave SpiderFirstWave on, spiders
// follow the zombies - SpidersPerWave more each wave, dealt out one per portal
// starting from a different portal every wave. Every wave is also tougher than the
// one before (BalanceConfig). Kills pay at once, a wave pays when its last enemy dies.
// Each wave counts its own enemies, so one that outlives the night still ends properly.
// Waves still running when the scene unloads stop at their next step.
public class WaveService : IInitializable, IDisposable
{
    [Inject] private DayCycle dayCycle;
    [Inject] private TimeManager timeManager;
    [Inject] private GameConfig config;
    [Inject] private BalanceConfig balance;
    [Inject] private LevelAnchors anchors;
    [Inject] private EnemySpawner spawner;
    [Inject] private ResourceWallet wallet;
    [Inject] private Notices notices;
    [Inject] private WaveStragglers stragglers;

    private class Wave
    {
        public int Number;
        public int Left;
    }

    // A portal still spawning the previous wave does not start a second one on top.
    private readonly HashSet<Portal> busyPortals = new HashSet<Portal>();
    private readonly Dictionary<Portal, PortalState> pending = new();
    private readonly Dictionary<Enemy, (Wave wave, Enemy prefab)> living = new();
    private bool isDisposed;

    // The last wave begun, 0 before the first.
    public int Number { get; private set; }

    // Of all waves together, those not out of the portals yet included.
    public int EnemiesLeft { get; private set; }

    public float HoursToNext => Mathf.Repeat(config.WavePeriod.periodStart - timeManager.Hour, 24f);
    public float SecondsToNext => HoursToNext * config.SecondsPerHour;

    // The number or the count of enemies changed.
    public event Action OnChanged;
    public event Action OnWaveStarted;

    public void Initialize()
    {
        dayCycle.OnPeriodEnter += OnPeriodEnter;
    }

    public void Dispose()
    {
        dayCycle.OnPeriodEnter -= OnPeriodEnter;
        isDisposed = true;
    }

    private void OnPeriodEnter(TimePeriod period)
    {
        if (period != config.WavePeriod)
            return;

        Number = dayCycle.EnterCount(period);
        var wave = new Wave { Number = Number };
        int zombies = config.WaveBaseCount + Number * 2;
        IReadOnlyList<Portal> portals = anchors.Portals;
        int[] spiders = DealSpiders(Number, portals.Count);
        for (int i = 0; i < portals.Count; i++)
        {
            if (!busyPortals.Add(portals[i]))
                continue;

            // Counted before they are out, so killing the first ones quickly does not end the wave.
            wave.Left += zombies + spiders[i];
            EnemiesLeft += zombies + spiders[i];
            _ = RunPortal(wave, portals[i], zombies, spiders[i], i);
        }

        notices.Show($"WAVE {Number}");
        OnWaveStarted?.Invoke();
        OnChanged?.Invoke();
    }

    // Spiders per portal for this wave.
    private int[] DealSpiders(int wave, int portalCount)
    {
        var perPortal = new int[portalCount];
        int total = SpiderCount(wave);
        for (int k = 0; k < total; k++)
            perPortal[(wave + k) % portalCount]++;
        return perPortal;
    }

    private int SpiderCount(int wave)
    {
        if (config.SpiderEnemy == null || wave < config.SpiderFirstWave)
            return 0;
        return (wave - config.SpiderFirstWave + 1) * config.SpidersPerWave;
    }

    private Enemy SelectEnemy(int wave, int portal, int index)
    {
        int unlocked = Math.Min(wave - 1, config.NightCreatures.Count);
        if (unlocked <= 0 || index % 6 != 3)
            return config.WaveEnemy;

        return config.NightCreatures[(portal + wave + index / 6) % unlocked];
    }

    private async Awaitable RunPortal(Wave wave, Portal portal, int zombies, int spiders, int portalIndex, int next = 0, float delay = 0f)
    {
        var state = new PortalState { index = portalIndex, wave = wave.Number, next = next,
            regular = zombies, spiders = spiders, delay = Time.time + delay };
        pending.Add(portal, state);
        portal.SetOpen(true);
        if (delay > 0)
        {
            await Awaitable.WaitForSecondsAsync(delay);
            if (isDisposed)
                return;
        }
        for (int i = next; i < zombies + spiders; i++)
        {
            Release(wave, i < zombies ? SelectEnemy(wave.Number, portalIndex, i) : config.SpiderEnemy, portal);
            state.next = i + 1;
            state.delay = Time.time + config.WaveSpawnInterval;
            await Awaitable.WaitForSecondsAsync(config.WaveSpawnInterval);
            // The scene unloaded while we waited: the portal is gone with it.
            if (isDisposed)
                return;
        }
        pending.Remove(portal);
        portal.SetOpen(false);
        busyPortals.Remove(portal);
    }

    private void Release(Wave wave, Enemy prefab, Portal portal)
    {
        int grown = wave.Number - 1;
        Enemy enemy = spawner.SpawnFromPortal(prefab, portal,
            1f + balance.EnemyHealthPerWave * grown, 1f + balance.EnemyDamagePerWave * grown);
        // No room at the portal: the wave is one enemy shorter.
        if (enemy == null)
        {
            CountOut(wave);
            return;
        }

        Track(wave, prefab, enemy);
    }

    private void Track(Wave wave, Enemy prefab, Enemy enemy)
    {
        living.Add(enemy, (wave, prefab));
        stragglers.Watch(enemy);
        enemy.Health.OnDeath += () =>
        {
            living.Remove(enemy);
            wallet.Add(balance.KillReward);
            CountOut(wave);
        };
    }

    public void Capture(WorldSave save)
    {
        save.wave = Number;
        foreach (var pair in living)
        {
            Enemy unit = pair.Key;
            save.enemies.Add(new UnitState { wave = pair.Value.wave.Number, prefab = pair.Value.prefab.name,
                hp = unit.Health.currHP, position = unit.transform.position, rotation = unit.transform.rotation });
        }
        foreach (PortalState p in pending.Values)
            if (p.next < p.regular + p.spiders)
                save.portals.Add(new PortalState { index = p.index, wave = p.wave, next = p.next,
                    regular = p.regular, spiders = p.spiders, delay = Mathf.Max(0, p.delay - Time.time) });
    }

    public void Restore(WorldSave save)
    {
        Number = save.wave;
        var waves = new Dictionary<int, Wave>();
        Wave Count(int number, int count)
        {
            if (!waves.TryGetValue(number, out Wave wave))
                waves.Add(number, wave = new Wave { Number = number });
            wave.Left += count;
            EnemiesLeft += count;
            return wave;
        }

        var types = new List<Enemy>(config.NightCreatures) { config.WaveEnemy, config.SpiderEnemy };
        foreach (UnitState unit in save.enemies)
        {
            Enemy prefab = types.Find(e => e != null && e.name == unit.prefab);
            Enemy enemy = spawner.Spawn(prefab, unit.position, unit.rotation);
            int grown = unit.wave - 1;
            spawner.Scale(enemy, 1f + balance.EnemyHealthPerWave * grown, 1f + balance.EnemyDamagePerWave * grown);
            enemy.Health.StartWith(unit.hp);
            Track(Count(unit.wave, 1), prefab, enemy);
        }
        foreach (PortalState p in save.portals)
            Count(p.wave, p.regular + p.spiders - p.next);
        foreach (PortalState p in save.portals)
        {
            Portal portal = anchors.Portals[p.index];
            busyPortals.Add(portal);
            _ = RunPortal(waves[p.wave], portal, p.regular, p.spiders, p.index, p.next, p.delay);
        }
        OnChanged?.Invoke();
    }

    private void CountOut(Wave wave)
    {
        wave.Left--;
        EnemiesLeft--;
        if (wave.Left == 0)
        {
            wallet.Add(balance.WaveReward * wave.Number);
            notices.Show($"WAVE {wave.Number} CLEARED");
        }
        OnChanged?.Invoke();
    }
}
