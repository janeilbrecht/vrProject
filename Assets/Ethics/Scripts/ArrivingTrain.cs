using System.Collections;
using UnityEngine;

/// <summary>
/// Trains for the station hub. With passThrough (default) trains just pass through the station;
/// otherwise they brake, stop at the platform, wait and leave again.
/// The transform pivot is the front of the train, and the train drives along -Z.
/// </summary>
public class ArrivingTrain : MonoBehaviour
{
    public enum Phase { Waiting, Arriving, Stopped, Departing }

    public static ArrivingTrain Instance { get; private set; }

    public bool passThrough = true;
    public float startZ = 230f;
    public float stopZ = -25f;
    public float exitZ = -280f;
    public float cruiseSpeed = 17f;     // m/s (~60 km/h)
    public float passSpeed = 22f;       // m/s when passing through (~80 km/h)
    public float braking = 1.4f;        // m/s²
    public float acceleration = 0.8f;   // m/s²
    public float firstWait = 5f;
    public float waitBetween = 15f;
    public float dwellTime = 14f;
    public float hornDistance = 150f;   // horn when this far from the player

    public AudioSource hornSource;
    public AudioSource rumbleSource;

    public Phase CurrentPhase { get; private set; } = Phase.Waiting;
    public float Speed { get; private set; }
    public float SecondsUntilArrival { get; private set; }

    void Awake()
    {
        Instance = this;
        if (hornSource) hornSource.clip = SoundFactory.Horn();
        if (rumbleSource)
        {
            rumbleSource.clip = SoundFactory.Rumble();
            rumbleSource.loop = true;
            rumbleSource.volume = 0f;
            rumbleSource.Play();
        }
    }

    IEnumerator Start()
    {
        float wait = firstWait;
        while (true)
        {
            CurrentPhase = Phase.Waiting;
            SetZ(startZ);
            Speed = 0f;
            for (float t = wait; t > 0f; t -= Time.deltaTime)
            {
                SecondsUntilArrival = t + EstimatedRunIn();
                yield return null;
            }

            CurrentPhase = Phase.Arriving;
            bool horned = false;
            if (passThrough)
            {
                Speed = passSpeed;
                while (Z > exitZ)
                {
                    SetZ(Z - Speed * Time.deltaTime);
                    SecondsUntilArrival = Mathf.Max(0f, Z) / Speed;
                    if (!horned && Z < hornDistance && hornSource) { hornSource.Play(); horned = true; }
                    yield return null;
                }
                wait = waitBetween;
                continue;
            }

            StationNPC.Threat = transform;
            StationNPC.ThreatActive = true;
            Speed = cruiseSpeed;
            while (Z > stopZ + 0.05f)
            {
                float dist = Z - stopZ;
                Speed = Mathf.Max(0.4f, Mathf.Min(cruiseSpeed, Mathf.Sqrt(2f * braking * dist)));
                SetZ(Z - Speed * Time.deltaTime);
                SecondsUntilArrival = dist / Mathf.Max(Speed, 0.5f);
                if (!horned && dist < hornDistance && hornSource) { hornSource.Play(); horned = true; }
                yield return null;
            }
            StationNPC.ThreatActive = false;
            SetZ(stopZ);
            Speed = 0f;
            SecondsUntilArrival = 0f;

            CurrentPhase = Phase.Stopped;
            yield return new WaitForSeconds(dwellTime);

            CurrentPhase = Phase.Departing;
            while (Z > exitZ)
            {
                Speed = Mathf.Min(cruiseSpeed, Speed + acceleration * Time.deltaTime);
                SetZ(Z - Speed * Time.deltaTime);
                yield return null;
            }
            wait = waitBetween;
        }
    }

    void Update()
    {
        if (rumbleSource)
        {
            float k = Mathf.Clamp01(Speed / cruiseSpeed);
            rumbleSource.volume = k * 0.8f;
            rumbleSource.pitch = 0.7f + 0.5f * k;
        }
    }

    float Z => transform.position.z;

    void SetZ(float z)
    {
        Vector3 p = transform.position;
        p.z = z;
        transform.position = p;
    }

    float EstimatedRunIn()
    {
        if (passThrough) return startZ / passSpeed;
        float dist = startZ - stopZ;
        float brakeDist = cruiseSpeed * cruiseSpeed / (2f * braking);
        return (dist - brakeDist) / cruiseSpeed + cruiseSpeed / braking;
    }
}
