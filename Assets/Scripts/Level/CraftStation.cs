using UnityEngine;
using Zenject;

// A structure that makes things: a workbench, a bloomery. Being one gives its window
// the CRAFT tab. The queue is CraftingService's; the body only shows that it works.
public class CraftStation : MonoBehaviour
{
    [SerializeField] private StationKind kind;
    [Tooltip("On only while it is making something: fire, smoke, light")]
    [SerializeField] private GameObject[] workEffects = new GameObject[0];

    [Inject] private CraftingService crafting;

    public StationKind Kind => kind;

    private void Awake() => SetWorking(false);

    // Destroyed, dismantled or replaced by an upgrade: all of them switch it off first.
    private void OnDisable() => crafting.Cancel(this);

    public void SetWorking(bool isWorking)
    {
        foreach (GameObject effect in workEffects)
            effect.SetActive(isWorking);
    }
}
