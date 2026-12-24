using Zenject;

// Selection belongs to the shop. Each site keeps its own buildings in the scene.
public class FortificationService
{
    [Inject] private LevelAnchors anchors;

    public Fortification Current { get; private set; }

    public void ClearSelection() => Current = null;

    public bool IsBuilt(string id)
    {
        Fortification site = FindSite(id);
        return site != null && site.gameObject.activeSelf;
    }

    public bool TrySelect(string id)
    {
        Fortification site = FindSite(id);
        if (site == null)
            return false;

        Current = site;
        site.gameObject.SetActive(true);
        return true;
    }

    private Fortification FindSite(string id)
    {
        foreach (Fortification fortification in anchors.Fortifications)
        {
            if (fortification.ID == id)
                return fortification;
        }
        return null;
    }

    // Each part is built once; repeated requests do nothing.
    public bool TryBuildPart(string partName) => Current != null && Current.TryBuildPart(partName);

    public bool IsPartBuilt(string partName) => Current != null && Current.IsPartBuilt(partName);
}
