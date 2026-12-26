using UnityEngine;
using Zenject;

// Mouse look, on the camera. The camera takes its whole world rotation from here
// every frame; the body under it is turned to the same yaw by PlayerMovement at
// the physics rate. The body's Transform is never written: that would knock an
// interpolated Rigidbody back to its last physics pose and make walking stutter.
//
// Sensitivity and smoothing are the hand-tuned values of the old controller and
// the angle math is the same — only who turns the body has changed.
public class PlayerLook : MonoBehaviour
{
    [SerializeField] private float sensitivity = 2f;
    [SerializeField] private float smoothing = 1.5f;

    [Inject] private InputService input;
    private Player character;

    // x — yaw, y — pitch (up is positive), degrees.
    private Vector2 angles;
    private Vector2 frameVelocity;

    public float Yaw => angles.x;
    public float Pitch => angles.y;

    public void Restore(float yaw, float pitch)
    {
        angles = new Vector2(yaw, pitch);
        frameVelocity = Vector2.zero;
        transform.rotation = Quaternion.Euler(-pitch, yaw, 0f);
    }

    private void Awake()
    {
        character = GetComponentInParent<Player>();
        angles.x = transform.eulerAngles.y;
    }

    private void Update()
    {
        Vector2 rawFrameVelocity = input.Look * sensitivity;
        frameVelocity = Vector2.Lerp(frameVelocity, rawFrameVelocity, 1f / smoothing);
        angles += frameVelocity;
        angles.y = Mathf.Clamp(angles.y, -90f, 90f);

        float remaining = character != null ? character.PoisonSeconds : 0f;
        float roll = 0f;
        if (remaining > 0f)
        {
            float fade = Mathf.SmoothStep(0f, 1f, Mathf.Min(remaining, (5f - remaining) * 3f));
            roll = fade * (2.4f * Mathf.Sin(Time.time * 3f) + 0.6f * Mathf.Sin(Time.time * 5f));
        }
        transform.rotation = Quaternion.Euler(-angles.y, angles.x, roll);
    }
}
