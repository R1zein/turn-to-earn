using System;
using System.Collections.Generic;
using UnityEngine;

// The numbers of progression, all in one asset to balance the game without code:
// what the player starts with, recipes, tool tiers, storage and bot levels, how waves
// grow. Read-only at runtime. Prices of buildings stay on their ghosts and prices of
// upgrades on their structures; numbers of time and spawning are in GameConfig.
[CreateAssetMenu(menuName = "Data/Balance Config")]
public class BalanceConfig : ScriptableObject
{
    [Header("Resources")]
    [SerializeField] private AllResources startResources = new AllResources();
    [Tooltip("How many of each fit without any storage")]
    [SerializeField] private AllResources baseCapacity = new AllResources();
    [Tooltip("Seconds before a mined-out node grows again")]
    [SerializeField] private float nodeRespawnSeconds = 120f;

    [Header("Crafting")]
    [SerializeField] private Recipe[] recipes = new Recipe[0];
    [Tooltip("How many orders one station holds, with the one being made")]
    [SerializeField] private int craftQueueSize = 5;

    [Header("Tools (tiers of a kind go from worst to best)")]
    [SerializeField] private ToolTier[] toolTiers = new ToolTier[0];

    [Header("Storage: level 1 is what a built shed gives, its price is not used")]
    [SerializeField] private StorageLevel[] storageLevels = new StorageLevel[0];

    [Header("Bots: level 1 is a bought bot, its price is not used")]
    [SerializeField] private BotLevel[] minerLevels = new BotLevel[0];
    [SerializeField] private BotLevel[] defenderLevels = new BotLevel[0];
    [SerializeField] private int maxMiners = 6;
    [SerializeField] private int maxDefenders = 6;

    [Header("Waves: added to 1 for every wave after the first")]
    [SerializeField] private float enemyHealthPerWave = 0.1f;
    [SerializeField] private float enemyDamagePerWave = 0.05f;
    [Tooltip("Paid for every enemy killed")]
    [SerializeField] private AllResources killReward = new AllResources();
    [Tooltip("Paid when the last enemy of a wave dies, times the wave's number")]
    [SerializeField] private AllResources waveReward = new AllResources();

    [Header("Structures")]
    [Tooltip("Seconds the wreckage of a destroyed structure stays")]
    [SerializeField] private float rubbleLifetime = 90f;

    public AllResources StartResources => startResources;
    public AllResources BaseCapacity => baseCapacity;
    public float NodeRespawnSeconds => nodeRespawnSeconds;
    public IReadOnlyList<Recipe> Recipes => recipes;
    public int CraftQueueSize => craftQueueSize;
    public IReadOnlyList<ToolTier> ToolTiers => toolTiers;
    public IReadOnlyList<StorageLevel> StorageLevels => storageLevels;
    public IReadOnlyList<BotLevel> MinerLevels => minerLevels;
    public IReadOnlyList<BotLevel> DefenderLevels => defenderLevels;
    public int MaxMiners => maxMiners;
    public int MaxDefenders => maxDefenders;
    public float EnemyHealthPerWave => enemyHealthPerWave;
    public float EnemyDamagePerWave => enemyDamagePerWave;
    public AllResources KillReward => killReward;
    public AllResources WaveReward => waveReward;
    public float RubbleLifetime => rubbleLifetime;
}

// Which structure makes a recipe.
public enum StationKind
{
    Workbench,  // tools
    Bloomery,   // ore into ingots, wood into coal
}

public enum ToolKind
{
    Sword, Pickaxe, Axe, Hammer     // the order of the number keys
}

// One line in a station's CRAFT tab: takes the price at once, gives the output or the
// tool when done.
[Serializable]
public class Recipe
{
    public StationKind Station;
    public string Title;
    public string Description;
    public Sprite Icon;
    public AllResources Price = new AllResources();
    public float Seconds = 5f;
    [Tooltip("What it makes; all zeros for a tool")]
    public AllResources Output = new AllResources();
    [Tooltip("Gives the player a tool instead of resources")]
    public bool MakesTool;
    public ToolKind Tool;
    [Tooltip("Tier of that tool, 0 is the starting one. Offered only when the player has the tier before it")]
    public int ToolTier;
}

[Serializable]
public class ToolTier
{
    public ToolKind Kind;
    public string Title;
    public Sprite Icon;
    [Tooltip("Sword: HP per hit")]
    public float Damage;
    [Tooltip("Pickaxe and axe: times what a node gives per hit")]
    public float Yield = 1f;
    [Tooltip("Maximum units per strike after the yield multiplier. Zero means no limit.")]
    [Min(0)] public int MaxPerHit;
    [Tooltip("Pickaxe and axe: what it can mine")]
    public MineableResource[] Mines = new MineableResource[0];
    [Tooltip("Hammer: HP given back per hit")]
    public float Repair;
}

[Serializable]
public class StorageLevel
{
    public AllResources Price = new AllResources();
    [Tooltip("How much this storage adds at this level, in total, not on top of the level before")]
    public AllResources Capacity = new AllResources();
}

// Levels are shared by every bot of the kind, bought before or after the upgrade.
[Serializable]
public class BotLevel
{
    public AllResources Price = new AllResources();
    [Tooltip("Miner: times what a node gives per hit")]
    public float Yield = 1f;
    [Tooltip("Defender: times its damage")]
    public float Damage = 1f;
    [Tooltip("Times its health")]
    public float Health = 1f;
}
