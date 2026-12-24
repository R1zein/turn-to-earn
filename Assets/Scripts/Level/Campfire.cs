using UnityEngine;
using Zenject;

// Heals the player who stays close. The flame itself is a Fire next to it, lit all day.
public class Campfire : MonoBehaviour
{
    [Inject] private Player player;

    [SerializeField] private float radius = 4f;
    [SerializeField] private float healPerSecond = 5f;

    private StatsHandler playerStats;

    private void Start() => playerStats = player.GetComponent<StatsHandler>();

    private void Update()
    {
        // The player's body is destroyed on death.
        if (playerStats == null || playerStats.currHP >= playerStats.maxHP)
            return;

        if ((playerStats.transform.position - transform.position).sqrMagnitude <= radius * radius)
            playerStats.Heal(healPerSecond * Time.deltaTime);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
