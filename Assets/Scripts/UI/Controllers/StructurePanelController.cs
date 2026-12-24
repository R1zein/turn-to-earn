using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// Bottom right: icon, name and health of the structure the player is looking at.
// Within reach of E, what E does is said under the crosshair: the tabs of the window
// it opens (MODIFY on a wall), or OPEN / CLOSE for a gate the player stands at.
// Hidden when nothing is aimed at or a panel holds the mouse.
public class StructurePanelController : IInitializable, ITickable
{
    private const float Reach = 12f;

    [Inject] private UIDocument document;
    [Inject] private Camera camera;
    [Inject] private InputService input;
    [Inject] private StructureLookup structures;
    [Inject] private StructureWindowController window;

    private VisualElement panel;
    private VisualElement icon;
    private Label title;
    private Label health;
    private VisualElement fill;
    private VisualElement hint;
    private Label hintText;
    private Structure captioned;
    private Gate gate;
    private string captions;

    public void Initialize()
    {
        VisualElement root = document.rootVisualElement;
        panel = root.Q("StructurePanel");
        icon = root.Q("StructureIcon");
        title = root.Q<Label>("StructureTitle");
        health = root.Q<Label>("StructureHealth");
        fill = root.Q("StructureHealthFill");
        hint = root.Q("StructureHint");
        hintText = root.Q<Label>("StructureHintText");
    }

    public void Tick()
    {
        Structure structure = Aimed(out float distance);
        panel.EnableInClassList("hidden", structure == null);
        if (structure == null)
        {
            hint.AddToClassList("hidden");
            return;
        }

        StatsHandler stats = structure.Stats;
        float hp = Mathf.Clamp(stats.currHP, 0f, stats.maxHP);
        title.text = structure.Title;
        icon.style.backgroundImage = new StyleBackground(structure.Icon);
        health.text = Mathf.CeilToInt(hp) + " / " + Mathf.CeilToInt(stats.maxHP);
        fill.style.width = Length.Percent(hp / stats.maxHP * 100f);

        // Captions are worked out once per structure, not every frame.
        if (structure != captioned)
        {
            captioned = structure;
            captions = window.Captions(structure);
            structure.TryGetComponent(out gate);
        }

        // A gate answers E anywhere in its zone, a window only within reach of the ray.
        string text = gate != null && gate.CanToggle ? (gate.IsOpen ? "CLOSE" : "OPEN")
            : distance <= PlayerInteraction.Reach ? captions
            : string.Empty;
        hintText.text = text;
        hint.EnableInClassList("hidden", text.Length == 0);
    }

    private Structure Aimed(out float distance)
    {
        distance = 0f;
        // The camera lives on the player and is destroyed with it on death.
        if (!camera || input.Mode != InputMode.Gameplay)
            return null;

        Ray ray = camera.ScreenPointToRay(new Vector2(Screen.width / 2, Screen.height / 2));
        if (!Physics.Raycast(ray, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Viewmodel"), QueryTriggerInteraction.Ignore))
            return null;
        distance = hit.distance;
        return structures.ForInteraction(hit);
    }
}
