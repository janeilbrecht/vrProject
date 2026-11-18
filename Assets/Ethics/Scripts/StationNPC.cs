using UnityEngine;

/// <summary>
/// A traveller on a platform: walks between random spots, sometimes stands still,
/// and jumps back from the edge when the train comes in.
/// Works with an Animator (parameters "Speed" float and "Scared" trigger) or, without one,
/// with a simple procedural walk on a placeholder figure.
/// </summary>
public class StationNPC : MonoBehaviour
{
    public float xMin, xMax, zMin, zMax;   // walkable area of this platform
    public float edgeX = 3.5f;             // x of the platform edge next to the arrival track
    public bool besideArrivalTrack;        // only these people get scared
    public float walkSpeed = 1.3f;
    public Animator animator;
    public Transform placeholderBody;      // used when there is no Animator

    enum State { Walking, Idle, Scared }
    State state = State.Idle;
    Vector3 target;
    float timer;
    float scaredTime;
    bool reactedThisArrival;
    Vector3 basePos;

    static readonly int SpeedId = Animator.StringToHash("Speed");
    static readonly int FearId = Animator.StringToHash("Fear");
    static readonly Vector3 PlayerSpot = Vector3.zero;

    /// The train people react to (set by ArrivingTrain or TrolleyLevel) and whether it is coming in right now.
    public static Transform Threat;
    public static bool ThreatActive;

    void Start()
    {
        walkSpeed *= Random.Range(0.85f, 1.15f);
        timer = Random.Range(0f, 3f);
        if (placeholderBody) basePos = placeholderBody.localPosition;
    }

    void Update()
    {
        if (!ThreatActive) reactedThisArrival = false;

        if (state != State.Scared && !reactedThisArrival && besideArrivalTrack && ThreatActive && Threat != null &&
            Mathf.Abs(Threat.position.z - transform.position.z) < 70f + Random.value * 30f)
        {
            StartScared(Threat.position);
        }

        switch (state)
        {
            case State.Idle:
                SetSpeed(0f);
                timer -= Time.deltaTime;
                if (timer <= 0f) PickTarget();
                break;

            case State.Walking:
                Vector3 to = target - transform.position;
                to.y = 0f;
                if (to.magnitude < 0.2f)
                {
                    state = State.Idle;
                    timer = Random.Range(1.5f, 6f);
                    break;
                }
                Vector3 dir = to.normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 5f * Time.deltaTime);
                Move(transform.forward * walkSpeed * Time.deltaTime);
                SetSpeed(walkSpeed);
                break;

            case State.Scared:
                // stand still and stay terrified while the runaway train is around
                scaredTime += Time.deltaTime;
                SetSpeed(0f, true);
                if (Threat != null)
                {
                    Vector3 look = Threat.position - transform.position;
                    look.y = 0f;
                    if (look.sqrMagnitude > 1f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 3f * Time.deltaTime);
                }
                if (!ThreatActive && scaredTime > 3f)
                {
                    state = State.Idle;
                    timer = Random.Range(2f, 5f);
                    if (animator && animator.runtimeAnimatorController) animator.SetBool(FearId, false);
                }
                break;
        }

        AnimatePlaceholder();
    }

    void PickTarget()
    {
        for (int i = 0; i < 10; i++)
        {
            Vector3 p = new Vector3(Random.Range(xMin, xMax), transform.position.y, Random.Range(zMin, zMax));
            Vector3 flat = p; flat.y = 0f;
            if ((flat - PlayerSpot).magnitude < 2.5f) continue;   // don't walk into the player
            if (NpcObstacle.Blocked(p)) continue;                 // not into benches, posts, booths
            target = p;
            state = State.Walking;
            return;
        }
        timer = 1f;
    }

    void Move(Vector3 delta)
    {
        Vector3 p = transform.position + delta;
        p.x = Mathf.Clamp(p.x, xMin, xMax);
        p.z = Mathf.Clamp(p.z, zMin, zMax);
        // keep a little distance from the player
        Vector3 flat = new Vector3(p.x, 0f, p.z);
        if (flat.magnitude < 1.2f) p += flat.normalized * (1.2f - flat.magnitude);
        p = NpcObstacle.PushOut(p);   // slide around posts and benches instead of walking through them
        transform.position = p;
    }

    void StartScared(Vector3 trainPos)
    {
        reactedThisArrival = true;
        state = State.Scared;
        scaredTime = 0f;
        Vector3 look = trainPos - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        if (animator && animator.runtimeAnimatorController) { animator.SetFloat(SpeedId, 0f); animator.SetBool(FearId, true); }
    }

    void SetSpeed(float s, bool instant = false)
    {
        if (!animator || !animator.runtimeAnimatorController) return;
        if (instant) animator.SetFloat(SpeedId, s);
        else animator.SetFloat(SpeedId, s, 0.15f, Time.deltaTime);
    }

    void AnimatePlaceholder()
    {
        if (placeholderBody == null) return;
        if (state == State.Walking)
        {
            float b = Mathf.Abs(Mathf.Sin(Time.time * 7f * walkSpeed)) * 0.05f;
            placeholderBody.localPosition = basePos + Vector3.up * b;
            placeholderBody.localRotation = Quaternion.identity;
        }
        else if (state == State.Scared)
        {
            // lean back and duck a little
            float k = Mathf.Clamp01(scaredTime / 0.3f);
            placeholderBody.localPosition = basePos - Vector3.up * 0.15f * k;
            placeholderBody.localRotation = Quaternion.Euler(-20f * k, 0f, 0f);
        }
        else
        {
            placeholderBody.localPosition = basePos;
            placeholderBody.localRotation = Quaternion.identity;
        }
    }
}
