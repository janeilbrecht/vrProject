using UnityEngine;

/// <summary>Switches a small indicator light on and off.</summary>
public class BlinkLight : MonoBehaviour
{
    public Renderer lamp;
    public float period = 0.8f;
    public float offset;

    void Update()
    {
        if (lamp) lamp.enabled = Mathf.Repeat(Time.time + offset, period) < period * 0.5f;
    }
}
