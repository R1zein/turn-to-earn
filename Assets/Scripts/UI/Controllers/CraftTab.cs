using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// CRAFT at a station: its recipes and, below them, its queue with the progress of the
// first one. A tool is listed only as the next tier of what the player has.
public class CraftTab : IStructureTab, IInitializable, ITickable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private UITemplate templates;
    [Inject] private BalanceConfig balance;
    [Inject] private CraftingService crafting;
    [Inject] private Equipment equipment;
    [Inject] private ResourceWallet wallet;
    [Inject] private ResourceMarks marks;

    private readonly List<(Button action, VisualElement price, Label status, Recipe recipe)> rows =
        new List<(Button, VisualElement, Label, Recipe)>();
    private VisualElement options, queueIcons, progressFill;
    private Label queueCount, queueStatus;
    private VisualTreeAsset rowTemplate;
    private CraftStation station;

    public string Name => "Craft";

    public void Initialize()
    {
        VisualElement root = document.rootVisualElement;
        options = root.Q("CraftOptions");
        queueIcons = root.Q("CraftQueueIcons");
        progressFill = root.Q("CraftProgressFill");
        queueCount = root.Q<Label>("CraftQueueCount");
        queueStatus = root.Q<Label>("CraftQueueStatus");
        // The same row as in MODIFY.
        rowTemplate = root.Q<TemplateContainer>("UpgradeRowTemplate").templateSource;

        wallet.OnChanged += OnWalletChanged;
        crafting.OnChanged += OnQueueChanged;
        equipment.OnChanged += OnToolChanged;
    }

    public void Dispose()
    {
        wallet.OnChanged -= OnWalletChanged;
        crafting.OnChanged -= OnQueueChanged;
        equipment.OnChanged -= OnToolChanged;
    }

    public bool IsFor(Structure structure) => structure.TryGetComponent(out CraftStation _);

    public void Show(Structure structure)
    {
        station = structure.GetComponent<CraftStation>();
        Rebuild();
        DrawQueue();
    }

    public void Hide() => station = null;

    public void Tick()
    {
        if (station != null)
            progressFill.style.width = Length.Percent(crafting.Progress(station) * 100f);
    }

    private void Rebuild()
    {
        options.Clear();
        rows.Clear();
        foreach (Recipe recipe in balance.Recipes)
        {
            if (!crafting.IsOffered(station, recipe))
                continue;

            TemplateContainer row = rowTemplate.Instantiate();
            row.Q("UpgradeIcon").style.backgroundImage = new StyleBackground(recipe.Icon);
            row.Q<Label>("UpgradeTitle").text = recipe.Title;
            row.Q<Label>("UpgradeDescription").text = recipe.Description;

            Button action = row.Q<Button>("UpgradeAction");
            action.text = "CRAFT  " + recipe.Seconds + " S";
            action.clicked += () => crafting.TryEnqueue(station, recipe);
            rows.Add((action, row.Q("UpgradePrice"), row.Q<Label>("UpgradeStatus"), recipe));
            options.Add(row);
        }
        Refresh();
    }

    private void Refresh()
    {
        bool isQueueFull = crafting.IsQueueFull(station);
        foreach (var (action, price, status, recipe) in rows)
        {
            string problem = crafting.IsToolOrdered(recipe) ? "ALREADY ORDERED"
                : isQueueFull ? "QUEUE IS FULL"
                : !(wallet.Current >= recipe.Price) ? "NOT ENOUGH RESOURCES"
                : string.Empty;
            action.SetEnabled(problem.Length == 0);
            status.text = problem;
            status.EnableInClassList("hidden", problem.Length == 0);
            marks.Show(price, recipe.Price, wallet.Current, isPrice: true);
        }
    }

    private void DrawQueue()
    {
        IReadOnlyList<Recipe> queue = crafting.Queue(station);
        queueCount.text = queue.Count + " / " + balance.CraftQueueSize;
        queueStatus.text = crafting.IsWaiting(station) ? "STORAGE IS FULL - WAITING FOR ROOM"
            : queue.Count > 0 ? queue[0].Title
            : "NOTHING IN PRODUCTION";
        queueStatus.EnableInClassList("text-hot", crafting.IsWaiting(station));
        queueStatus.EnableInClassList("text-muted", !crafting.IsWaiting(station));

        queueIcons.Clear();
        for (int i = 0; i < queue.Count; i++)
        {
            VisualElement slot = templates.ToolSlot.Instantiate().Q("Slot");
            slot.Q<Label>("Key").text = (i + 1).ToString();
            slot.Q("Icon").style.backgroundImage = new StyleBackground(queue[i].Icon);
            queueIcons.Add(slot);
        }
    }

    private void OnWalletChanged(AllResources _)
    {
        if (station != null)
            Refresh();
    }

    // Any station's: a tool ordered at another one is taken here too.
    private void OnQueueChanged(CraftStation _)
    {
        if (station == null)
            return;

        Refresh();
        DrawQueue();
    }

    private void OnToolChanged(ToolKind _)
    {
        if (station != null)
            Rebuild();
    }
}
