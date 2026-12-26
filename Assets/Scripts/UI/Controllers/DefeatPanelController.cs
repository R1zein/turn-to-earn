using System;
using UnityEngine.UIElements;
using Zenject;

// The screen after the core is lost: how many waves it stood, and a restart.
public class DefeatPanelController : IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private DefeatService defeat;
    [Inject] private WaveService waves;
    [Inject] private InputService input;

    private VisualElement panel;
    private Label result;
    private Button restart;

    public void Initialize()
    {
        panel = document.rootVisualElement.Q("DefeatPanel");
        result = panel.Q<Label>("DefeatResult");
        restart = panel.Q<Button>("RestartButton");
        restart.clicked += defeat.Restart;
        defeat.OnDefeat += Show;
    }

    public void Dispose()
    {
        restart.clicked -= defeat.Restart;
        defeat.OnDefeat -= Show;
    }

    private void Show()
    {
        result.text = $"REACHED WAVE {waves.Number}";
        panel.RemoveFromClassList("hidden");
        input.PushMode(InputMode.Ui);
    }
}
