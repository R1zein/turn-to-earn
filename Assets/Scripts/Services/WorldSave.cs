using System;
using System.Collections.Generic;
using UnityEngine;

// Plain values only. Prefab keys are resolved against the current scene's configuration.
[Serializable]
public class WorldSave
{
    public int version;
    public string savedAt;
    public Vector3 position;
    public float yaw, pitch, health, coreHealth, coreCharge, hour;
    public int wave, tool, miners, defenders;
    public int[] tiers;
    public AllResources resources;
    public int poisonTicks;
    public float poisonDelay, poisonDamage, stun, immunity;
    public List<BuildingState> buildings = new();
    public List<UnitState> bots = new();
    public List<UnitState> enemies = new();
    public List<PortalState> portals = new();
    public List<NodeState> nodes = new();
    public List<GuardState> camps = new();
}

[Serializable]
public class UnitState
{
    public string prefab;
    public Vector3 position;
    public Quaternion rotation;
    public float hp;
    public int wave;
}

[Serializable]
public class BuildingState : UnitState
{
    public bool onGrid;
    public bool shortWall;
    public Vector2Int min;
    public int turns, storage;
    public AllResources price, upgrades, weaponCost;
    public string weapon;
    public float weaponHp, progress;
    public List<string> queue = new();
}

[Serializable]
public class PortalState
{
    public int index, wave, next, regular, spiders;
    public float delay;
}

[Serializable]
public class NodeState
{
    public string key, prefab;
    public int remaining;
    public float delay;
}

[Serializable]
public class GuardState
{
    public int alive;
    public float delay;
}
