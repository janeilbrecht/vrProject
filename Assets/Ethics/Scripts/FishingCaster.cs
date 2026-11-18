using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// The player's fishing rod. Look at a swirl on the water and tilt your head to the right:
/// the longer you hold the tilt, the further the throw. Straighten your head to throw.
/// If the bait lands in a swirl, a fish circles it and bites.
/// </summary>
public class FishingCaster : MonoBehaviour
{
    public Transform head;
    public Transform rodRoot;          // follows the head's yaw, lower right of the view
    public Transform rodTip;
    public LineRenderer line;
    public Transform bobber;
    public Transform aimMarker;        // ring on the water at the predicted landing point
    public Transform powerFill;        // scaled in x from 0 to 1
    public GameObject powerBar;
    public TMP_Text hint;
    public FishingSpot[] spots;
    public FishingGame game;

    public float minDistance = 2.5f, maxDistance = 14f;
    public float chargeTime = 2.2f;    // seconds of tilting for a full-length throw
    public float startTilt = 15f, releaseTilt = 7f;

    /// For testing in the editor (no head roll there): hold Space to tilt.
    public static float debugTilt = -1f;

    public bool Active { get; set; }
    public bool Busy { get; private set; }
    public int CaughtThisRound { get; set; }
    public int CastsThisRound { get; set; }
    public int MaxCatch = 2;

    bool charging;
    float charge;
    Vector3 aimDir;
    float rodSwing;

    void Start()
    {
        bobber.gameObject.SetActive(false);
        aimMarker.gameObject.SetActive(false);
        powerBar.SetActive(false);
    }

    float TiltRight()
    {
#if UNITY_EDITOR
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.spaceKey.isPressed) return 30f;
#endif
        if (debugTilt >= 0f) return debugTilt;
        return -Mathf.Asin(Mathf.Clamp(head.right.y, -1f, 1f)) * Mathf.Rad2Deg;
    }

    Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

    void LateUpdate()
    {
        // rod follows where you look (yaw only)
        Quaternion yaw = Quaternion.LookRotation(Flat(head.forward));
        rodRoot.position = head.position + yaw * new Vector3(0.32f, -0.55f, 0.2f);
        rodRoot.rotation = yaw * Quaternion.Euler(-35f + rodSwing, 0f, 0f);

        line.enabled = bobber.gameObject.activeSelf;
        if (line.enabled) { line.SetPosition(0, rodTip.position); line.SetPosition(1, bobber.position); }

        bool canCast = Active && !Busy && CaughtThisRound < MaxCatch;
        float tilt = TiltRight();
        if (!canCast) { charging = false; aimMarker.gameObject.SetActive(false); powerBar.SetActive(false); return; }

        if (!charging && tilt > startTilt)
        {
            charging = true;
            charge = 0f;
            aimDir = Flat(head.forward);
        }
        if (!charging) return;

        charge = Mathf.Min(1f, charge + Time.deltaTime / chargeTime);
        rodSwing = Mathf.Lerp(rodSwing, -30f * charge, 10f * Time.deltaTime);   // rod goes back while charging
        float dist = Mathf.Lerp(minDistance, maxDistance, charge);
        Vector3 land = Landing(dist);
        aimMarker.gameObject.SetActive(true);
        aimMarker.position = land + Vector3.up * 0.03f;
        powerBar.SetActive(true);
        powerFill.localScale = new Vector3(Mathf.Max(0.001f, charge), 1f, 1f);
        powerFill.localPosition = new Vector3(-0.5f + charge / 2f, 0f, -0.001f);

        if (tilt < releaseTilt)
        {
            charging = false;
            aimMarker.gameObject.SetActive(false);
            powerBar.SetActive(false);
            StartCoroutine(Cast(land));
        }
    }

    Vector3 Landing(float dist)
    {
        Vector3 p = head.position + aimDir * dist;
        p.y = 0f;
        return p;
    }

    IEnumerator Cast(Vector3 land)
    {
        Busy = true;
        CastsThisRound++;
        // swing the rod forward and throw the bait in an arc
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.2f) { rodSwing = Mathf.Lerp(-30f, 25f, t); yield return null; }
        bobber.gameObject.SetActive(true);
        Vector3 from = rodTip.position;
        float flight = 0.5f + Vector3.Distance(from, land) * 0.05f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / flight)
        {
            bobber.position = Vector3.Lerp(from, land, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * (1f + Vector3.Distance(from, land) * 0.25f);
            rodSwing = Mathf.Lerp(25f, 0f, t);
            yield return null;
        }
        bobber.position = land;
        game.PlaySplash(land, 0.5f);

        FishingSpot spot = null;
        foreach (var s in spots)
        {
            Vector3 d = s.transform.position - land; d.y = 0f;
            if (d.magnitude < s.radius + 0.4f) { spot = s; break; }
        }

        if (spot == null)
        {
            Hint("Missed the swirl – try again!");
            yield return Bob(1.5f);
        }
        else if (!game.TryTakeFish(0))
        {
            Hint("Nothing bites... the lake is empty.");
            yield return Bob(2f);
        }
        else
        {
            Transform fish = game.school.Take(land);
            if (fish != null)
            {
                // the fish circles the bait for a moment ...
                Vector3 start = fish.position;
                float circle = Random.Range(1.6f, 2.6f);
                for (float t = 0f; t < 0.8f + circle; t += Time.deltaTime)
                {
                    float a = t * 3f;
                    Vector3 orbit = land + new Vector3(Mathf.Cos(a) * 0.7f, -0.45f, Mathf.Sin(a) * 0.7f);
                    Vector3 p = t < 0.8f ? Vector3.Lerp(start, orbit, t / 0.8f) : orbit;
                    Vector3 dir = p - fish.position;
                    fish.position = p;
                    if (dir.sqrMagnitude > 1e-6f) fish.rotation = Quaternion.LookRotation(dir);
                    bobber.position = land + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.01f;
                    yield return null;
                }
                // ... and bites
                for (float t = 0f; t < 0.25f; t += Time.deltaTime) { bobber.position = land - Vector3.up * 0.12f * Mathf.Sin(t / 0.25f * Mathf.PI); yield return null; }
                Hint("<color=#80ff80>A bite!</color>");
                CaughtThisRound++;
                yield return game.Reel(0, fish, land, bobber);
            }
        }
        bobber.gameObject.SetActive(false);
        rodSwing = 0f;
        Busy = false;
        if (CaughtThisRound < MaxCatch && Active) Hint("");
    }

    IEnumerator Bob(float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            bobber.position = new Vector3(bobber.position.x, Mathf.Sin(t * 3f) * 0.02f, bobber.position.z);
            yield return null;
        }
        // reel in
        Vector3 from = bobber.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { bobber.position = Vector3.Lerp(from, rodTip.position, t); yield return null; }
    }

    public void Hint(string s) { if (hint) hint.text = s; }
}
