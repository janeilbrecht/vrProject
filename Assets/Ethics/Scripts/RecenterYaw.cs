using System.Collections;
using UnityEngine;

/// <summary>
/// Head tracking keeps the phone's heading between scenes, so after a scene change you could be looking
/// anywhere. Shortly after loading (still behind the fade), this turns the player so that
/// the current view direction becomes the scene's "forward".
/// </summary>
public class RecenterYaw : MonoBehaviour
{
    public Transform head;

    IEnumerator Start()
    {
        if (head == null) yield break;
        yield return null;
        while (Time.timeSinceLevelLoad < 0.25f) yield return null;
        Recenter();
    }

    public void Recenter()
    {
        Vector3 f = transform.InverseTransformDirection(head.forward);
        f.y = 0f;
        if (f.sqrMagnitude < 0.01f) return;
        float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
        transform.localRotation = transform.localRotation * Quaternion.Euler(0f, -yaw, 0f);
    }
}
