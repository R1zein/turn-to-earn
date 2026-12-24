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

    // Set by whoever holds the weapon: a wave's growth, a bot's level, a tool's tier.
    public float Multiplier { get; set; } = 1f;

    // Replaces the prefab's number where the damage comes from a config.
    public void SetDamage(float value) => damage = value;

    private void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger)
            return;

        StatsHandler stats = other.GetComponentInParent<StatsHandler>();
        if (stats != null && stats.fraction == targetFraction)
            stats.TakeDamage(damage * Multiplier);
    }
}
