using System;
using System.Collections.Generic;
using UnityEngine;
using Zenject;
using Object = UnityEngine.Object;

// The core defends itself: every time it has lost another GameConfig.CoreDischargeShare of
// its health, lightning strikes the enemies nearest to it. Mending the core does not take
// back what has already been counted, so repairs neither delay a discharge nor repeat one.
public class CoreDefense : IInitializable, IDisposable
{
    private const float HitEffectLifetime = 3f;

    [Inject] private BaseCore core;
    [Inject] private GameConfig config;

    private readonly Collider[] hits = new Collider[256];
    private readonly List<StatsHandler> near = new List<StatsHandler>();

    private float lastHP;
    private float lost;

    public float Charge => lost;

    public void RestoreCharge(float charge)
    {
        Remember();
        lost = Mathf.Max(0f, charge);
    }

    public void Initialize()
    {
        lastHP = core.Health.currHP;
        core.Health.OnDamage += Count;
        core.Health.OnHealed += Remember;
    }

    public void Dispose()
    {
        core.Health.OnDamage -= Count;
        core.Health.OnHealed -= Remember;
    }

    private void Remember() => lastHP = core.Health.currHP;

    private void Count()
    {
        lost += lastHP - core.Health.currHP;
        Remember();

        float charge = core.Health.maxHP * config.CoreDischargeShare;
        while (lost >= charge && core.Health.currHP > 0f)
        {
            lost -= charge;
            Discharge();
        }
    }

    private void Discharge()
    {
        Vector3 middle = core.CrystalPoint;
        FindEnemies(middle);
        near.Sort((left, right) => SqrDistance(left, middle).CompareTo(SqrDistance(right, middle)));

        int count = Mathf.Min(near.Count, config.CoreDischargeTargets);
        for (int i = 0; i < count; i++)
        {
            StatsHandler enemy = near[i];
            Vector3 body = enemy.GetComponent<Collider>().bounds.center;
            Object.Instantiate(config.CoreBolt).Strike(middle, body);
            Object.Destroy(Object.Instantiate(config.CoreBoltHit, body, Quaternion.identity), HitEffectLifetime);
            enemy.TakeDamage(config.CoreDischargeDamage);
        }
    }

    private void FindEnemies(Vector3 middle)
    {
        near.Clear();
        int count = Physics.OverlapSphereNonAlloc(middle, config.CoreDischargeRadius, hits, Physics.AllLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            StatsHandler stats = hits[i].GetComponentInParent<StatsHandler>();
            if (stats != null && stats.fraction == Fraction.Enemy && !stats.IsDead && !near.Contains(stats))
                near.Add(stats);
        }
    }

    private float SqrDistance(StatsHandler body, Vector3 point) => (body.transform.position - point).sqrMagnitude;
}
