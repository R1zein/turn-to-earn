using System.Collections.Generic;
using UnityEngine;
using Zenject;

// A wave ends when its last enemy dies, so none may stay stuck somewhere on the way.
// One that has not moved for a while and has nothing to fight nearby goes back to its
// portal; if that does not help, it dies.
public class WaveStragglers : ITickable
{
    private const float CheckInterval = 1f;
    private const float StuckSeconds = 25f;
    private const float StuckDistance = 2f;
    private const float FightDistance = 8f;     // waiting for a turn in a crowd is not stuck
    private const int MaxReturns = 2;

    private class Straggler
    {
        public Enemy Enemy;
        public Vector3 Portal;
        public Vector3 Place;
        public float Since;
        public int Returns;
    }

    private readonly List<Straggler> watched = new List<Straggler>();
    private float nextCheck;

    public void Watch(Enemy enemy) => watched.Add(new Straggler
    {
        Enemy = enemy,
        Portal = enemy.transform.position,
        Place = enemy.transform.position,
        Since = Time.time,
    });

    public void Tick()
    {
        if (Time.time < nextCheck)
            return;
        nextCheck = Time.time + CheckInterval;

        watched.RemoveAll(entry => entry.Enemy == null || entry.Enemy.Health.IsDead);
        // A copy: a death may start something that adds to the list.
        foreach (Straggler entry in watched.ToArray())
            Check(entry);
    }

    private static void Check(Straggler entry)
    {
        Vector3 place = entry.Enemy.transform.position;
        if ((place - entry.Place).sqrMagnitude > StuckDistance * StuckDistance || entry.Enemy.IsNearTarget(FightDistance))
        {
            entry.Place = place;
            entry.Since = Time.time;
            return;
        }
        if (Time.time - entry.Since < StuckSeconds)
            return;

        entry.Since = Time.time;
        entry.Place = entry.Portal;
        if (++entry.Returns > MaxReturns)
            entry.Enemy.Health.TakeDamage(entry.Enemy.Health.currHP);
        else
            entry.Enemy.ReturnTo(entry.Portal);
    }
}
