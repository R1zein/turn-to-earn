using UnityEngine;

// The heart of the base: waves come for it, everything is built around it, and the game
// is lost with it (DefeatService). A body only: health, name and target type are its
// StatsHandler, Structure and Targetable.
[RequireComponent(typeof(StatsHandler))]
public class BaseCore : MonoBehaviour
{
    [Tooltip("Switched off when the core is destroyed")]
    [SerializeField] private GameObject crystal;

    public StatsHandler Health { get; private set; }

    // Where its lightning comes from.
    public Vector3 CrystalPoint => crystal.transform.position;

    private void Awake() => Health = GetComponent<StatsHandler>();

    private void OnEnable() => Health.OnDeath += Shatter;

    private void OnDisable() => Health.OnDeath -= Shatter;

    private void Shatter() => crystal.SetActive(false);
}
