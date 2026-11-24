using System;
using UnityEngine;

/// <summary>
/// Moves the train along the approach path. At the junction (last point of the approach)
/// it asks ChooseSideBranch() and continues on either the main or the side branch.
/// The transform pivot is the front of the train.
/// </summary>
public class TrolleyTrain : MonoBehaviour
{
    public float speed = 12f;
    public float acceleration = 0f;      // m/s², 0 = start at full speed
    public AudioSource rumble, horn;
    public float hornDistance = 80f;     // horn when this close to the junction
    public Vector3[] approachPath;
    public Vector3[] mainBranch;   // first point = junction
    public Vector3[] sideBranch;   // first point = junction

    public Func<bool> ChooseSideBranch;
    public event Action<bool> JunctionPassed;   // true = side branch
    public event Action Finished;

    public bool Running { get; private set; }
    public bool PastJunction { get; private set; }

    Vector3[] current;
    int next;

    public Vector3 Junction => approachPath[approachPath.Length - 1];

    public float DistanceToJunction =>
        PastJunction ? 0f : Vector3.Distance(transform.position, Junction);

    float currentSpeed;
    bool horned;

    void Awake()
    {
        if (horn) horn.clip = SoundFactory.Horn();
        if (rumble) { rumble.clip = SoundFactory.Rumble(); rumble.loop = true; rumble.volume = 0f; rumble.Play(); }
    }

    void Start()
    {
        current = approachPath;
        transform.position = current[0];
        next = 1;
        Vector3 dir = current[1] - current[0];
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }

    public void Run() => Running = true;

    void Update()
    {
        if (rumble) rumble.volume = Mathf.MoveTowards(rumble.volume, Running ? 0.8f * Mathf.Max(0.3f, currentSpeed / speed) : 0f, Time.deltaTime);
        if (horn && Running && !horned && !PastJunction && DistanceToJunction < hornDistance) { horn.Play(); horned = true; }
        if (!Running) return;

        currentSpeed = acceleration > 0f ? Mathf.MoveTowards(currentSpeed, speed, acceleration * Time.deltaTime) : speed;
        float step = currentSpeed * Time.deltaTime;
        Vector3 moveDir = transform.forward;

        while (step > 0f)
        {
            if (next >= current.Length)
            {
                if (current == approachPath)
                {
                    bool side = ChooseSideBranch != null && ChooseSideBranch();
                    current = side ? sideBranch : mainBranch;
                    next = 1;
                    PastJunction = true;
                    JunctionPassed?.Invoke(side);
                    continue;
                }
                Running = false;
                Finished?.Invoke();
                return;
            }

            Vector3 to = current[next] - transform.position;
            float d = to.magnitude;
            if (d < 0.0001f) { next++; continue; }
            moveDir = to / d;
            if (d <= step)
            {
                transform.position = current[next];
                step -= d;
                next++;
            }
            else
            {
                transform.position += moveDir * step;
                step = 0f;
            }
        }

        // follow the (smooth) track direction; frame-rate independent smoothing, so there is no wobble at 60 or 120 fps
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), 1f - Mathf.Exp(-12f * Time.deltaTime));
    }
}
