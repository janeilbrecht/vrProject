using UnityEngine;

/// <summary>Max Fishing (river): a small crab on the river bed, scuttling sideways now and then, legs moving.</summary>
public class CrabWalk : MonoBehaviour
{
    public Transform[] legs;
    public Transform[] claws;
    public float range = 1.2f;       // how far it wanders sideways from its start
    public float speed = 0.25f;

    Vector3 home;
    float target, pos, wait, phase;
    Quaternion[] legRest, clawRest;

    void Start()
    {
        home = transform.localPosition;
        phase = Random.value * 10f;
        wait = Random.Range(0f, 3f);
        legRest = new Quaternion[legs.Length];
        for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;
        clawRest = new Quaternion[claws.Length];
        for (int i = 0; i < claws.Length; i++) clawRest[i] = claws[i].localRotation;
    }

    void Update()
    {
        bool moving = false;
        if (wait > 0f) wait -= Time.deltaTime;
        else
        {
            pos = Mathf.MoveTowards(pos, target, speed * Time.deltaTime);
            moving = Mathf.Abs(pos - target) > 0.001f;
            if (!moving) { target = Random.Range(-range, range); wait = Random.Range(1.5f, 5f); }
        }
        transform.localPosition = home + transform.localRotation * Vector3.right * pos;   // crabs walk sideways
        float t = Time.time * 14f + phase;
        for (int i = 0; i < legs.Length; i++)
            legs[i].localRotation = legRest[i] * Quaternion.Euler(0f, moving ? Mathf.Sin(t + i * 1.7f) * 20f : 0f, moving ? Mathf.Cos(t + i * 1.7f) * 10f : 0f);
        for (int i = 0; i < claws.Length; i++)   // claws open and close a little
            claws[i].localRotation = clawRest[i] * Quaternion.Euler(Mathf.Sin(Time.time * 2f + phase + i) * 12f, 0f, 0f);
    }
}
