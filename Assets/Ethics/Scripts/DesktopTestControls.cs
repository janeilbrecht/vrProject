using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Editor-only testing without a phone:
/// hold the right mouse button to look around, left click = tap on the looked-at object.
/// Does nothing in builds.
/// </summary>
public class DesktopTestControls : MonoBehaviour
{
#if UNITY_EDITOR
    public float sensitivity = 0.15f;
    float yaw, pitch;

    void Start()
    {
        yaw = transform.eulerAngles.y;
    }

    void Update()
    {
        Mouse m = Mouse.current;
        if (m == null) return;

        if (m.rightButton.isPressed)
        {
            Vector2 d = m.delta.ReadValue();
            yaw += d.x * sensitivity;
            pitch = Mathf.Clamp(pitch - d.y * sensitivity, -80f, 80f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        if (m.leftButton.wasPressedThisFrame && CameraInteract.selected != null)
            CameraInteract.selected.SendMessage("Interact");
    }
#endif
}
