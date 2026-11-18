using UnityEngine;

/// <summary>Turns a menu board (around its own vertical axis) so it always faces the player, also after moving.</summary>
public class FacePlayer : MonoBehaviour
{
    public float speed = 4f;
    Transform cam;

    void LateUpdate()
    {
        if (!cam) { if (Camera.main) cam = Camera.main.transform; else return; }
        Vector3 d = transform.position - cam.position;   // board's forward points away from the viewer (text faces -Z)
        d.y = 0f;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-speed * Time.deltaTime));
    }
}
