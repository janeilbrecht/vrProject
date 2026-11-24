using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Button on the driver's desk (look + tap). Horn sounds the horn.
/// Brake: the screen behind it lights up and shows "BRAKES: FAIL" (blinking) with an error beep.
/// </summary>
public class CabButton : Interactive
{
    public enum Kind { Horn, Brake, Dummy }
    public Kind kind;
    public AudioSource horn;
    public TMP_Text display;
    public Renderer screen;
    public Renderer cap;
    public Color hoverColor = Color.white;

    Color baseColor;
    Material mat, screenMat;
    Vector3 basePos;
    bool busy, failShown;
    AudioSource beep;

    void Start()
    {
        basePos = transform.localPosition;
        if (cap) { mat = cap.material; baseColor = mat.color; }
        if (screen) screenMat = screen.material;
        beep = gameObject.AddComponent<AudioSource>();
        beep.playOnAwake = false;
        beep.spatialBlend = 0f;
        beep.volume = 0.6f;
        beep.clip = SoundFactory.RadioBlip();
        if (kind == Kind.Horn && horn && horn.clip == null) horn.clip = SoundFactory.Horn();
    }

    void Update()
    {
        if (mat) mat.color = Color.Lerp(mat.color, CameraInteract.selected == this ? Color.Lerp(baseColor, hoverColor, 0.5f) : baseColor, 12f * Time.deltaTime);
        if (failShown && display)
        {
            bool on = Mathf.Repeat(Time.time, 0.8f) < 0.55f;
            display.alpha = on ? 1f : 0.25f;
            if (screenMat) screenMat.color = on ? new Color(0.35f, 0.02f, 0.02f) : new Color(0.12f, 0.01f, 0.01f);
        }
    }

    public new void Interact()
    {
        if (busy) return;
        StartCoroutine(Press());
    }

    IEnumerator Press()
    {
        busy = true;
        transform.localPosition = basePos - transform.up * 0.025f;   // the button goes in
        beep.Play();
        if (kind == Kind.Horn && horn) { horn.Stop(); horn.Play(); }
        if (kind == Kind.Brake && display)
        {
            display.text = Loc.T("<color=#ff3030>JARRUT: VIKA</color>", "<color=#ff3030>BRAKES: FAIL</color>");
            failShown = true;
            Debug.Log("[Ethics] Emergency brake pressed (no effect)");
        }
        yield return new WaitForSeconds(0.35f);
        transform.localPosition = basePos;
        yield return new WaitForSeconds(0.4f);
        busy = false;
    }
}
