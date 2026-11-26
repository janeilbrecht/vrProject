using UnityEngine;

/// <summary>
/// Put on a teleport floor to keep teleports a minimum distance from the walls (e.g. in the classroom,
/// so you can't stand with your head in the wall and look outside). Area in world X/Z.
/// </summary>
public class TeleportArea : MonoBehaviour
{
    public Vector2 min = new Vector2(-4.25f, -6.25f), max = new Vector2(4.25f, 6f);

    /// The point clamped into the area of the floor it was found on (unchanged if that floor has no area).
    public static Vector3 Clamp(Transform floor, Vector3 p)
    {
        TeleportArea a = floor ? floor.GetComponentInParent<TeleportArea>() : null;
        if (!a) return p;
        p.x = Mathf.Clamp(p.x, a.min.x, a.max.x);
        p.z = Mathf.Clamp(p.z, a.min.y, a.max.y);
        return p;
    }
}
