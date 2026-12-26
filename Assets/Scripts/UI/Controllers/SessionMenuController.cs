using System;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

public class SessionMenuController : IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private InputService input;
    [Inject] private GameStarter game;
    [Inject] private DefeatService defeat;
    [Inject] private Camera view;
    [Inject] private ToolsSwap tools;
    [Inject] private BaseCore core;
    private VisualElement panel;
    private Label title, status;
    private Button start, load, resume, save, quit;
    private WorldSave slot;
    private bool paused;
    private bool leaving;
    private bool failed;

    public void Initialize()
    {
        panel = document.rootVisualElement.Q("SessionMenu");
        title = panel.Q<Label>("SessionTitle");
        status = panel.Q<Label>("SessionStatus");
        start = panel.Q<Button>("NewGame");
        load = panel.Q<Button>("LoadGame");
        resume = panel.Q<Button>("ResumeGame");
        save = panel.Q<Button>("SaveExit");
        quit = panel.Q<Button>("QuitGame");
        start.clicked += NewGame;
        load.clicked += Load;
        resume.clicked += Resume;
        save.clicked += SaveExit;
        quit.clicked += Quit;
        input.OnPause += Pause;
        input.OnUiClose += Resume;
        defeat.OnDefeat += Hide;
        Show(false);
        // Frame the core without turning or moving the player's body.
        tools.ShowTools(false);
        Vector3 position = core.transform.position + new Vector3(7, 3, -4);
        Vector3 target = core.transform.position + new Vector3(-1, 1.9f, -3.6f);
        Quaternion rotation = Quaternion.LookRotation(target - position);
        view.worldToCameraMatrix = Matrix4x4.Scale(new Vector3(1, 1, -1))
            * Matrix4x4.TRS(position, rotation, Vector3.one).inverse;
        try
        {
            slot = game.Read(out string info);
            status.text = info;
        }
        catch (Exception ex)
        {
            status.text = "INCOMPATIBLE SAVE";
            Debug.LogWarning(ex);
        }
        load.SetEnabled(slot != null);
    }

    private void Show(bool pause)
    {
        paused = pause;
        Time.timeScale = 0f;
        input.PushMode(InputMode.Ui);
        title.text = pause ? "PAUSED" : "TURN TO EARN";
        start.EnableInClassList("hidden", pause);
        load.EnableInClassList("hidden", pause);
        quit.EnableInClassList("hidden", pause);
        resume.EnableInClassList("hidden", !pause);
        save.EnableInClassList("hidden", !pause);
        panel.RemoveFromClassList("hidden");
        document.rootVisualElement.Q("HudLayer").AddToClassList("hidden");
        document.rootVisualElement.Q("WorldMarkersLayer").AddToClassList("hidden");
    }

    private void Hide()
    {
        panel.AddToClassList("hidden");
        document.rootVisualElement.Q("HudLayer").RemoveFromClassList("hidden");
        document.rootVisualElement.Q("WorldMarkersLayer").RemoveFromClassList("hidden");
        paused = false;
    }

    private void Pause()
    {
        if (leaving || Time.timeScale == 0f)
            return;
        Show(true);
        save.SetEnabled(game.CanSave);
        status.text = game.CanSave ? "SAVE AND RETURN TO THE MAIN MENU" : "SESSION ENDED";
        if (!game.CanSave)
        {
            quit.RemoveFromClassList("hidden");
            quit.text = "MAIN MENU";
        }
    }

    private void Resume()
    {
        if (!paused || leaving)
            return;
        EnterWorld();
    }

    private void EnterWorld()
    {
        Hide();
        input.PopMode();
        Time.timeScale = 1f;
    }

    private void NewGame() => Begin(null);
    private void Load() => Begin(slot);

    private void Begin(WorldSave data)
    {
        if (leaving || failed)
            return;
        try
        {
            game.Begin(data);
            slot = null;
            view.ResetWorldToCameraMatrix();
            tools.ShowTools(true);
            EnterWorld();
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            failed = true;
            status.text = "START FAILED   /   RETURN TO MENU";
            start.SetEnabled(false);
            load.SetEnabled(false);
            quit.text = "MAIN MENU";
        }
    }

    private void SaveExit()
    {
        if (leaving || !paused)
            return;
        try
        {
            game.Save();
            leaving = true;
            game.ReturnToMenu();
        }
        catch (Exception ex)
        {
            leaving = false;
            Debug.LogException(ex);
            status.text = "SAVE FAILED   /   RETRY OR RESUME";
        }
    }

    private void Quit()
    {
        if (paused || failed)
            game.ReturnToMenu();
        else
            Application.Quit();
    }

    public void Dispose()
    {
        start.clicked -= NewGame;
        load.clicked -= Load;
        resume.clicked -= Resume;
        save.clicked -= SaveExit;
        quit.clicked -= Quit;
        input.OnPause -= Pause;
        input.OnUiClose -= Resume;
        defeat.OnDefeat -= Hide;
        Time.timeScale = 1f;
    }
}
