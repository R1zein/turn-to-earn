using UnityEngine;

// Stakes in the enemies' way. It does not cut the NavMesh, so they walk straight into it
// and have to break it down (Enemy.FindBarrier), and every blow they land hurts them back.
// Its own robots pass through: their bodies exclude its layer.
[RequireComponent(typeof(StatsHandler))]
public class Barricade : MonoBehaviour
{
    public const string Layer = "Barricade";

    [Tooltip("Damage to an enemy for each hit it lands")]
    [SerializeField] private float damage = 8f;

    private StatsHandler stats;

    private void Awake() => stats = GetComponent<StatsHandler>();

    private void OnEnable() => stats.OnStruck += Prick;

    private void OnDisable() => stats.OnStruck -= Prick;

    private void Prick(StatsHandler striker)
    {
        if (striker.fraction == Fraction.Enemy)
            striker.TakeDamage(damage);
    }
}
