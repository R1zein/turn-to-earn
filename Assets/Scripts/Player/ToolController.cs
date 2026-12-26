using UnityEngine;
using Zenject;

// A tool that swings on attack: the swing's animation event mines the node in front of
// it. What it can mine, how much a hit gives and how hard a blade hurts come from the
// tier the player has (Equipment), not from the prefab.
public class ToolController : MonoBehaviour
{
    private Animator animator;
    private SoundController soundController;
    [SerializeField] private ToolKind kind;

    [Inject] private InputService input;
    [Inject] private Camera aimCamera;
    [Inject] private Equipment equipment;
    [Inject] private Notices notices;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        soundController = GetComponent<SoundController>();
    }

    // Only the tool in hand is active, so only it swings.
    private void OnEnable()
    {
        input.OnAttack += Swing;
        // Only a sword has these.
        foreach (DamageDealer blade in GetComponentsInChildren<DamageDealer>(true))
            blade.SetDamage(equipment.Tier(kind).Damage);
    }

    private void OnDisable()
    {
        input.OnAttack -= Swing;
    }

    private void Swing()
    {
        animator.SetTrigger("Hit");
    }

    public void Hit()
    {
        //точка куда луч попал
        RaycastHit hit;
        //луч из центра экрана
        Ray screenRay = aimCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
        //проверяет попадания луча 
        if (Physics.Raycast(screenRay, out hit, 1.5f, Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Viewmodel"), QueryTriggerInteraction.Ignore))
        {
            ResourceController resourceController = hit.collider.gameObject.GetComponentInParent<ResourceController>();
            if (resourceController != null)
                Mine(resourceController);
        }
    }

    // A wrong tool says nothing; the right one of too low a tier says what is missing.
    private void Mine(ResourceController node)
    {
        if (equipment.NeedsBetter(kind, node.resource))
            notices.Show("NEEDS A BETTER " + kind.ToString().ToUpperInvariant());
        else if (equipment.CanMine(kind, node.resource))
        {
            ToolTier tier = equipment.Tier(kind);
            if (node.TakeHit(tier.Yield, tier.MaxPerHit))
                soundController.PlayMiningSound();
            else
                notices.Show("STORAGE IS FULL");
        }
    }
}
