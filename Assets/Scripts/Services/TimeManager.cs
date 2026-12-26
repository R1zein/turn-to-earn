using System;
using UnityEngine;
using Zenject;

// The world clock starts when the player leaves the main menu.
public class TimeManager : ITickable
{
    [Inject] private GameConfig config;
    [Inject] private DayCycle dayCycle;

    private float timer;   // seconds since midnight
    private bool isRunning;

    // Continuous hour 0..24 since midnight; the start hour until the clock runs.
    public float Hour => isRunning ? timer / config.SecondsPerHour : config.StartHour;

    public int Hours { get; private set; }
    public int Minutes { get; private set; }
    public event Action OnClockChanged;

    public void Begin(float? hour = null)
    {
        timer = (hour ?? config.StartHour) * config.SecondsPerHour;
        Hours = Minutes = -1;
        isRunning = true;
    }

    public void Tick()
    {
        if (!isRunning || Time.timeScale == 0f)
            return;

        float secondsPerHour = config.SecondsPerHour;
        timer += Time.deltaTime;
        if (timer >= secondsPerHour * 24)
            timer = 0;

        int hours = (int)(timer / secondsPerHour);
        int minutes = (int)((timer % secondsPerHour) / (secondsPerHour / 60));
        if (hours != Hours || minutes != Minutes)
        {
            Hours = hours;
            Minutes = minutes;
            OnClockChanged?.Invoke();
        }

        dayCycle.Advance(timer / secondsPerHour);
    }
}
