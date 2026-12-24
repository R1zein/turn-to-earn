using Zenject;

// The player has one base: the first site chosen stays.
public class FortificationService
{
    [Inject] private LevelAnchors anchors;

    public Fortification Current { get; private set; }

    public bool TrySelect(string id)
    {
        if (Current != null)
            return false;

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
