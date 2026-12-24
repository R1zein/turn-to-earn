using System;
using UnityEngine.UIElements;
using Zenject;

// STORAGE at a shed: how much it adds now and at the next level, and the upgrade.
public class StorageTab : IStructureTab, IInitializable, IDisposable
{
    [Inject] private UIDocument document;
    [Inject] private StorageService storages;
    [Inject] private ResourceWallet wallet;
    [Inject] private ResourceMarks marks;

    private VisualElement options, nowMarks, nextMarks, nextBlock;
    private VisualTreeAsset rowTemplate;
    private Storage storage;
    private LevelRow row;

    public string Name => "Storage";

    public void Initialize()
    {
        VisualElement root = document.rootVisualElement;
        options = root.Q("StorageOptions");
        nowMarks = root.Q("StorageNow");
        nextMarks = root.Q("StorageNext");
        nextBlock = root.Q("StorageNextBlock");
        rowTemplate = root.Q<TemplateContainer>("UpgradeRowTemplate").templateSource;
        wallet.OnChanged += OnWalletChanged;
        storages.OnUpgraded += OnUpgraded;
    }

    public void Dispose()
    {
        wallet.OnChanged -= OnWalletChanged;
        storages.OnUpgraded -= OnUpgraded;
    }

    public bool IsFor(Structure structure) => structure.TryGetComponent(out Storage _);

    public void Show(Structure structure)
    {
        storage = structure.GetComponent<Storage>();
        options.Clear();
        TemplateContainer element = rowTemplate.Instantiate();
        row = new LevelRow(element, structure.Icon, () => storages.TryUpgrade(storage));
        options.Add(element);
        Refresh();
    }

    public void Hide() => storage = null;

    private void OnWalletChanged(AllResources _) => Refresh();

    private void OnUpgraded(Storage _) => Refresh();

    private void Refresh()
    {
        if (storage == null)
            return;

        StorageLevel next = storages.NextOf(storage);
        marks.Show(nowMarks, storages.CapacityOf(storage), wallet.Current, isPrice: false);
        nextBlock.EnableInClassList("hidden", next == null);
        if (next != null)
            marks.Show(nextMarks, next.Capacity, wallet.Current, isPrice: false);
        row.Show($"LEVEL {storage.Level} OF {storages.MaxLevel}", "MORE OF EACH RESOURCE FITS WHILE IT STANDS",
            next?.Price, wallet.Current, marks);
    }
}
