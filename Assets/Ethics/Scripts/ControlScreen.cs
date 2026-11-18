using TMPro;
using UnityEngine;

/// <summary>
/// Control-room monitor: a schematic of the junction with red dots for people and a blinking marker
/// for the runaway train. Positions come from the (invisible) simulation in the scene.
/// The screen's local X runs along the track (left = where the train comes from), local Y across it.
/// </summary>
public class ControlScreen : MonoBehaviour
{
    public TrolleyTrain train;
    public LeverInteractable lever;
    public PersonFigure[] people;
    public Transform trainMarker;
    public Renderer trainMarkerRenderer;
    public Renderer[] personMarkers;
    public Renderer[] mainLine, sideLine;   // line segments of the two branches after the junction
    public TMP_Text statusText;

    public float zStart = 420f, zEnd = -80f;   // world z mapped to the screen's left/right edge
    public float xRange = 4f;                  // world x mapped to +/- halfHeight
    public float halfWidth = 1.45f, halfHeight = 0.55f;

    static readonly Color Active = new Color(0.2f, 1f, 0.3f);
    static readonly Color Inactive = new Color(0.25f, 0.3f, 0.3f);
    static readonly Color Dead = new Color(0.25f, 0.05f, 0.05f);

    public Vector3 Map(Vector3 world)
    {
        float u = Mathf.Lerp(-halfWidth, halfWidth, Mathf.InverseLerp(zStart, zEnd, world.z));
        float v = Mathf.Clamp(world.x / xRange, -1f, 1f) * halfHeight;
        return new Vector3(u, v, -0.02f);
    }

    void Update()
    {
        if (train && trainMarker)
        {
            trainMarker.localPosition = Map(train.transform.position) + new Vector3(0, 0, -0.01f);
            if (trainMarkerRenderer) trainMarkerRenderer.enabled = Mathf.Repeat(Time.time, 0.6f) < 0.4f;
        }

        bool side = lever && lever.IsPulled;
        if (mainLine != null) foreach (var r in mainLine) r.material.color = side ? Inactive : Active;
        if (sideLine != null) foreach (var r in sideLine) r.material.color = side ? Active : Inactive;

        for (int i = 0; i < personMarkers.Length && i < people.Length; i++)
            if (people[i].IsHit) personMarkers[i].material.color = Dead;
            else personMarkers[i].material.color = Mathf.Repeat(Time.time + i * 0.2f, 1f) < 0.7f ? Color.red : new Color(0.5f, 0f, 0f);

        if (statusText && train)
        {
            if (!train.Running && !train.PastJunction) statusText.text = "<color=#ff4040>BRAKE FAILURE</color>   Train 42";
            else if (train.Running && !train.PastJunction)
                statusText.text = $"<color=#ff4040>BRAKE FAILURE</color>   {train.DistanceToJunction:F0} m to junction 7   " +
                                  (lever.Locked ? "<color=#ffcc00>SWITCH LOCKED</color>" : side ? "Switch: SIDE TRACK" : "Switch: MAIN TRACK");
            else statusText.text = side ? "Train on SIDE TRACK" : "Train on MAIN TRACK";
        }
    }
}
