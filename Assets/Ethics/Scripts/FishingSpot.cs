using UnityEngine;

/// <summary>A swirl on the water where fish gather: a few rippling rings and little bubbles.</summary>
public class FishingSpot : MonoBehaviour
{
    public float radius = 1.4f;
    public LineRenderer[] rings;
    public Transform[] bubbles;
    public float speed = 1f;

    float[] phase;

    void Start()
    {
        phase = new float[bubbles.Length];
        for (int i = 0; i < phase.Length; i++) phase[i] = Random.value;
    }

    void Update()
    {
        float t = Time.time * speed;
        for (int r = 0; r < rings.Length; r++)
        {
            LineRenderer lr = rings[r];
            float k = Mathf.Repeat(t * 0.35f + r / (float)rings.Length, 1f);   // rings grow outwards and fade
            float rad = Mathf.Lerp(0.15f, radius, k);
            int n = lr.positionCount;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f + t * 1.5f;
                float wob = 1f + 0.12f * Mathf.Sin(a * 3f + t * 2f + r);
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rad * wob, 0.03f, Mathf.Sin(a) * rad * wob));
            }
            Color c = new Color(1f, 1f, 1f, 0.75f * Mathf.Sin(k * Mathf.PI));
            lr.startColor = c; lr.endColor = c;
        }
        for (int i = 0; i < bubbles.Length; i++)
        {
            float k = Mathf.Repeat(Time.time * 0.8f + phase[i], 1f);
            float a = phase[i] * 20f + Mathf.Floor(Time.time * 0.8f + phase[i]) * 2.3f;
            bubbles[i].localPosition = new Vector3(Mathf.Cos(a) * radius * 0.5f * phase[i], -0.15f + k * 0.2f, Mathf.Sin(a) * radius * 0.5f * phase[i]);
            bubbles[i].localScale = Vector3.one * 0.06f * Mathf.Sin(k * Mathf.PI);
        }
    }
}
