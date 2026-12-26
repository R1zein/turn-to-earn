using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

// The game is lost when the core of the base is destroyed: time stops until a restart.
public class DefeatService : IInitializable, IDisposable
{
    [Inject] private BaseCore core;

    public event Action OnDefeat;

    public void Initialize() => core.Health.OnDeath += Lose;

    // The pause must not outlive the scene.
    public void Dispose()
    {
        core.Health.OnDeath -= Lose;
        Time.timeScale = 1f;
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void Lose()
    {
        Time.timeScale = 0f;
        OnDefeat?.Invoke();
    }
}
