using UnityEngine;
using Zenject;

// A burning light: torch, brazier, campfire. Flickers a little; with onlyAtNight it
// burns from dusk to dawn. Asks the clock instead of waiting for a period to begin,
// so a torch built in the middle of the night is lit at once.
public class Fire : MonoBehaviour
{
    [Inject] private GameConfig config;
    [Inject] private TimeManager timeManager;

    [SerializeField] private Light glow;
    [Tooltip("Flame shown only while it burns; may be empty")]
    [SerializeField] private GameObject flame;
    [SerializeField] private bool onlyAtNight = true;
    [Tooltip("Share of the light's intensity the flicker takes away at most")]
    [SerializeField, Range(0f, 1f)] private float flicker = 0.25f;
    [SerializeField] private float flickerSpeed = 4f;

    private float intensity;
    private float phase;

    private void Awake()
    {
        intensity = glow.intensity;
        // Torches in a row must not flicker in step.
        phase = Random.value * 100f;
    }

    private void Update()
    {
        bool isLit = !onlyAtNight || config.IsDark(timeManager.Hour);
        glow.enabled = isLit;
        if (flame != null && flame.activeSelf != isLit)
            flame.SetActive(isLit);
        if (isLit)
            glow.intensity = intensity * (1f - flicker * Mathf.PerlinNoise(phase, Time.time * flickerSpeed));
    }
}
