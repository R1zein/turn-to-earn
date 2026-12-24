using UnityEngine;
using Zenject;

public class Building : MonoBehaviour
{
    [Inject] private BalanceConfig balance;

    [Tooltip("Wreckage left where it stood; empty leaves nothing. Looks only: no colliders")]
    [SerializeField] private GameObject rubble;

    private StatsHandler statsHandler;
    public AudioClip[] audioClips;
    private AudioSource audioSource;
    private void Awake()
    {
        statsHandler = GetComponent<StatsHandler>();
        audioSource = GetComponent<AudioSource>();
    }
    private void OnEnable()
    {
        statsHandler.OnDeath += Death;
        statsHandler.OnDamage += TakeDamage;
    }

    private void Death()
    {
        if (rubble != null)
            Instantiate(rubble, transform.position, transform.rotation).AddComponent<Rubble>().Lifetime = balance.RubbleLifetime;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
    private void OnDisable()
    {
        statsHandler.OnDeath -= Death;
        statsHandler.OnDamage -= TakeDamage;
    }

    private void TakeDamage()
    {
        int randomIndex = Random.Range(0,audioClips.Length);
        audioSource.PlayOneShot(audioClips[randomIndex]);
    }
}
