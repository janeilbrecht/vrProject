using UnityEngine;

/// <summary>Makes the lever stand out: glowing, pulsing knob, a bobbing arrow and a ring on the ground – until it is used or locked.</summary>
public class LeverHighlight : MonoBehaviour
{
    public LeverInteractable lever;
    public Transform arrow;
    public LineRenderer ring;
    public Color glow = new Color(1f, 0.25f, 0.1f);

    Material knob;
    Vector3 arrowBase;

    void Start()
    {
        knob = lever.handleRenderer.material;
        knob.EnableKeyword("_EMISSION");
        if (arrow) arrowBase = arrow.localPosition;
    }

    void Update()
    {
        bool active = !lever.Locked;                  // stays usable (and visible) until it locks
        bool firstTime = active && lever.Switches == 0;   // the arrow only until you have used it once
        float k = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
        knob.SetColor("_EmissionColor", active ? glow * (firstTime ? 0.4f + 1.4f * k : 0.5f) : Color.black);
        if (arrow)
        {
            arrow.gameObject.SetActive(firstTime);
            arrow.localPosition = arrowBase + Vector3.up * 0.08f * Mathf.Sin(Time.time * 4f);
            arrow.Rotate(0f, 90f * Time.deltaTime, 0f, Space.Self);
        }
        if (ring)
        {
            ring.enabled = firstTime;
            Color c = new Color(1f, 0.8f, 0.2f, 0.4f + 0.5f * k);
            ring.startColor = c; ring.endColor = c;
        }
    }
}
