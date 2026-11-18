using UnityEngine;

/// <summary>
/// The game tiles on the chalkboard only react when you stand in front of the board
/// (and never in the first moment after loading, while you might already be looking at them).
/// </summary>
public class ProximityColliders : MonoBehaviour
{
    public Collider[] colliders;
    public GameObject farHint;        // "come closer" text, hidden once you are close
    public float distance = 5.5f;
    public float startDelay = 1.5f;

    Transform cam;
    bool on = true;

    void Start() => Set(false);

    void Update()
    {
        if (!cam) { if (Camera.main) cam = Camera.main.transform; else return; }
        Vector3 d = cam.position - transform.position; d.y = 0f;
        bool near = Time.timeSinceLevelLoad > startDelay && d.magnitude < distance;
        if (near != on) Set(near);
    }

    void Set(bool v)
    {
        on = v;
        foreach (var c in colliders) if (c) c.enabled = v;
        if (farHint) farHint.SetActive(!v);
    }
}
