using System;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// Under the clock: the next wave and the time until it, or how many enemies are left
// while there are any. Redrawn with the clock, which changes a few times a second.
public class WaveHudController : IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private WaveService waves;
    [Inject] private TimeManager timeManager;

    private Label title;
    private Label value;

    public void Initialize()
    {
        title = document.rootVisualElement.Q<Label>("WaveTitle");
        value = document.rootVisualElement.Q<Label>("WaveValue");
        waves.OnChanged += Redraw;
        timeManager.OnClockChanged += Redraw;
        Redraw();
    }

    public void Dispose()
    {
        waves.OnChanged -= Redraw;
        timeManager.OnClockChanged -= Redraw;
    }

    private void Redraw()
    {
        bool isFighting = waves.EnemiesLeft > 0;
        int seconds = Mathf.CeilToInt(waves.SecondsToNext);
        title.text = isFighting ? $"WAVE {waves.Number}" : $"WAVE {waves.Number + 1} IN";
        value.text = isFighting ? $"{waves.EnemiesLeft} LEFT" : $"{seconds / 60}:{seconds % 60:00}";
        value.EnableInClassList("text-accent", !isFighting);
        value.EnableInClassList("text-hot", isFighting);
    }
}
