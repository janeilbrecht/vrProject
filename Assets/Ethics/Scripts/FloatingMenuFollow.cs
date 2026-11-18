using UnityEngine;

/// <summary>
/// Keeps the menu floating up and to the side of the player at a fixed distance,
/// following them when they move and always turned towards them.
/// The offset is in the player's frame (not the head's), so the menu stays put when you look around.
/// </summary>
public class FloatingMenuFollow : MonoBehaviour
{
    public Transform player;
    public Transform head;
    public Vector3 offset = new Vector3(-1.1f, 0.85f, 0.7f);
    public float follow = 6f;

    void Start() => Snap();

    void LateUpdate()
    {
        if (!player || !head) return;
        Vector3 target = head.position + player.rotation * offset;
        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-follow * Time.deltaTime));
        Vector3 look = transform.position - head.position;
        if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);
    }

    public void Snap()
    {
        if (!player || !head) return;
        transform.position = head.position + player.rotation * offset;
        transform.rotation = Quaternion.LookRotation(transform.position - head.position);
    }
}
