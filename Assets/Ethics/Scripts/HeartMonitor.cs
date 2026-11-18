using UnityEngine;
using TMPro;

/// <summary>Bedside monitor: a scrolling ECG trace, the heart rate and a beep on every beat.</summary>
public class HeartMonitor : MonoBehaviour
{
    public enum State { Normal, Critical, Stable }
    public LineRenderer trace;
    public TMP_Text bpmText;
    public TMP_Text spo2Text;
    public AudioSource beep;
    public float width = 0.36f, height = 0.11f;
    public State state = State.Normal;
    public float normalBpm = 76f;

    const int N = 90;
    readonly float[] samples = new float[N];
    float phase, bpm, writeAcc;
    int head;
    static AudioClip beepClip;
    Color color = new Color(0.3f, 1f, 0.45f);

    void Start()
    {
        trace.positionCount = N;
        trace.useWorldSpace = false;
        bpm = normalBpm;
        if (beep) { beep.clip = BeepClip(); beep.playOnAwake = false; }
        SetState(state);
    }

    public void SetState(State s)
    {
        state = s;
        color = s == State.Critical ? new Color(1f, 0.25f, 0.2f) : new Color(0.3f, 1f, 0.45f);
        trace.startColor = trace.endColor = color;
        if (bpmText) bpmText.color = color;
    }

    void Update()
    {
        float target = state == State.Critical ? 142f : state == State.Stable ? 82f : normalBpm;
        bpm = Mathf.MoveTowards(bpm, target, 20f * Time.deltaTime);
        float before = phase;
        phase += Time.deltaTime * bpm / 60f;
        if (Mathf.Floor(phase) > Mathf.Floor(before) && beep) { beep.pitch = state == State.Critical ? 1.25f : 1f; beep.Play(); }

        // write new samples at a fixed sweep speed
        writeAcc += Time.deltaTime * 45f;
        while (writeAcc >= 1f)
        {
            writeAcc -= 1f;
            samples[head] = Ecg(Mathf.Repeat(phase, 1f)) + (state == State.Critical ? Random.Range(-0.05f, 0.05f) : 0f);
            head = (head + 1) % N;
        }
        for (int i = 0; i < N; i++)
        {
            float v = samples[(head + i) % N];
            trace.SetPosition(i, new Vector3(-width / 2f + width * i / (N - 1), v * height, 0f));
        }
        if (bpmText) bpmText.text = Mathf.RoundToInt(bpm).ToString();
        if (spo2Text) spo2Text.text = "SpO<sub>2</sub> " + (state == State.Critical ? 84 + Mathf.RoundToInt(Mathf.PingPong(Time.time, 3f)) : 96) + "%";
    }

    // simple PQRST shape over one beat (0..1)
    static float Ecg(float t)
    {
        float p = Gauss(t, 0.12f, 0.025f) * 0.12f;
        float q = -Gauss(t, 0.22f, 0.008f) * 0.12f;
        float r = Gauss(t, 0.245f, 0.01f) * 1.0f;
        float s = -Gauss(t, 0.27f, 0.01f) * 0.25f;
        float tw = Gauss(t, 0.45f, 0.04f) * 0.22f;
        return p + q + r + s + tw - 0.2f;
    }

    static float Gauss(float x, float mu, float sigma) => Mathf.Exp(-(x - mu) * (x - mu) / (2f * sigma * sigma));

    static AudioClip BeepClip()
    {
        if (beepClip) return beepClip;
        const int rate = 22050;
        int n = rate / 12;
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float env = Mathf.Min(1f, i / 200f) * Mathf.Min(1f, (n - i) / 400f);
            d[i] = Mathf.Sin(2f * Mathf.PI * 1050f * t) * 0.25f * env;
        }
        beepClip = AudioClip.Create("MonitorBeep", n, 1, rate, false);
        beepClip.SetData(d, 0);
        return beepClip;
    }
}
