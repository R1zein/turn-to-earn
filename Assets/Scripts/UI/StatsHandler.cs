using System;
using UnityEngine;

public class StatsHandler : MonoBehaviour
{
    public float maxHP;
    public float currHP;
    public event Action OnDamage;
    public event Action OnDeath;
    // HP or its maximum went up.
    public event Action OnHealed;
    // Hit by someone's own hand or blade, and by whom: what a barricade pays back.
    public event Action<StatsHandler> OnStruck;
    public Fraction fraction;

    // Turrets and damage zones keep hitting a body until it is destroyed;
    // without this flag every such hit would raise OnDeath again.
    public bool IsDead { get; private set; }

    // Shots, blasts and traps leave the striker out: there is no one within reach to answer.
    public void TakeDamage(float damage, StatsHandler striker = null)
    {
        if (IsDead)
            return;

        currHP -= damage;
        OnDamage?.Invoke();
        if (striker != null)
            OnStruck?.Invoke(striker);
        if (currHP <= 0)
        {
            IsDead = true;
            OnDeath?.Invoke();
        }
    }

    // Repair: never above maxHP, and the dead stay dead.
    public void Heal(float amount)
    {
        if (IsDead)
            return;

        currHP = Mathf.Min(currHP + amount, maxHP);
        OnHealed?.Invoke();
    }

    // Tougher by this many times, keeping the share of health it has left.
    public void ScaleMax(float multiplier)
    {
        maxHP *= multiplier;
        currHP *= multiplier;
        OnHealed?.Invoke();
    }

    // A body that takes another's place (an upgraded wall) starts with what that one
    // had left instead of full health. Called right after it is born, before Start.
    public void StartWith(float hp)
    {
        currHP = hp;
    }

    private void Awake() => currHP = maxHP;

}

public enum Fraction
{
    Player,
    Friendly,
    Enemy,
    Neutral,
}
