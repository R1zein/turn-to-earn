using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using Zenject;

public class SettlementSave
{
    [Inject] private GameConfig config;
    [Inject] private BalanceConfig balance;
    [Inject] private BuildingPlacer placer;
    [Inject] private BuildService build;
    [Inject] private CraftingService craft;
    [Inject] private StorageService storage;
    [Inject] private BotUpgrades bots;
    [Inject] private BotSpawner spawner;

    private readonly Dictionary<string, GameObject> catalog = new();

    private void Register(GameObject prefab)
    {
        if (catalog.TryGetValue(prefab.name, out GameObject previous))
        {
            if (previous != prefab)
                throw new InvalidDataException("Duplicate building key " + prefab.name);
            return;
        }
        catalog.Add(prefab.name, prefab);
        if (prefab.TryGetComponent(out Structure structure))
            foreach (StructureUpgrade upgrade in structure.Upgrades)
                foreach (Structure option in upgrade.Results)
                    if (option != null)
                        Register(option.gameObject);
    }

    public void Validate(WorldSave save)
    {
        foreach (BuildOption option in config.BuildOptions)
            Register(option.Ghost.prefab);
        foreach (BuildingState b in save.buildings)
        {
            if (!catalog.TryGetValue(b.prefab, out GameObject prefab) || !(b.hp > 0)
                || b.onGrid != prefab.TryGetComponent<GridBuilding>(out _)
                || b.storage < 0 || b.storage > balance.StorageLevels.Count || b.queue == null
                || b.queue.Any(id => !balance.Recipes.Any(r => r.Title == id))
                || (!string.IsNullOrEmpty(b.weapon) && !catalog.ContainsKey(b.weapon)))
                throw new InvalidDataException("Incompatible structure " + b.prefab);
        }
        if (save.miners > balance.MinerLevels.Count || save.defenders > balance.DefenderLevels.Count
            || save.bots.Any(b => !config.BotOffers.Any(o => o.Bot.name == b.prefab)))
            throw new InvalidDataException("Incompatible bots.");
    }

    public void Capture(WorldSave save)
    {
        save.miners = bots.Level(BotKind.Miner);
        save.defenders = bots.Level(BotKind.Defender);
        foreach (NPCFacade bot in bots.Living)
            save.bots.Add(new UnitState { prefab = bot.name.Replace("(Clone)", ""), hp = bot.Health.currHP,
                position = bot.transform.position, rotation = bot.transform.rotation });

        foreach (GameObject body in placer.Standing())
        {
            var b = new BuildingState { prefab = body.name.Replace("(Clone)", ""),
                hp = body.GetComponent<StatsHandler>().currHP, position = body.transform.position,
                rotation = body.transform.rotation };
            if (body.TryGetComponent(out GridBuilding grid))
            {
                b.onGrid = true;
                b.shortWall = grid.Footprint.Size == new Vector2Int(2, 2) && body.TryGetComponent<WallSegment>(out _);
                b.min = grid.Footprint.Min;
                b.turns = grid.QuarterTurns;
                b.price = grid.Price;
            }
            if (body.TryGetComponent(out Storage depot))
            {
                b.storage = depot.Level;
                b.upgrades = depot.UpgradeCost;
            }
            if (body.TryGetComponent(out TowerMount mount) && mount.HasWeapon)
            {
                b.weapon = mount.Weapon.name.Replace("(Clone)", "");
                b.weaponHp = mount.Weapon.Stats.currHP;
                b.weaponCost = mount.InstalledCost;
            }
            if (body.TryGetComponent(out CraftStation station))
            {
                b.progress = craft.Progress(station);
                foreach (Recipe recipe in craft.Queue(station))
                    b.queue.Add(recipe.Title);
            }
            save.buildings.Add(b);
        }
    }

    public void Restore(WorldSave save)
    {
        foreach (BuildingState b in save.buildings)
        {
            GameObject body = placer.PlaceStructure(catalog[b.prefab], b.position, b.rotation);
            body.GetComponent<StatsHandler>().StartWith(b.hp);
            if (b.onGrid)
            {
                var grid = body.GetComponent<GridBuilding>();
                if (b.shortWall)
                    grid.FitWallSection();
                build.Settle(grid, new GridFootprint(b.min, grid.SizeTurned(b.turns)), b.turns, b.price);
            }
            if (b.storage > 1)
            {
                var depot = body.GetComponent<Storage>();
                storage.Remove(depot);
                depot.Level = b.storage;
                depot.UpgradeCost = b.upgrades;
                storage.Add(depot);
            }
            if (!string.IsNullOrEmpty(b.weapon))
            {
                var mount = body.GetComponent<TowerMount>();
                var gun = placer.Place(catalog[b.weapon], mount.Socket.position, mount.Socket.rotation).GetComponent<Structure>();
                gun.Stats.StartWith(b.weaponHp);
                mount.Install(gun, b.weaponCost);
            }
            if (b.queue.Count > 0)
            {
                var orders = b.queue.Select(id => balance.Recipes.First(r => r.Title == id)).ToList();
                craft.Restore(body.GetComponent<CraftStation>(), orders, b.progress);
            }
        }

        bots.RestoreLevels(save.miners, save.defenders);
        foreach (UnitState unit in save.bots)
        {
            NPCFacade bot = spawner.Spawn(config.BotOffers.First(o => o.Bot.name == unit.prefab).Bot, unit.position);
            bot.transform.rotation = unit.rotation;
            bot.Health.StartWith(unit.hp);
        }
    }
}
