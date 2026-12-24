using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Zenject;

// Bottom centre: which tool is on which number key, the one in hand lit. The icon is
// that of the tier the player has.
public class ToolBarController : IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private UITemplate templates;
    [Inject] private ToolsSwap tools;
    [Inject] private Equipment equipment;

    private readonly List<VisualElement> slots = new List<VisualElement>();

    public void Initialize()
    {
        VisualElement bar = document.rootVisualElement.Q("ToolBar");
        foreach (ToolKind kind in Enum.GetValues(typeof(ToolKind)))
        {
            VisualElement slot = templates.ToolSlot.Instantiate().Q("Slot");
            slot.Q<Label>("Key").text = (slots.Count + 1).ToString();
            // Add the slot itself, not the template's wrapper, so the row lays it out.
            bar.Add(slot);
            slots.Add(slot);
            DrawIcon(kind);
        }

        tools.OnToolChanged += Redraw;
        equipment.OnChanged += DrawIcon;
        Redraw();
    }

    public void Dispose()
    {
        tools.OnToolChanged -= Redraw;
        equipment.OnChanged -= DrawIcon;
    }

    private void DrawIcon(ToolKind kind) =>
        slots[(int)kind].Q("Icon").style.backgroundImage = new StyleBackground(equipment.Tier(kind).Icon);

    private void Redraw()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            bool isInHand = i == tools.ToolIndex;
            slots[i].EnableInClassList("outline-accent", isInHand);
            slots[i].EnableInClassList("btn-faded", !isInHand);
        }
    }
}
