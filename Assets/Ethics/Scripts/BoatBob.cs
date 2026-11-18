using UnityEngine;

/// <summary>Gentle rocking of a boat on the water.</summary>
public class BoatBob : MonoBehaviour
{
    public float height = 0.04f, roll = 2.5f, pitch = 1.2f, speed = 0.7f;
    Vector3 basePos;
    Quaternion baseRot;
    float phase;

    void Start()
    {
        basePos = transform.localPosition;
        baseRot = transform.localRotation;
        phase = Random.value * 10f;
    }

    void Update()
    {
        float t = Time.time * speed + phase;
        transform.localPosition = basePos + Vector3.up * Mathf.Sin(t * 1.3f) * height;
        transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.9f) * pitch, 0f, Mathf.Sin(t) * roll);
    }
}
