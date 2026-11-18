using System.Collections.Generic;
using UnityEngine;

/// <summary>Something the station travellers walk around (posts, benches, booths). A circle on the ground.</summary>
public class NpcObstacle : MonoBehaviour
{
    public float radius = 0.5f;
    public static readonly List<NpcObstacle> All = new List<NpcObstacle>();

    void OnEnable() => All.Add(this);
    void OnDisable() => All.Remove(this);

    /// Pushes a point out of every obstacle (plus a margin for the body).
    public static Vector3 PushOut(Vector3 p, float margin = 0.35f)
    {
        foreach (var o in All)
        {
            Vector3 c = o.transform.position;
            Vector3 d = new Vector3(p.x - c.x, 0f, p.z - c.z);
            float r = o.radius + margin;
            if (d.sqrMagnitude >= r * r) continue;
            if (d.sqrMagnitude < 1e-4f) d = Vector3.right;
            Vector3 q = c + d.normalized * r;
            p.x = q.x; p.z = q.z;
        }
        return p;
    }

    public static bool Blocked(Vector3 p, float margin = 0.6f)
    {
        foreach (var o in All)
        {
            Vector3 c = o.transform.position;
            float r = o.radius + margin;
            if ((new Vector3(p.x - c.x, 0f, p.z - c.z)).sqrMagnitude < r * r) return true;
        }
        return false;
    }
}
