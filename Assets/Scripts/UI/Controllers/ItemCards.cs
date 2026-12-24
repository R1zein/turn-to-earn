using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// Makes ItemCard elements from the template: icon, title and a click handler. Prices
// change colour with the wallet, so ShowPrice is called again whenever that changes.
// Each click subscription goes into the caller's list so its panel can drop them in Dispose.
public class ItemCards
{
    [Inject] private UITemplate templates;
    [Inject] private ResourceMarks marks;
    [Inject] private ResourceWallet wallet;

    public Button Add(VisualElement parent, string title, Sprite icon, Action onClick, List<Action> unsubscribe)
    {
        var card = templates.ItemCard.Instantiate().Q<Button>("Card");
        card.Q<Label>("Title").text = title;
        card.Q("Icon").style.backgroundImage = new StyleBackground(icon);

        // Add the card itself, not the template's wrapper, so the row lays it out.
        parent.Add(card);
        card.clicked += onClick;
        unsubscribe.Add(() => card.clicked -= onClick);
        return card;
    }

    // Too dear: faded, but it still answers the mouse and what is missing stays readable.
    public void ShowPrice(Button card, AllResources price)
    {
        marks.Show(card.Q("Price"), price, wallet.Current, isPrice: true);
        card.EnableInClassList("btn-faded", !(wallet.Current >= price));
    }

    // A word in place of the price: "BUILT", "OPEN".
    public void ShowStatus(Button card, string text)
    {
        card.Q("Price").AddToClassList("hidden");
        var status = card.Q<Label>("Status");
        status.RemoveFromClassList("hidden");
        status.text = text;
    }
}
