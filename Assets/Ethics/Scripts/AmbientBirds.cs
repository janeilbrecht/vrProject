using System.Collections;
using UnityEngine;

/// <summary>
/// Birdsong now and then instead of a constant loop: a random short song from a random direction every
/// minPause..maxPause seconds. "busy" makes it sing more often (e.g. a healthy lake), Silence() stops it.
/// </summary>
public class AmbientBirds : MonoBehaviour
{
    public float minPause = 9f, maxPause = 26f, distance = 25f, volume = 0.5f;
    public bool busy;
    public bool gulls;   // at sea: gulls instead of songbirds
    bool silent;
    AudioSource[] sources;

    void Start()
    {
        sources = new AudioSource[3];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = new GameObject("Bird voice " + i).AddComponent<AudioSource>();
            sources[i].transform.SetParent(transform, false);
            sources[i].spatialBlend = 0.8f; sources[i].minDistance = 10f; sources[i].maxDistance = 80f; sources[i].playOnAwake = false;
        }
        StartCoroutine(Sing());
    }

    public void Silence() => silent = true;

    IEnumerator Sing()
    {
        yield return new WaitForSeconds(Random.Range(2f, 6f));
        int i = 0;
        while (true)
        {
            if (!silent)
            {
                AudioSource s = sources[i++ % sources.Length];
                Vector3 c = Camera.main ? Camera.main.transform.position : transform.position;
                s.transform.position = c + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, Random.Range(3f, 8f), distance * Random.Range(0.6f, 1.2f));
                s.pitch = Random.Range(0.9f, 1.12f);
                s.PlayOneShot(gulls ? SoundFactory.Gull() : SoundFactory.BirdPhrase(Random.Range(0, 8)), volume * Random.Range(0.6f, 1f));
                if (busy && Random.value < 0.5f)   // sometimes a second bird answers
                {
                    yield return new WaitForSeconds(Random.Range(0.8f, 2.5f));
                    AudioSource s2 = sources[i++ % sources.Length];
                    s2.transform.position = c + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * new Vector3(0f, 5f, distance);
                    s2.PlayOneShot(gulls ? SoundFactory.Gull() : SoundFactory.BirdPhrase(Random.Range(0, 8)), volume * 0.7f);
                }
            }
            float k = busy ? 0.35f : 1f;
            yield return new WaitForSeconds(Random.Range(minPause * k, maxPause * k));
        }
    }
}
