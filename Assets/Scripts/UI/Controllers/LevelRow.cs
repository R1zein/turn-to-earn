using System;
using UnityEngine;
using UnityEngine.UIElements;

// An UpgradeRow element for something that grows by levels (a storage, a kind of
// bots): what it is now and next, the price of the next level and the button.
public class LevelRow
{
    private readonly Label title, description, status;
    private readonly VisualElement price;
    private readonly Button action;

    public LevelRow(VisualElement row, Sprite icon, Action onClick)
    {
        row.Q("UpgradeIcon").style.backgroundImage = new StyleBackground(icon);
        title = row.Q<Label>("UpgradeTitle");
        description = row.Q<Label>("UpgradeDescription");
        status = row.Q<Label>("UpgradeStatus");
        price = row.Q("UpgradePrice");
        action = row.Q<Button>("UpgradeAction");
        action.text = "UPGRADE";
        action.clicked += onClick;
    }

    // `nextPrice` is null at the last level.
    public void Show(string titleText, string descriptionText, AllResources nextPrice, AllResources have, ResourceMarks marks)
    {
        title.text = titleText;
        description.text = descriptionText;

        bool hasNext = nextPrice != null;
        bool canAfford = hasNext && have >= nextPrice;
        price.EnableInClassList("hidden", !hasNext);
        action.EnableInClassList("hidden", !hasNext);
        action.SetEnabled(canAfford);
        status.text = hasNext ? "NOT ENOUGH RESOURCES" : "MAX LEVEL";
        status.EnableInClassList("hidden", canAfford);
        if (hasNext)
            marks.Show(price, nextPrice, have, isPrice: true);
    }
}
