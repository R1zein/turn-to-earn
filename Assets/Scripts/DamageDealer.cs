using System.Collections.Generic;
using UnityEngine;

// A weapon trigger: hurts what it touches once on contact, if it belongs to the
// target fraction. Friend or foe is decided only by fraction. A body may be made of
// parts with their own colliders (the gate, the turret on a tower), so a hit on a part
// counts for its nearest owner. Only solid colliders can be hit: a trigger is a zone
// (the gate's doorway, a trap's reach) or another weapon, not a body.
public class DamageDealer : MonoBehaviour
{
    [SerializeField] private Fraction targetFraction;
    [SerializeField] private float damage;
    [Tooltip("Seconds between hits on something it keeps touching: a hand that stays in a wall. 0 - only on contact")]
    [SerializeField, Min(0f)] private float repeatSeconds;

    private readonly Dictionary<StatsHandler, float> nextHits = new Dictionary<StatsHandler, float>();
    private StatsHandler wielder;

    // Set by whoever holds the weapon: a wave's growth, a bot's level, a tool's tier.
    public float Multiplier { get; set; } = 1f;

    // Replaces the prefab's number where the damage comes from a config.
    public void SetDamage(float value) => damage = value;

    private void Awake() => wielder = GetComponentInParent<StatsHandler>();

    private void OnTriggerEnter(Collider other) => Touch(other);

    private void OnTriggerStay(Collider other)
    {
        if (repeatSeconds > 0f)
            Touch(other);
    }

    private void Touch(Collider other)
    {
        // A corpse lies with its hands in what it was hitting for a few seconds.
        if (other.isTrigger || (wielder != null && wielder.IsDead))
            return;

        StatsHandler stats = other.GetComponentInParent<StatsHandler>();
        if (stats == null || stats.fraction != targetFraction)
            return;

        if (repeatSeconds > 0f)
        {
            if (nextHits.TryGetValue(stats, out float next) && Time.time < next)
                return;
            nextHits[stats] = Time.time + repeatSeconds;
        }
        stats.TakeDamage(damage * Multiplier, wielder);
    }
}
