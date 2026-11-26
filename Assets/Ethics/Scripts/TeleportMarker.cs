using UnityEngine;

/// <summary>
/// Shows a ring on the floor where you will land when you teleport (look at the floor + tilt your head).
/// The target is frozen as soon as you start tilting your head, so the tilt itself no longer moves it –
/// you arrive exactly where the ring was.
/// </summary>
public class TeleportMarker : MonoBehaviour
{
    public static TeleportMarker Instance { get; private set; }
    public Transform cam;
    public LineRenderer ring, inner;
    public float maxDistance = 25f, freezeRoll = 6f;

    public bool HasTarget { get; private set; }
    public Vector3 Target { get; private set; }
    public Vector3 Normal { get; private set; }

    void Awake() { Instance = this; }

    void LateUpdate()
    {
        if (!cam) return;
        float roll = cam.eulerAngles.z;
        if (roll > 180f) roll -= 360f;
        bool tilting = Mathf.Abs(roll) > freezeRoll;

        RaycastHit hit = default;
        bool onFloor = !InstructionOverlay.IsOpen &&
                       Physics.Raycast(cam.position, cam.forward, out hit, maxDistance) && hit.transform.GetComponent<TeleportSurface>();
        if (onFloor && (!tilting || !HasTarget)) { Target = TeleportArea.Clamp(hit.transform, hit.point); Normal = hit.normal; HasTarget = true; }
        if (!onFloor && !tilting) HasTarget = false;

        bool show = HasTarget && (onFloor || tilting);
        ring.enabled = inner.enabled = show;
        if (!show) return;
        transform.position = Target + Normal * 0.03f;
        transform.rotation = Quaternion.FromToRotation(Vector3.up, Normal);
        // grows a little and turns green while you tilt (the further, the closer you are to jumping)
        float k = Mathf.Clamp01((Mathf.Abs(roll) - freezeRoll) / 12f);
        Color c = Color.Lerp(new Color(0.3f, 0.85f, 1f, 0.9f), new Color(0.3f, 1f, 0.4f, 1f), k);
        ring.startColor = ring.endColor = c;
        inner.startColor = inner.endColor = c;
        float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
        transform.localScale = Vector3.one * pulse * (1f + 0.25f * k);
    }

    /// Called by TeleportSurface after jumping.
    public void Clear() => HasTarget = false;
}
