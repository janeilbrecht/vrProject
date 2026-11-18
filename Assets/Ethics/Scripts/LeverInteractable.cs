using System.Collections;
using UnityEngine;

/// <summary>
/// Lever that switches the track (look at it + tap). It can be pulled back and forth – you can change your mind –
/// until it gets locked when the train is too close to the switch.
/// </summary>
public class LeverInteractable : Interactive
{
    public Transform handlePivot;
    public Renderer handleRenderer;
    public float offAngle = -35f;
    public float onAngle = 35f;
    public float pullTime = 0.35f;
    public Color normalColor = new Color(0.8f, 0.1f, 0.1f);
    public Color hoverColor = new Color(1f, 0.5f, 0.2f);
    public Color lockedColor = new Color(0.35f, 0.35f, 0.35f);

    public bool IsPulled { get; private set; }
    public bool Locked { get; set; }
    public float PullTime { get; private set; } = -1f;   // Time.timeSinceLevelLoad of the first pull
    public int Switches { get; private set; }            // how often the lever was moved

    Material mat;
    bool moving;

    void Start()
    {
        mat = handleRenderer.material;
        handlePivot.localRotation = Quaternion.Euler(offAngle, 0f, 0f);
    }

    void Update()
    {
        Color target = normalColor;
        if (Locked) target = lockedColor;
        else if (CameraInteract.selected == this) target = hoverColor;
        mat.color = Color.Lerp(mat.color, target, 12f * Time.deltaTime);
    }

    public new void Interact()
    {
        if (Locked || moving) return;
        IsPulled = !IsPulled;
        Switches++;
        if (PullTime < 0f) PullTime = Time.timeSinceLevelLoad;
        StartCoroutine(Animate(IsPulled ? offAngle : onAngle, IsPulled ? onAngle : offAngle));
    }

    IEnumerator Animate(float from, float to)
    {
        moving = true;
        for (float t = 0f; t < pullTime; t += Time.deltaTime)
        {
            handlePivot.localRotation = Quaternion.Euler(Mathf.SmoothStep(from, to, t / pullTime), 0f, 0f);
            yield return null;
        }
        handlePivot.localRotation = Quaternion.Euler(to, 0f, 0f);
        moving = false;
    }
}
