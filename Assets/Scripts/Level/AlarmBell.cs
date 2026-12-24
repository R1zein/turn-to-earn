using UnityEngine;
using Zenject;

// Rings when a wave starts: the bell swings, dying down, and its AudioSource plays
// if it has a clip.
[RequireComponent(typeof(AudioSource))]
public class AlarmBell : MonoBehaviour
{
    [Inject] private WaveService waves;

    [Tooltip("Swings around its local X; the pivot is where it hangs")]
    [SerializeField] private Transform bell;
    [SerializeField] private float swingAngle = 35f;
    [Tooltip("Swings there and back per second")]
    [SerializeField] private float swingsPerSecond = 1.2f;
    [SerializeField, Min(0.1f)] private float ringSeconds = 6f;

    private AudioSource sound;
    private Quaternion rest;
    private float ringTime;
    private bool isRinging;

    private void Awake()
    {
        sound = GetComponent<AudioSource>();
        rest = bell.localRotation;
    }

    private void OnEnable() => waves.OnWaveStarted += Ring;

    private void OnDisable() => waves.OnWaveStarted -= Ring;

    private void Ring()
    {
        ringTime = 0f;
        isRinging = true;
        if (sound.clip != null)
            sound.Play();
    }

    private void Update()
    {
        if (!isRinging)
            return;

        ringTime += Time.deltaTime;
        isRinging = ringTime < ringSeconds;
        float strength = Mathf.Clamp01(1f - ringTime / ringSeconds);
        float angle = swingAngle * strength * Mathf.Sin(ringTime * swingsPerSecond * 2f * Mathf.PI);
        bell.localRotation = rest * Quaternion.Euler(angle, 0f, 0f);
    }
}
