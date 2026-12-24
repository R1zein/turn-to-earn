using System.Collections.Generic;
using UnityEngine;

// Hurts every enemy standing in its trigger once per cooldown and wears out a little
// with each one hurt. Spikes in the ground slide out when it strikes; a barricade is
// the same body with nothing to slide.
[RequireComponent(typeof(StatsHandler))]
public class SpikeTrap : MonoBehaviour
{
    private const float SpikesUpSeconds = 0.5f;
    private const float SpikesOutSpeed = 8f;    // m/s, too fast to dodge
    private const float SpikesInSpeed = 1f;

    [SerializeField, Min(0.1f)] private float cooldown = 1.5f;
    [SerializeField] private float damage = 25f;
    [Tooltip("HP the trap itself loses for every enemy hurt")]
    [SerializeField] private float wearPerHit = 5f;
    [Tooltip("Slides between hiddenY and 0 along its local Y; empty for a barricade")]
    [SerializeField] private Transform spikes;
    [SerializeField] private float hiddenY = -0.5f;

    // Filled by OnTriggerStay after every physics step and emptied at the next one, so
    // enemies that died or left need no bookkeeping, and one with two colliders counts once.
    private readonly HashSet<StatsHandler> inside = new HashSet<StatsHandler>();
    private StatsHandler stats;
    private float nextStrike;
    private float spikesUpUntil;

    private void Awake()
    {
        stats = GetComponent<StatsHandler>();
        if (spikes != null)
            SetSpikes(hiddenY);
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.TryGetComponent(out StatsHandler body) && body.fraction == Fraction.Enemy && !body.IsDead)
            inside.Add(body);
    }

    private void FixedUpdate()
    {
        if (inside.Count > 0 && Time.time >= nextStrike)
            Strike();
        inside.Clear();
    }

    private void Update()
    {
        if (spikes == null)
            return;

        bool isUp = Time.time < spikesUpUntil;
        SetSpikes(Mathf.MoveTowards(spikes.localPosition.y, isUp ? 0f : hiddenY,
            (isUp ? SpikesOutSpeed : SpikesInSpeed) * Time.deltaTime));
    }

    private void Strike()
    {
        nextStrike = Time.time + cooldown;
        spikesUpUntil = Time.time + SpikesUpSeconds;
        foreach (StatsHandler body in inside)
            body.TakeDamage(damage);
        // Last: this may destroy the trap.
        stats.TakeDamage(wearPerHit * inside.Count);
    }

    private void SetSpikes(float y)
    {
        Vector3 position = spikes.localPosition;
        position.y = y;
        spikes.localPosition = position;
    }
}
