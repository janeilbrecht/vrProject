using System.Collections;
using UnityEngine;

/// <summary>Max Fishing (sea): a big ferry passing far away, back and forth, now and then sounding its horn.</summary>
public class ShipPass : MonoBehaviour
{
    public Vector3 from = new Vector3(-700f, 0f, 420f), to = new Vector3(700f, 0f, 420f);
    public float speed = 7f;                 // m/s (about 14 knots)
    public Vector2 pause = new Vector2(15f, 40f);
    public float startAt = 0.35f;            // where on the route it is when the scene starts (0..1)
    public float bob = 0.15f;

    AudioSource horn;

    void Start()
    {
        horn = gameObject.AddComponent<AudioSource>();
        horn.clip = SoundFactory.Horn();
        horn.spatialBlend = 1f; horn.minDistance = 120f; horn.maxDistance = 1500f; horn.pitch = 0.45f; horn.volume = 0.8f;
        horn.rolloffMode = AudioRolloffMode.Linear; horn.playOnAwake = false;
        StartCoroutine(Loop());
    }

    IEnumerator Loop()
    {
        Vector3 a = from, b = to;
        float t = startAt;
        while (true)
        {
            float len = Vector3.Distance(a, b);
            Quaternion dir = Quaternion.LookRotation(b - a);
            float nextHorn = Time.time + Random.Range(20f, 60f);
            for (; t < 1f; t += speed * Time.deltaTime / len)
            {
                transform.position = Vector3.Lerp(a, b, t) + Vector3.up * Mathf.Sin(Time.time * 0.4f) * bob;
                transform.rotation = dir * Quaternion.Euler(Mathf.Sin(Time.time * 0.3f) * 0.6f, 0f, Mathf.Sin(Time.time * 0.37f) * 0.8f);
                if (Time.time > nextHorn) { horn.Play(); nextHorn = Time.time + Random.Range(60f, 120f); }
                yield return null;
            }
            yield return new WaitForSeconds(Random.Range(pause.x, pause.y));
            Vector3 x = a; a = b; b = x;   // and back again
            t = 0f;
        }
    }
}
