using UnityEngine;

// One arc of the core's discharge: a jagged line that twitches, fades and is gone.
[RequireComponent(typeof(LineRenderer))]
public class LightningBolt : MonoBehaviour
{
    private const int Points = 12;
    private const float Lifetime = 0.35f;
    private const float TwitchInterval = 0.05f;
    private const float Spread = 0.07f;    // of the length

    private LineRenderer line;
    private Vector3 start;
    private Vector3 end;
    private float width;
    private float bornAt;
    private float nextTwitch;

    private void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.positionCount = Points;
        width = line.widthMultiplier;
        bornAt = Time.time;
    }

    public void Strike(Vector3 from, Vector3 to)
    {
        start = from;
        end = to;
        Twitch();
    }

    private void Update()
    {
        float age = (Time.time - bornAt) / Lifetime;
        if (age >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        line.widthMultiplier = width * (1f - age);
        if (Time.time >= nextTwitch)
            Twitch();
    }

    private void Twitch()
    {
        nextTwitch = Time.time + TwitchInterval;
        float spread = Vector3.Distance(start, end) * Spread;
        for (int i = 0; i < Points; i++)
        {
            float share = i / (Points - 1f);
            // Both ends stay where they are, the middle strays the most.
            Vector3 stray = Random.insideUnitSphere * (spread * Mathf.Sin(share * Mathf.PI));
            line.SetPosition(i, Vector3.Lerp(start, end, share) + stray);
        }
    }
}
