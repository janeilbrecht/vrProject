using TMPro;
using UnityEngine;

/// <summary>Live speed display in the driver's cab.</summary>
public class Speedometer : MonoBehaviour
{
    public TrolleyTrain train;
    public TMP_Text text;
    Vector3 last;
    float shown;

    void Start() { if (train) last = train.transform.position; }

    void Update()
    {
        if (!train || !text || Time.deltaTime <= 0f) return;
        float v = (train.transform.position - last).magnitude / Time.deltaTime;
        last = train.transform.position;
        shown = Mathf.Lerp(shown, v, 4f * Time.deltaTime);
        text.text = $"<size=140%>{shown * 3.6f:F0}</size> km/h";
    }
}
