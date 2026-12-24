using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Zenject;

// BASE at the shop table: pick a base site, then build its parts. Only forwards the
// choice to FortificationService.
public class BaseTab : IStructureTab, IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private ItemCards cards;
    [Inject] private GameConfig config;
    [Inject] private FortificationService fortifications;

    private readonly List<Action> unsubscribe = new List<Action>();
    private readonly List<(Button card, string partName)> partCards = new List<(Button, string)>();
    private readonly List<(Label price, FortificationOption option)> sites = new List<(Label, FortificationOption)>();
    private VisualElement fortificationList, partList;
    private Button back;
    private Label hint;

    public string Name => "Base";

    public void Initialize()
    {
        VisualElement root = document.rootVisualElement;
        fortificationList = root.Q("FortificationOptions");
        partList = root.Q("PartOptions");
        hint = root.Q<Label>("BaseHint");
        back = root.Q<Button>("BaseBack");
        back.clicked += ShowSites;
        unsubscribe.Add(() => back.clicked -= ShowSites);

        foreach (FortificationOption option in config.FortificationOptions)
        {
            string id = option.Id;
            Button card = cards.Add(fortificationList, option.Title, option.Icon, new AllResources(),
                () => SelectSite(id), unsubscribe);
            sites.Add((card.Q<Label>("Price"), option));
        }
        foreach (FortificationPartOption option in config.FortificationParts)
        {
            string partName = option.PartName;
            Button card = cards.Add(partList, option.Title, option.Icon, new AllResources(),
                () => BuildPart(partName), unsubscribe);
            partCards.Add((card, partName));
        }
    }

    public void Dispose()
    {
        foreach (Action action in unsubscribe)
            action();
    }

    public bool IsFor(Structure structure) => structure.TryGetComponent(out ShopTable _);

    public void Show(Structure structure) => Redraw();

    public void Hide()
    {
    }

    private void Redraw()
    {
        bool isChosen = fortifications.Current != null;
        fortificationList.EnableInClassList("hidden", isChosen);
        partList.EnableInClassList("hidden", !isChosen);
        back.EnableInClassList("hidden", !isChosen);
        hint.text = "CHOOSE A BASE";
        foreach (var (price, option) in sites)
        {
            price.text = fortifications.IsBuilt(option.Id) ? "OPEN" : "BUILD FREE";
            if (isChosen && option.Id == fortifications.Current.ID)
                hint.text = option.Title;
        }
        RefreshParts();
    }

    private void SelectSite(string id)
    {
        if (fortifications.TrySelect(id))
            Redraw();
    }

    private void ShowSites()
    {
        fortifications.ClearSelection();
        Redraw();
    }

    private void BuildPart(string partName)
    {
        fortifications.TryBuildPart(partName);
        RefreshParts();
    }

    // A built part's card goes dark and says so: each part is built once.
    private void RefreshParts()
    {
        foreach (var (card, partName) in partCards)
        {
            bool isBuilt = fortifications.IsPartBuilt(partName);
            card.SetEnabled(!isBuilt);
            card.Q<Label>("Price").text = isBuilt ? "BUILT" : "FREE";
        }
    }
}
