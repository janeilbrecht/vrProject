using System.Collections;
using UnityEngine;

/// <summary>
/// Fishing 2: animals that now and then jump out of the water somewhere in an area – orcas far out at sea,
/// salmon leaping upstream in the river. Each animal's forward (+Z) is its nose.
/// </summary>
public class AnimalJumps : MonoBehaviour
{
    public Transform[] animals;
    public Vector3 center;                   // area: around this point ...
    public float minDistance = 40f, maxDistance = 70f;
    public float minAngle = -60f, maxAngle = 60f;   // ... in these directions (degrees around Y, 0 = +Z)
    public Vector2 height = new Vector2(1.5f, 3f);
    public Vector2 length = new Vector2(4f, 7f);
    public Vector2 duration = new Vector2(1.4f, 1.9f);
    public Vector2 pause = new Vector2(6f, 14f);
    public bool fixedDirection;              // river: always jump this way (upstream)
    public float directionYaw;
    public float startDelay = 4f;
    public float splashVolume = 1f;
    public bool pairs;                       // orcas: sometimes two jump together
    public bool box;                         // river: anywhere in a box around the centre instead of a ring
    public Vector3 boxSize = new Vector3(60f, 0f, 30f);

    AudioSource splash;

    void Start()
    {
        splash = gameObject.AddComponent<AudioSource>();
        splash.spatialBlend = 1f; splash.minDistance = 15f; splash.maxDistance = 400f; splash.playOnAwake = false;
        splash.clip = SoundFactory.Splash();
        foreach (var a in animals) if (a) a.gameObject.SetActive(false);
        if (animals.Length > 0) StartCoroutine(Loop());
    }

    IEnumerator Loop()
    {
        yield return new WaitForSeconds(startDelay);
        int k = 0;
        while (true)
        {
            Transform a = animals[k++ % animals.Length];
            float ang = Random.Range(minAngle, maxAngle), d = Random.Range(minDistance, maxDistance);
            Vector3 start = box ? center + new Vector3((Random.value - 0.5f) * boxSize.x, 0f, (Random.value - 0.5f) * boxSize.z)
                                : center + Quaternion.Euler(0f, ang, 0f) * Vector3.forward * d;
            start.y = 0f;
            float yaw = fixedDirection ? directionYaw + Random.Range(-15f, 15f) : Random.Range(0f, 360f);
            StartCoroutine(Jump(a, start, yaw));
            if (pairs && animals.Length > 1 && Random.value < 0.4f)
            {
                yield return new WaitForSeconds(0.5f);
                Transform b = animals[k++ % animals.Length];
                StartCoroutine(Jump(b, start + Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward * 4f, yaw));
            }
            yield return new WaitForSeconds(Random.Range(pause.x, pause.y));
        }
    }

    IEnumerator Jump(Transform f, Vector3 start, float yaw)
    {
        if (f.gameObject.activeSelf) yield break;
        f.gameObject.SetActive(true);
        Renderer[] parts = f.GetComponentsInChildren<Renderer>();
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        float len = Random.Range(length.x, length.y), h = Random.Range(height.x, height.y), dur = Random.Range(duration.x, duration.y);
        // the arc starts and ends deep enough that the whole animal is under water before it appears / disappears
        bool splashedIn = false, splashedOut = false;
        for (float t = -0.4f; t < 2.5f; t += Time.deltaTime / dur)
        {
            f.position = start + dir * len * t + Vector3.up * (Mathf.Sin(Mathf.Clamp(t, -0.5f, 1.5f) * Mathf.PI) * h - 0.15f * h - Mathf.Max(0f, t - 1.5f) * h);
            f.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(Mathf.Clamp(Mathf.LerpUnclamped(-50f, 60f, t), -60f, 75f), 0f, Mathf.Sin(t * 6f) * 8f);
            if (!splashedIn && t > 0.05f) { splashedIn = true; Play(start + dir * len * 0.05f); }
            if (!splashedOut && t > 0.95f) { splashedOut = true; Play(start + dir * len * 0.95f); }
            if (t > 1f && Top(parts) < -0.3f) break;   // fully under water again
            yield return null;
        }
        f.gameObject.SetActive(false);
    }

    static float Top(Renderer[] parts)
    {
        float top = float.MinValue;
        foreach (var r in parts) if (r) top = Mathf.Max(top, r.bounds.max.y);
        return top;
    }

    void Play(Vector3 at)
    {
        splash.transform.position = at;
        splash.pitch = Random.Range(0.55f, 0.8f) * (splashVolume < 1f ? 1.5f : 1f);
        splash.PlayOneShot(splash.clip, splashVolume);
    }
}
