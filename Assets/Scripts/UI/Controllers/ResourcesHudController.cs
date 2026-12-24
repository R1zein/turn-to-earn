using System;
using System.Collections.Generic;
using UnityEngine.UIElements;
using Zenject;

// What the player has and how much fits, a row per ResourceKind ("<Kind>Row"). Full
// ones turn hot: mining more of them is wasted effort. Coal and ingots appear with the
// first one obtained and stay.
public class ResourcesHudController : IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private ResourceWallet wallet;

    private readonly Dictionary<ResourceKind, (VisualElement row, Label value, Label capacity)> rows =
        new Dictionary<ResourceKind, (VisualElement, Label, Label)>();

    public void Initialize()
    {
        foreach (ResourceKind kind in AllResources.Kinds)
        {
            VisualElement row = document.rootVisualElement.Q(kind + "Row");
            rows.Add(kind, (row, row.Q<Label>("Value"), row.Q<Label>("Capacity")));
        }
        wallet.OnChanged += Redraw;
        Redraw(wallet.Current);
    }

    public void Dispose() => wallet.OnChanged -= Redraw;

    private void Redraw(AllResources resources)
    {
        foreach (ResourceKind kind in AllResources.Kinds)
        {
            var (row, value, capacity) = rows[kind];
            if (resources[kind] > 0)
                row.RemoveFromClassList("hidden");
            value.text = resources[kind].ToString();
            capacity.text = "/" + wallet.Capacity[kind];
            bool isFull = wallet.IsFull(kind);
            value.EnableInClassList("text-hot", isFull);
            value.EnableInClassList("text-accent", !isFull);
        }
    }
}
