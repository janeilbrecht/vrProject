using UnityEngine;

/// <summary>
/// Simple person lying on the track. Wiggles a little until hit, then turns grey.
/// </summary>
public class PersonFigure : MonoBehaviour
{
    public Renderer[] renderers;
    public Transform wiggleRoot;
    public Color hitColor = new Color(0.3f, 0.3f, 0.3f);

    public bool IsHit { get; private set; }

    float phase;

    void Start()
    {
        phase = Random.value * 10f;
    }

    void Update()
    {
        if (IsHit || wiggleRoot == null) return;
        float a = Mathf.Sin(Time.time * 3f + phase) * 4f;
        wiggleRoot.localRotation = Quaternion.Euler(0f, 0f, a);
    }

    public void Hit()
    {
        if (IsHit) return;
        IsHit = true;
        // the screen fades to black at the moment of impact (see TrolleyLevel); the person is gone afterwards
        foreach (var r in renderers)
            if (r) r.enabled = false;
    }
}
