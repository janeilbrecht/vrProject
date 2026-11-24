using UnityEngine;

/// <summary>A seal lying on the rocks: breathes, lifts its head now and then and looks around.</summary>
public class SealIdle : MonoBehaviour
{
    public Transform head;
    float phase, nextLook, lookYaw, lookPitch;
    Quaternion headRest;
    Vector3 baseScale;

    void Start()
    {
        phase = Random.value * 10f;
        baseScale = transform.localScale;
        if (head) headRest = head.localRotation;
    }

    void Update()
    {
        float b = 1f + Mathf.Sin(Time.time * 1.3f + phase) * 0.025f;   // breathing
        transform.localScale = new Vector3(baseScale.x * b, baseScale.y * b, baseScale.z);
        if (!head) return;
        if (Time.time > nextLook)
        {
            nextLook = Time.time + Random.Range(2f, 6f);
            bool up = Random.value < 0.5f;
            lookPitch = up ? Random.Range(-35f, -15f) : 0f;
            lookYaw = up ? Random.Range(-40f, 40f) : 0f;
        }
        head.localRotation = Quaternion.Slerp(head.localRotation, headRest * Quaternion.Euler(lookPitch, lookYaw, 0f), 2f * Time.deltaTime);
    }
}
