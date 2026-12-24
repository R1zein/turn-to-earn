using UnityEngine;

// Wreckage of a destroyed building: lies for Lifetime seconds, then sinks into the
// ground. Building adds this to the model it leaves, so the model needs no script.
public class Rubble : MonoBehaviour
{
    private const float SinkSeconds = 4f;
    private const float SinkSpeed = 0.5f;   // m/s

    private float age;

    public float Lifetime { get; set; }

    private void Update()
    {
        age += Time.deltaTime;
        if (age < Lifetime)
            return;

        transform.position += Vector3.down * (SinkSpeed * Time.deltaTime);
        if (age > Lifetime + SinkSeconds)
            Destroy(gameObject);
    }
}
