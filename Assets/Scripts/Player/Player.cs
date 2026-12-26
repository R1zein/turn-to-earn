using UnityEngine;
using Zenject;

// While a panel holds the mouse, InputService switches the on-foot action map off,
// so walking and looking stop without this body having to know about panels.
public class Player : MonoBehaviour
{
    private StatsHandler statsHandler;
    [InjectOptional] private Notices notices;
    private float stunnedUntil;
    private float stunImmuneUntil;
    private float nextTick;
    private int ticks;
    private float tickDamage;

    public bool Stunned => Time.time < stunnedUntil;
    public float PoisonSeconds => ticks > 0 ? Mathf.Max(0f, nextTick + ticks - 1 - Time.time) : 0f;

    public void CaptureEffects(WorldSave save)
    {
        save.poisonTicks = ticks;
        save.poisonDelay = Mathf.Max(0, nextTick - Time.time);
        save.poisonDamage = tickDamage;
        save.stun = Mathf.Max(0, stunnedUntil - Time.time);
        save.immunity = Mathf.Max(0, stunImmuneUntil - Time.time);
    }

    public void RestoreEffects(WorldSave save)
    {
        ticks = save.poisonTicks;
        nextTick = Time.time + save.poisonDelay;
        tickDamage = save.poisonDamage;
        stunnedUntil = Time.time + save.stun;
        stunImmuneUntil = Time.time + save.immunity;
    }

    public void Stun(float duration)
    {
        if (Time.time < stunImmuneUntil || statsHandler.IsDead)
            return;
        stunnedUntil = Time.time + duration;
        stunImmuneUntil = stunnedUntil + 1f;
        notices?.Show("STUNNED");
    }

    public void Poison(float damagePerSecond)
    {
        if (statsHandler.IsDead)
            return;
        if (ticks == 0)
            nextTick = Time.time + 1f;
        ticks = 5;
        tickDamage = damagePerSecond;
        notices?.Show("POISONED");
    }

    private void Update()
    {
        while (ticks > 0 && Time.time >= nextTick && !statsHandler.IsDead)
        {
            ticks--;
            nextTick += 1f;
            statsHandler.TakeDamage(tickDamage);
        }
    }
    public Camera deathCamera;

    void Awake()
    {
        statsHandler = GetComponent<StatsHandler>();
    }
    private void Death()
    {
        var camera = Instantiate(deathCamera, transform.position, transform.rotation);
        var position = camera.transform.position;
        position.y += 5;
        position.z -= 2.5f;
        camera.transform.Rotate(70, 0, 0);
        camera.transform.position = position;
        Destroy(gameObject);
    }
    private void OnEnable()
    {
        statsHandler.OnDeath += Death;
    }

    private void OnDisable()
    {
        statsHandler.OnDeath -= Death;
    }
}
