using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Zenject;

// BOTS at the shop table: buy helper bots and raise the level of each kind. Bought bots
// appear at the table's spawn point; ShopService and BotUpgrades take the price.
public class BotsTab : IStructureTab, IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private ItemCards cards;
    [Inject] private GameConfig config;
    [Inject] private ShopService shop;
    [Inject] private BotUpgrades bots;
    [Inject] private ResourceWallet wallet;
    [Inject] private ResourceMarks marks;

    private readonly List<Action> unsubscribe = new List<Action>();
    private readonly List<(Button card, LevelRow row, BotOffer offer)> offers = new List<(Button, LevelRow, BotOffer)>();
    private Vector3 spawnPosition;

    public string Name => "Bots";

    public void Initialize()
    {
        VisualElement root = document.rootVisualElement;
        VisualElement list = root.Q("BotOptions");
        VisualElement upgradeList = root.Q("BotUpgradeOptions");
        VisualTreeAsset rowTemplate = root.Q<TemplateContainer>("UpgradeRowTemplate").templateSource;
        foreach (BotOffer offer in config.BotOffers)
        {
            NPCFacade bot = offer.Bot;
            BotKind kind = BotUpgrades.KindOf(bot);
            Button card = cards.Add(list, offer.Title, offer.Icon, () => shop.TryBuyBot(bot, spawnPosition), unsubscribe);
            TemplateContainer row = rowTemplate.Instantiate();
            upgradeList.Add(row);
            offers.Add((card, new LevelRow(row, offer.Icon, () => bots.TryUpgrade(kind)), offer));
        }
        // Bots keep mining, and dying, while the window is open.
        wallet.OnChanged += OnWalletChanged;
        bots.OnChanged += Refresh;
        Refresh();
    }

    public void Dispose()
    {
        wallet.OnChanged -= OnWalletChanged;
        bots.OnChanged -= Refresh;
        foreach (Action action in unsubscribe)
            action();
    }

    public bool IsFor(Structure structure) => structure.TryGetComponent(out ShopTable _);

    public void Show(Structure structure)
    {
        spawnPosition = structure.GetComponent<ShopTable>().spawnPosition.position;
    }

    public void Hide()
    {
    }

    private void OnWalletChanged(AllResources _) => Refresh();

    private void Refresh()
    {
        foreach (var (card, row, offer) in offers)
        {
            BotKind kind = BotUpgrades.KindOf(offer.Bot);
            card.Q<Label>("Title").text = $"{offer.Title} {bots.Count(kind)}/{shop.Limit(kind)}";
            cards.ShowPrice(card, offer.Bot.requiredResources);
            card.SetEnabled(shop.HasRoom(kind));

            row.Show($"{offer.Title} - LEVEL {bots.Level(kind)}", Describe(kind), bots.Next(kind)?.Price,
                wallet.Current, marks);
        }
    }

    private string Describe(BotKind kind)
    {
        BotLevel now = bots.Current(kind);
        BotLevel next = bots.Next(kind) ?? now;
        string work = kind == BotKind.Miner
            ? Growth("YIELD", now.Yield, next.Yield)
            : Growth("DAMAGE", now.Damage, next.Damage);
        return work + "   " + Growth("HEALTH", now.Health, next.Health);
    }

    private static string Growth(string what, float now, float next) =>
        now == next ? $"{what} x{now:0.##}" : $"{what} x{now:0.##} > x{next:0.##}";
}
