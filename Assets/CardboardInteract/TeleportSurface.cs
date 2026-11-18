using UnityEngine;

public class TeleportSurface : Interactive
{
    public new void Interact()
    {
        RaycastHit hit = CameraInteract.GetLatestHit();
        Vector3 point = hit.point, normal = hit.normal;
        // use the point shown by the floor ring (frozen when the head tilt started), if there is one
        TeleportMarker m = TeleportMarker.Instance;
        if (m && m.HasTarget) { point = m.Target; normal = m.Normal; m.Clear(); }
        CameraInteract.GetPlayerTransform().position = point + normal * CameraInteract.GetPlayerHeight();
    }
}
