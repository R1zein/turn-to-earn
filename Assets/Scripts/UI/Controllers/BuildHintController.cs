using UnityEngine.UIElements;
using Zenject;

// One line at the bottom of the screen with the keys of what is going on: placing a
// ghost or dismantling. When F would do nothing, says why instead. Hidden the rest of
// the time and under an open panel.
public class BuildHintController : IInitializable, ITickable
{
    [Inject] private UIDocument document;
    [Inject] private BuildService buildService;
    [Inject] private Dismantler dismantler;
    [Inject] private InputService input;

    private Label hint;

    public void Initialize()
    {
        hint = document.rootVisualElement.Q<Label>("BuildHint");
    }

    public void Tick()
    {
        string text = Text();
        hint.EnableInClassList("hidden", text == null);
        if (text != null)
            hint.text = text;
    }

    private string Text()
    {
        if (input.Mode != InputMode.Gameplay)
            return null;
        if (dismantler.IsActive)
            return "F - DISMANTLE     TAB - STOP";
        if (buildService.Current == null)
            return null;

        string place = !buildService.CanAfford(buildService.Current) ? "NOT ENOUGH RESOURCES"
            : !buildService.IsNearCore ? "TOO FAR FROM THE CORE"
            : !buildService.CanPlace ? "NO ROOM HERE"
            : buildService.IsWall && !buildService.Drawing ? "F - START" : "F - PLACE";
        if (buildService.IsWall)
        {
            string action = buildService.Drawing ? "WHEEL - FLIP" : "WHEEL - TURN";
            return $"{buildService.WallCount} x 2m   /   {buildService.WallCost} WOOD     {place}     {action}     Z/X - HEIGHT     TAB - CANCEL";
        }
        string end = "     " + place + "     TAB - CHANGE OR CANCEL";
        if (!buildService.IsOnGrid)
            return "WHEEL - TURN" + end;

        string height = buildService.HeightSteps > 0 ? "UP" : buildService.HeightSteps < 0 ? "DOWN" : "LEVEL";
        return "WHEEL - TURN     Z / X - HEIGHT: " + height + end;
    }
}
