using UnityEngine;

/// <summary>A swirl on the water where fish gather: a few rippling rings and little bubbles.</summary>
public class FishingSpot : MonoBehaviour
{
    public float radius = 1.4f;
    public LineRenderer[] rings;
    public Transform[] bubbles;
    public float speed = 1f;
    [Header("Max Fishing: easier to see on the new water")]
    public Color ringColor = Color.white;
    public float ringHeight = 0.03f;     // above the waves
    public float ringAlpha = 0.75f;
    public float bubbleLift = 0f;        // bubbles come up to the surface
    public Transform[] sparkles;         // little glints twinkling on the surface
    public float sparkleSize = 0.07f;

    float[] sparkPhase;

    float[] phase;

    void Start()
    {
        phase = new float[bubbles.Length];
        for (int i = 0; i < phase.Length; i++) phase[i] = Random.value;
        if (sparkles != null)
        {
            sparkPhase = new float[sparkles.Length];
            for (int i = 0; i < sparkPhase.Length; i++) { sparkPhase[i] = Random.value; PlaceSparkle(i); }
        }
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
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * rad * wob, ringHeight, Mathf.Sin(a) * rad * wob));
            }
            Color c = ringColor; c.a = ringAlpha * Mathf.Sin(k * Mathf.PI);
            lr.startColor = c; lr.endColor = c;
        }
        for (int i = 0; i < bubbles.Length; i++)
        {
            float k = Mathf.Repeat(Time.time * 0.8f + phase[i], 1f);
            float a = phase[i] * 20f + Mathf.Floor(Time.time * 0.8f + phase[i]) * 2.3f;
            bubbles[i].localPosition = new Vector3(Mathf.Cos(a) * radius * 0.5f * phase[i], -0.15f + k * 0.2f + bubbleLift, Mathf.Sin(a) * radius * 0.5f * phase[i]);
            bubbles[i].localScale = Vector3.one * 0.06f * Mathf.Sin(k * Mathf.PI);
        }
        if (sparkles == null) return;
        for (int i = 0; i < sparkles.Length; i++)
        {
            // each glint flashes up briefly, then appears somewhere else in the swirl
            float before = sparkPhase[i];
            sparkPhase[i] += Time.deltaTime * 1.4f;
            if (Mathf.Floor(sparkPhase[i]) != Mathf.Floor(before)) PlaceSparkle(i);
            float k = Mathf.Repeat(sparkPhase[i], 1f);
            float flash = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(k * Mathf.PI)), 6f);
            sparkles[i].localScale = new Vector3(sparkleSize * flash, sparkleSize * flash * 0.25f, sparkleSize * flash);
            sparkles[i].localRotation = Quaternion.Euler(0f, t * 90f + i * 40f, 0f);
        }
    }

    void PlaceSparkle(int i)
    {
        float a = Random.value * Mathf.PI * 2f, r = Mathf.Sqrt(Random.value) * radius * 0.9f;
        sparkles[i].localPosition = new Vector3(Mathf.Cos(a) * r, ringHeight + 0.02f, Mathf.Sin(a) * r);
    }
}
