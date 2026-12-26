using UnityEngine;
using UnityEngine.Serialization;
using Zenject;

// A tree, a rock, a vein. Every hit moves some of its store into the wallet; empty, it
// vanishes and frees its spawn point. What kind of resource it holds is the subclass's.
public abstract class ResourceController : MonoBehaviour
{
    [SerializeField] private ParticleSystem destroyEffect;

    [Inject] protected ResourceWallet wallet;
    [Inject] private ResourceNodeSpawner spawner;

    // Any collider/renderer: ore veins use a SphereCollider, and looking for a
    // MeshCollider left them null - a mined-out vein threw on death and never vanished.
    private Collider nodeCollider;
    private Renderer nodeRenderer;
    [FormerlySerializedAs("resourse")] public MineableResource resource;
    private bool isDying = false;
    [SerializeField] protected int resourceStore;
    [SerializeField] protected int oneHitResource;

    protected abstract ResourceKind Kind { get; }

    // The storage can take more of what it holds.
    public int Remaining => resourceStore;
    public void RestoreRemaining(int amount) => resourceStore = amount;

    public bool HasRoom => !wallet.IsFull(Kind);

    private void Start()
    {
        nodeCollider = GetComponent<Collider>();
        nodeRenderer = GetComponent<Renderer>();
    }

    private void OnDestroy() => spawner.Release(this);

    // `yield` is the tool's or the bot's: a better one empties the node faster, it does
    // not get more out of it. False when there is nowhere to put the resource.
    public bool TakeHit(float yield = 1f, int maxPerHit = 0)
    {
        if (isDying)
            return true;
        if (!HasRoom)
            return false;

        int amount = Mathf.Min(resourceStore, Mathf.Max(1, Mathf.RoundToInt(oneHitResource * yield)));
        if (maxPerHit > 0)
            amount = Mathf.Min(amount, maxPerHit);
        resourceStore -= amount;
        wallet.Add(new AllResources(Kind, amount));
        if (resourceStore <= 0)
        {
            isDying = true;
            _ = DeathEffect();
        }
        return true;
    }

    private async Awaitable DeathEffect()
    {
        // Mined out: bots stop walking to it while the effect plays.
        GetComponent<Targetable>().MakeUnavailable();
        nodeCollider.enabled = false;
        nodeRenderer.enabled = false;
        Instantiate(destroyEffect, transform.position, Quaternion.identity);
        await Awaitable.WaitForSecondsAsync(2f, destroyCancellationToken);
        Destroy(gameObject);
    }
}
