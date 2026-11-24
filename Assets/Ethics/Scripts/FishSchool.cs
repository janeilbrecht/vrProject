using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// All fish in the lake. Every visible fish is one fish of the shared stock.
/// Fish circle around the boats at different depths; the builder places a pool of inactive fish under this object.
/// </summary>
public class FishSchool : MonoBehaviour
{
    public Vector3 center = new Vector3(0f, 0f, 4f);
    public float minRadius = 2.5f, maxRadius = 11f;
    public float minDepth = 0.6f, maxDepth = 2.6f;
    public Transform[] hotspots;           // most fish gather around these (the swirls)

    class Fish
    {
        public Transform t;
        public Vector3 center;
        public Vector3 target;   // the fish swim over to a swirl that moved (Max Fishing)
        public float angle, radius, depth, speed, wiggle, phase;
        public float appear;   // 0..1 fade-in from the deep
    }

    readonly List<Fish> swimming = new List<Fish>();
    readonly Queue<Transform> pool = new Queue<Transform>();

    public int Count => swimming.Count;

    void Awake()
    {
        foreach (Transform child in transform)
        {
            child.gameObject.SetActive(false);
            pool.Enqueue(child);
        }
    }

    /// Adds n fish; if fromDeep they rise up from the bottom.
    public void Spawn(int n, bool fromDeep)
    {
        for (int i = 0; i < n && pool.Count > 0; i++)
        {
            Transform t = pool.Dequeue();
            t.SetParent(transform, false);
            t.gameObject.SetActive(true);
            bool atSpot = hotspots != null && hotspots.Length > 0 && Random.value < 0.6f;
            var f = new Fish
            {
                t = t,
                center = atSpot ? hotspots[Random.Range(0, hotspots.Length)].position : this.center,
                angle = Random.Range(0f, 360f),
                radius = atSpot ? Random.Range(0.5f, 2f) : Random.Range(minRadius, maxRadius),
                depth = atSpot ? Random.Range(minDepth, 1.6f) : Random.Range(minDepth, maxDepth),
                speed = Random.Range(8f, 22f) * (Random.value < 0.5f ? -1f : 1f),
                wiggle = Random.Range(7f, 11f),
                phase = Random.value * 10f,
                appear = fromDeep ? 0f : 1f,
            };
            f.target = f.center;
            swimming.Add(f);
            Place(f, 0f);
        }
    }

    /// Puts a caught fish back into the pool (free mode: the lake never runs out).
    public void Return(Transform t)
    {
        t.SetParent(transform, false);
        t.localScale = Vector3.one;
        t.gameObject.SetActive(false);
        pool.Enqueue(t);
    }

    /// Takes the fish closest to a point out of the lake (for the catch animation).
    public Transform Take(Vector3 near)
    {
        if (swimming.Count == 0) return null;
        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < swimming.Count; i++)
        {
            float d = (swimming[i].t.position - near).sqrMagnitude;
            if (d < bestD) { bestD = d; best = i; }
        }
        Transform t = swimming[best].t;
        swimming.RemoveAt(best);
        return t;
    }

    void Update()
    {
        foreach (var f in swimming) Place(f, Time.deltaTime);
    }

    /// Max Fishing: a swirl moved somewhere else; the fish that gathered there follow it.
    public void MoveHotspot(Vector3 from, Vector3 to)
    {
        foreach (var f in swimming)
        {
            Vector3 d = f.target - from; d.y = 0f;
            if (d.sqrMagnitude < 0.25f) f.target = new Vector3(to.x, f.target.y, to.z);
        }
    }

    void Place(Fish f, float dt)
    {
        f.center = Vector3.MoveTowards(f.center, f.target, 1.8f * dt);
        f.angle += f.speed / Mathf.Max(1f, f.radius) * dt * 3f;
        f.appear = Mathf.MoveTowards(f.appear, 1f, dt * 0.4f);
        float a = f.angle * Mathf.Deg2Rad;
        float depth = Mathf.Lerp(3.6f, f.depth, Mathf.SmoothStep(0f, 1f, f.appear)) + Mathf.Sin(Time.time * 0.5f + f.phase) * 0.15f;
        Vector3 pos = new Vector3(f.center.x, 0f, f.center.z) + new Vector3(Mathf.Cos(a) * f.radius, -depth, Mathf.Sin(a) * f.radius);
        Vector3 tangent = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * Mathf.Sign(f.speed);
        f.t.position = pos;
        f.t.rotation = Quaternion.LookRotation(tangent) * Quaternion.Euler(0f, Mathf.Sin(Time.time * f.wiggle + f.phase) * 12f, 0f);
    }
}
