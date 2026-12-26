using System.Collections.Generic;
using UnityEngine;

// Spikes in the ground: slide out and hurt every enemy standing in the trigger, once per
// cooldown. Each strike takes one use, however many it caught; the trap's health is the
// uses it has left, so after the last one it is gone. Its fraction is Neutral, which
// leaves enemies' weapons nothing to hit: only striking wears it out.
[RequireComponent(typeof(StatsHandler))]
public class SpikeTrap : MonoBehaviour
{
    private const float SpikesUpSeconds = 0.5f;
    private const float SpikesOutSpeed = 8f;    // m/s, too fast to dodge
    private const float SpikesInSpeed = 1f;

    [SerializeField, Min(0.1f)] private float cooldown = 1.5f;
    [SerializeField] private float damage = 50f;
    [Tooltip("Slides between hiddenY and 0 along its local Y")]
    [SerializeField] private Transform spikes;
    [SerializeField] private float hiddenY = -0.5f;

    // Filled by OnTriggerStay after every physics step and emptied at the next one, so
    // enemies that died or left need no bookkeeping, and one with two colliders counts once.
    private readonly HashSet<StatsHandler> inside = new HashSet<StatsHandler>();
    private StatsHandler uses;
    private float nextStrike;
    private float spikesUpUntil;

    private void Awake()
    {
        uses = GetComponent<StatsHandler>();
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
        uses.TakeDamage(1f);
    }

    private void SetSpikes(float y)
    {
        Vector3 position = spikes.localPosition;
        position.y = y;
        spikes.localPosition = position;
    }
}
