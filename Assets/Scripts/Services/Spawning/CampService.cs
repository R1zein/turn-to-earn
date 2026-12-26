using System.Collections.Generic;
using UnityEngine;
using Zenject;

// Enemies that live on the map: guards and patrols of every EnemyCamp. A camp wakes when
// the player comes near and sleeps when they are far, so only the camps around cost
// anything; those killed stay dead until the whole camp respawns. They are not part of
// a wave, so a wave ends without them.
public class CampService : ITickable
{
    private const float CheckInterval = 0.5f;

    [Inject] private LevelAnchors anchors;
    [Inject] private EnemySpawner spawner;
    [Inject] private GameConfig config;
    [Inject] private BalanceConfig balance;
    [Inject] private ResourceWallet wallet;
    [Inject] private Player player;

    private class CampState
    {
        public EnemyCamp Camp;
        public int Alive;
        public float RespawnAt;
        public readonly List<Enemy> Awake = new List<Enemy>();
    }

    private List<CampState> camps;
    private float nextCheck;

    public void Capture(WorldSave save)
    {
        camps ??= CreateStates();
        foreach (CampState camp in camps)
            save.camps.Add(new GuardState { alive = camp.Alive, delay = Mathf.Max(0, camp.RespawnAt - Time.time) });
    }

    public void Restore(WorldSave save)
    {
        camps = CreateStates();
        for (int i = 0; i < Mathf.Min(camps.Count, save.camps.Count); i++)
        {
            camps[i].Alive = save.camps[i].alive;
            camps[i].RespawnAt = Time.time + save.camps[i].delay;
            if (camps[i].Alive > 0 && Vector3.Distance(save.position, camps[i].Camp.transform.position) < config.CampWakeDistance)
                for (int j = 0; j < camps[i].Alive; j++)
                    Wake(camps[i]);
        }
    }

    public void Tick()
    {
        // The player is destroyed on death.
        if (Time.timeScale == 0f || Time.time < nextCheck || player == null)
            return;
        nextCheck = Time.time + CheckInterval;

        camps ??= CreateStates();
        foreach (CampState state in camps)
            Check(state, Vector3.Distance(player.transform.position, state.Camp.transform.position));
    }

    private List<CampState> CreateStates()
    {
        var states = new List<CampState>();
        foreach (EnemyCamp camp in anchors.Camps)
            states.Add(new CampState { Camp = camp, Alive = camp.Count });
        return states;
    }

    private void Check(CampState state, float distance)
    {
        if (state.Awake.Count > 0)
        {
            if (distance > config.CampSleepDistance)
                Sleep(state);
            return;
        }

        // Never in front of the player's eyes.
        if (distance > config.CampWakeDistance || distance < config.CampWakeDistance * 0.5f)
            return;
        if (state.Alive == 0 && Time.time >= state.RespawnAt)
            state.Alive = state.Camp.Count;
        for (int i = 0; i < state.Alive; i++)
            Wake(state);
    }

    private void Wake(CampState state)
    {
        EnemyCamp camp = state.Camp;
        Vector2 place = Random.insideUnitCircle * camp.Spread;
        var route = new List<Vector3>();
        foreach (Vector3 point in camp.Route)
            route.Add(point + new Vector3(place.x, 0f, place.y));

        Enemy enemy = spawner.SpawnRoaming(camp.Enemy, route, config.CampProfile);
        if (enemy == null)
            return;

        state.Awake.Add(enemy);
        enemy.Health.OnDeath += () =>
        {
            wallet.Add(balance.KillReward);
            state.Awake.Remove(enemy);
            state.Alive--;
            if (state.Alive == 0)
                state.RespawnAt = Time.time + config.CampRespawnSeconds;
        };
    }

    private static void Sleep(CampState state)
    {
        foreach (Enemy enemy in state.Awake)
            Object.Destroy(enemy.gameObject);
        state.Awake.Clear();
    }
}
