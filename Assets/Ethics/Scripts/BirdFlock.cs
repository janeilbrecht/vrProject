using UnityEngine;

/// <summary>A few birds circling high above, gliding with an occasional flap, and calling now and then.</summary>
public class BirdFlock : MonoBehaviour
{
    public Transform[] birds;
    public Transform[] leftWings, rightWings;
    public AudioSource call;
    public float minRadius = 15f, maxRadius = 45f, minHeight = 12f, maxHeight = 28f;

    float[] angle, speed, radius, height, phase;
    Vector3[] center;
    float nextCall;

    void Start()
    {
        int n = birds.Length;
        angle = new float[n]; speed = new float[n]; radius = new float[n]; height = new float[n]; phase = new float[n]; center = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            angle[i] = Random.Range(0f, 360f);
            radius[i] = Random.Range(minRadius, maxRadius);
            speed[i] = Random.Range(6f, 10f) / radius[i] * Mathf.Rad2Deg * (Random.value < 0.5f ? -1f : 1f);
            height[i] = Random.Range(minHeight, maxHeight);
            phase[i] = Random.value * 10f;
            center[i] = transform.position + new Vector3(Random.Range(-15f, 15f), 0f, Random.Range(-15f, 15f));
        }
        if (call) call.clip = SoundFactory.Gull();
        nextCall = Time.time + Random.Range(6f, 20f);
    }

    void Update()
    {
        for (int i = 0; i < birds.Length; i++)
        {
            angle[i] += speed[i] * Time.deltaTime;
            float a = angle[i] * Mathf.Deg2Rad;
            Vector3 p = center[i] + new Vector3(Mathf.Cos(a) * radius[i], height[i] + Mathf.Sin(Time.time * 0.3f + phase[i]) * 2f, Mathf.Sin(a) * radius[i]);
            Vector3 dir = p - birds[i].position;
            birds[i].position = p;
            if (dir.sqrMagnitude > 1e-6f)
                birds[i].rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, 0f, -Mathf.Sign(speed[i]) * 18f);   // bank into the turn
            // flap for a while, then glide
            float cycle = Mathf.Repeat(Time.time * 0.25f + phase[i], 1f);
            float flap = cycle < 0.35f ? Mathf.Sin(Time.time * 14f + phase[i]) * 35f : 6f;
            leftWings[i].localRotation = Quaternion.Euler(0f, 0f, flap);
            rightWings[i].localRotation = Quaternion.Euler(0f, 0f, -flap);
        }
        if (call && Time.time > nextCall)
        {
            Transform b = birds[Random.Range(0, birds.Length)];
            call.transform.position = b.position;
            call.pitch = Random.Range(0.85f, 1.2f);
            call.PlayOneShot(call.clip, 0.8f);
            nextCall = Time.time + Random.Range(18f, 45f);   // only now and then
        }
    }
}
