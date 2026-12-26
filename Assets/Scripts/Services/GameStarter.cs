using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

public class GameStarter
{
    [Inject] private TimeManager clock;
    [Inject] private DayCycle day;
    [Inject] private Player player;
    [Inject] private BaseCore core;
    [Inject] private CoreDefense defense;
    [Inject] private ResourceWallet wallet;
    [Inject] private Equipment equipment;
    [Inject] private ToolsSwap tools;
    [Inject] private WaveService waves;
    [Inject] private CampService camps;
    [Inject] private ResourceNodeSpawner nodes;
    [Inject] private SettlementSave settlement;
    [Inject] private SaveFile file;
    [Inject] private GameConfig config;
    [Inject] private BalanceConfig balance;
    [Inject] private LevelAnchors anchors;

    public bool CanSave => player != null && !player.GetComponent<StatsHandler>().IsDead && !core.Health.IsDead;

    public WorldSave Read(out string status) => file.Load(Validate, out status);

    private void Validate(WorldSave save)
    {
        settlement.Validate(save);
        for (int i = 0; i < save.tiers.Length; i++)
            if (save.tiers[i] < 0 || save.tiers[i] >= balance.ToolTiers.Count(t => (int)t.Kind == i))
                throw new InvalidDataException("Incompatible tool level.");
        var types = config.NightCreatures.Append(config.WaveEnemy).Append(config.SpiderEnemy);
        if (save.enemies.Any(e => !types.Any(t => t != null && t.name == e.prefab))
            || save.portals.Any(p => p.index < 0 || p.index >= anchors.Portals.Count
                || p.next < 0 || p.next >= p.regular + p.spiders)
            || save.portals.Select(p => p.index).Distinct().Count() != save.portals.Count)
            throw new InvalidDataException("Incompatible wave.");
    }

    public void Save()
    {
        if (!CanSave)
            throw new InvalidOperationException("The session is over.");
        var look = player.GetComponentInChildren<PlayerLook>();
        var save = new WorldSave
        {
            position = player.transform.position, yaw = look.Yaw, pitch = look.Pitch,
            health = player.GetComponent<StatsHandler>().currHP, coreHealth = core.Health.currHP,
            coreCharge = defense.Charge,
            resources = wallet.Current, hour = clock.Hour, tool = tools.ToolIndex,
            tiers = Enum.GetValues(typeof(ToolKind)).Cast<ToolKind>().Select(equipment.Level).ToArray()
        };
        player.CaptureEffects(save);
        settlement.Capture(save);
        waves.Capture(save);
        camps.Capture(save);
        nodes.Capture(save);
        Validate(save);
        file.Write(save, Validate);
    }

    public void Begin(WorldSave save)
    {
        if (save != null)
        {
            var body = player.GetComponent<Rigidbody>();
            body.position = save.position;
            body.rotation = Quaternion.Euler(0, save.yaw, 0);
            player.GetComponentInChildren<PlayerLook>().Restore(save.yaw, save.pitch);
            player.RestoreEffects(save);
            RestoreHealth(player.GetComponent<StatsHandler>(), save.health);
            RestoreHealth(core.Health, save.coreHealth);
            defense.RestoreCharge(save.coreCharge);
            for (int i = 0; i < save.tiers.Length; i++)
                for (int level = 1; level <= save.tiers[i]; level++)
                    equipment.TryRaise((ToolKind)i, level);
            tools.Select(save.tool);
            settlement.Restore(save);
            wallet.Restore(save.resources);
            nodes.Restore(save);
            day.Restore(save.hour, save.wave);
            camps.Restore(save);
            waves.Restore(save);
        }
        clock.Begin(save?.hour);
    }

    private void RestoreHealth(StatsHandler stats, float hp)
    {
        stats.StartWith(hp);
        stats.Heal(0f);
    }

    public void ReturnToMenu() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
}
