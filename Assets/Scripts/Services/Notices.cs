using System;

// Short messages to the player ("STORAGE IS FULL", "WAVE 3"). Any service may show one;
// NoticeHudController draws them.
public class Notices
{
    public event Action<string> OnShown;

    public void Show(string text) => OnShown?.Invoke(text);
}
