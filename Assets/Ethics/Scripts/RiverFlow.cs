using UnityEngine;

/// <summary>Foam flecks drifting down the river towards the lake, plus the sound of running water.</summary>
public class RiverFlow : MonoBehaviour
{
    public Transform[] flecks;
    public float zStart, zEnd, halfWidth = 3.5f;
    public float speed = 1.6f;
    public AudioSource sound;

    void Start()
    {
        if (sound) { sound.clip = SoundFactory.Water(); sound.loop = true; sound.pitch = 1.6f; sound.volume = 0.7f; sound.Play(); }
    }

    void Update()
    {
        foreach (var f in flecks)
        {
            Vector3 p = f.localPosition;
            float centre = 1f - Mathf.Abs(p.x) / Mathf.Max(0.1f, halfWidth);   // faster in the middle of the river
            p.z -= speed * (0.5f + centre) * Time.deltaTime;
            p.x += Mathf.Sin(Time.time * 0.7f + p.z) * 0.05f * Time.deltaTime;
            if (p.z < zStart) { p.z = zEnd; p.x = Random.Range(-halfWidth, halfWidth); }
            f.localPosition = p;
        }
    }
}
