using System;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// Health of the core under the clock, and a warning when something starts hitting it.
public class CoreHudController : IInitializable, IDisposable
{
    private const float WarningInterval = 15f;

    [Inject] private UIDocument document;
    [Inject] private BaseCore core;
    [Inject] private Notices notices;

    private Label value;
    private float nextWarning;

    public void Initialize()
    {
        value = document.rootVisualElement.Q<Label>("CoreValue");
        core.Health.OnDamage += Warn;
        core.Health.OnDamage += Redraw;
        core.Health.OnHealed += Redraw;
        Redraw();
    }

    public void Dispose()
    {
        core.Health.OnDamage -= Warn;
        core.Health.OnDamage -= Redraw;
        core.Health.OnHealed -= Redraw;
    }

    private void Warn()
    {
        if (Time.time < nextWarning)
            return;
        nextWarning = Time.time + WarningInterval;
        notices.Show("THE CORE IS UNDER ATTACK");
    }

    private void Redraw()
    {
        float share = Mathf.Max(0f, core.Health.currHP) / core.Health.maxHP;
        value.text = $"{Mathf.CeilToInt(share * 100f)}%";
        value.EnableInClassList("text-accent", share > 0.5f);
        value.EnableInClassList("text-hot", share <= 0.5f);
    }
}
