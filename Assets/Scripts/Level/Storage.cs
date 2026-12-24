using UnityEngine;
using Zenject;

// A shed or a chest: while it stands, more of each resource fits (StorageService).
// The level is this one's own, so a second storage starts from the first level again.
public class Storage : MonoBehaviour
{
    [Inject] private StorageService storages;

    private bool isCounted;

    public int Level { get; set; } = 1;

    // Paid for its levels so far, given back when it is dismantled.
    public AllResources UpgradeCost { get; set; } = new AllResources();

    private void OnEnable()
    {
        // The ghost carries the same body but holds nothing until it is placed.
        isCounted = GetComponentInParent<Ghost>() == null;
        if (isCounted)
            storages.Add(this);
    }

    // Destroyed and dismantled both end here.
    private void OnDisable()
    {
        if (isCounted)
            storages.Remove(this);
    }
}
