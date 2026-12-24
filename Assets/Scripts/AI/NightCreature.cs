using System.Collections.Generic;
using UnityEngine;
using Zenject;

public sealed class NightCreature : Enemy
{
    private enum Attack { Blast, Beam }

    [SerializeField] private Attack attack;
    [SerializeField] private float damage;
    [SerializeField] private float poisonDamage;
    [SerializeField] private float stunDuration;
    public float DamageMultiplier { get; set; } = 1f;
    [SerializeField] private float impactTime;
    [SerializeField] private float attackDuration;
    [SerializeField] private float recovery;
    [SerializeField] private LineRenderer beam;
    [SerializeField] private GameObject explosion;
    [Inject] private WeaponSight sight;

    private Targetable victim;
    private float started;
    private float ready;
    private bool fired;
    private string pose;
    private bool exploded;

    protected override Vector3 AttackOrigin => attack == Attack.Beam
        ? transform.position + Vector3.up * 1.55f
        : AimPoint;

    private void Start()
    {
        // The vendor clips also call into sample-scene audio and particle scripts.
        animator.fireEvents = false;
    }

    protected override void NPCAnimationControl(bool engaging)
    {
        if (pose == "Attack")
        {
            float elapsed = Time.time - started;
            if (attack == Attack.Blast)
            {
                motor.Stop();
                if (elapsed >= impactTime)
                    Detonate();
                return;
            }

            // The eye loses its charge if the target escapes or breaks sight.
            if (engaging && Target == victim)
            {
                beam.SetPosition(0, AttackOrigin);
                beam.SetPosition(1, victim.ClosestPoint(AttackOrigin));
                if (!fired && elapsed >= impactTime)
                {
                    fired = true;
                    StatsHandler health = victim.Health;
                    health.TakeDamage(damage * DamageMultiplier);
                    if (health.TryGetComponent(out Player player))
                        player.Stun(stunDuration);
                }
                beam.enabled = elapsed < impactTime + 0.18f;
                beam.widthMultiplier = fired ? 0.095f : 0.012f;
                if (elapsed < attackDuration)
                    return;
            }
            if (beam != null)
                beam.enabled = false;
            victim = null;
        }

        if (engaging && Time.time >= ready && Target.Health != null)
        {
            victim = Target;
            started = Time.time;
            ready = started + attackDuration + recovery;
            fired = false;
            Animate("Attack");
            return;
        }
        Animate(!engaging && motor.IsMoving ? "Run" : "Idle");
    }

    private void Animate(string state)
    {
        if (pose == state)
            return;
        pose = state;
        animator.CrossFadeInFixedTime(state, 0.08f, 0, 0f);
    }

    private void Detonate()
    {
        exploded = true;
        Destroy(Instantiate(explosion, AimPoint, Quaternion.identity), 4f);
        var struck = new HashSet<StatsHandler>();
        foreach (Collider hit in Physics.OverlapSphere(AimPoint, 3f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            Targetable target = hit.GetComponentInParent<Targetable>();
            if (target == null || !target.IsAvailable || target.Faction is not (Fraction.Player or Fraction.Friendly)
                || !struck.Add(target.Health) || !sight.CanSee(transform, AimPoint, target))
                continue;
            StatsHandler health = target.Health;
            if (health.TryGetComponent(out Player player))
            {
                health.TakeDamage(damage * DamageMultiplier);
                player.Poison(poisonDamage * DamageMultiplier);
            }
            else
                health.TakeDamage((damage + 5f * poisonDamage) * DamageMultiplier);
        }
        Health.TakeDamage(Health.currHP);
    }

    protected override void PlayDeath()
    {
        if (beam != null)
            beam.enabled = false;
        if (!exploded)
            Animate("Death");
    }
}
