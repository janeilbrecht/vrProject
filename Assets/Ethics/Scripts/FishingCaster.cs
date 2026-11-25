using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's fishing rod. Look at a swirl on the water and tilt your head to the right:
/// the longer you hold the tilt, the further the throw. Straighten your head to throw.
/// If the bait lands in a swirl, a fish circles it and bites.
///
/// Fishing 2 (tapCast): look where you want to throw and tap the Cardboard button. When a fish bites it is reeled in
/// automatically, but it tries to escape to the left or right: tilt your head the other way to keep it in the middle
/// (the small dots in your view). If it stays outside the middle too long, it gets away.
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
    public static float debugTilt = float.NaN;   // editor tests: head tilt in degrees (right positive), NaN = off

    [Header("Fishing 2: tap to cast, keep the fish in the middle")]
    public bool tapCast;
    public float fightStrength = 0.5f;   // how hard the fish pulls sideways
    public float pullBias = 0f;          // river: the current always pushes the fish a bit to one side (-1..1)
    public float escapeTime = 1.8f;      // seconds outside the middle before it gets away
    public float centerZone = 0.3f;      // the middle area (fish position -1..1)
    public float reelSpeed = 1.5f;       // metres per second while the fish is in the middle
    public float tiltForFull = 22f;      // degrees of head tilt for full counter-pull
    public GameObject fightHud;          // row of dots in your view
    public Transform fightMarker;        // the fish on the dot row
    public Renderer fightMarkerRenderer;
    public float fightHudHalfWidth = 0.14f;
    public static float debugHold;       // editor tests: hold the button for this many seconds
    [Header("Max Fishing: swirls all around the boat; a swirl you caught a fish at moves somewhere you are not looking")]
    public bool relocateSpots;
    public float spotMinDistance = 4f, spotMaxDistance = 17f;
    public Vector2 spotZRange = new Vector2(-1000f, 1000f);   // river: stay between the banks
    public Transform[] keepClear;                              // the other fishers' boats
    [Header("Max Fishing, lake free mode: swirls all over the lake, no fishing on land / while driving / with a full box")]
    public bool lakeWide;
    public Vector3 lakeCenter;
    public float lakeMinRadius = 8f, lakeRadius = 52f;
    public Vector3 keepClearPoint;                             // the jetty
    public bool blocked;

    public bool Active { get; set; }
    public bool Busy { get; private set; }
    public int CaughtThisRound { get; set; }
    public int CastsThisRound { get; set; }
    public int MaxCatch = 2;

    bool charging;
    float charge;
    Vector3 aimDir;
    float rodSwing;

    public string IdleHint() => tapCast
        ? Loc.T("Katso pyörteeseen ja pidä nappia painettuna – mitä kauemmin, sitä kauemmas", "Look at a swirl and hold the button – the longer, the further")
        : Loc.T("Katso pyörteeseen ja kallista päätä oikealle", "Look at a swirl and tilt your head to the right");

    TriggerInteract trigger;   // the Cardboard button's own "hold to recenter" is paused while you hold to throw

    void Awake()
    {
        if (!relocateSpots || spots == null || head == null) return;
        // one swirl in each direction around the boat, near and far
        for (int i = 0; i < spots.Length; i++)
            spots[i].transform.position = FreeSpot(spots[i], lakeWide ? float.NaN : i * 360f / spots.Length + Random.Range(-20f, 20f));
    }

    /// A place for a swirl: away from the other swirls and boats; if `hidden`, outside your view.
    Vector3 FreeSpot(FishingSpot self, float yaw = float.NaN, bool hidden = false)
    {
        Vector3 c = head.position; c.y = 0f;
        if (lakeWide)
        {
            // anywhere on the lake (you drive there), away from the jetty and the other swirls
            for (int i = 0; i < 120; i++)
            {
                float a = Random.Range(0f, 360f), d = Mathf.Lerp(lakeMinRadius, lakeRadius, Mathf.Sqrt(Random.value));
                Vector3 p = lakeCenter + Quaternion.Euler(0f, a, 0f) * Vector3.forward * d; p.y = 0f;
                if (hidden && Vector3.Angle(Flat(head.forward), p - c) < 75f && Vector3.Distance(p, c) < 45f) continue;
                if (Vector3.Distance(p, keepClearPoint) < 12f) continue;
                bool free = true;
                foreach (var s in spots) if (s && s != self && Vector3.Distance(s.transform.position, p) < 8f) free = false;
                if (keepClear != null) foreach (var k in keepClear) if (k && Vector3.Distance(new Vector3(k.position.x, 0f, k.position.z), p) < 6f) free = false;
                if (free) return p;
            }
            return self.transform.position;
        }
        for (int i = 0; i < 80; i++)
        {
            float a = float.IsNaN(yaw) || i > 20 ? Random.Range(0f, 360f) : yaw + Random.Range(-10f, 10f);
            float d = Mathf.Lerp(spotMinDistance, spotMaxDistance, Mathf.Pow(Random.value, 1.3f));
            Vector3 p = c + Quaternion.Euler(0f, a, 0f) * Vector3.forward * d;
            if (p.z < spotZRange.x || p.z > spotZRange.y) continue;
            if (hidden && Vector3.Angle(Flat(head.forward), p - c) < 75f) continue;
            bool ok = true;
            foreach (var s in spots) if (s && s != self && Vector3.Distance(s.transform.position, p) < 4.5f) ok = false;
            if (keepClear != null) foreach (var k in keepClear) if (k && Vector3.Distance(new Vector3(k.position.x, 0f, k.position.z), p) < 5.5f) ok = false;
            if (ok) return p;
        }
        return self.transform.position;
    }

    void Start()
    {
        trigger = FindAnyObjectByType<TriggerInteract>();
        if (fightHud) fightHud.SetActive(false);
        bobber.gameObject.SetActive(false);
        aimMarker.gameObject.SetActive(false);
        powerBar.SetActive(false);
    }

    public float TiltRight()
    {
#if UNITY_EDITOR
        var kb = Keyboard.current;
        if (kb != null && kb.spaceKey.isPressed) return 30f;
        if (tapCast && kb != null && kb.dKey.isPressed) return 25f;    // editor: D = tilt right, A = tilt left
        if (tapCast && kb != null && kb.aKey.isPressed) return -25f;
#endif
        if (!float.IsNaN(debugTilt)) return debugTilt;
        return -Mathf.Asin(Mathf.Clamp(head.right.y, -1f, 1f)) * Mathf.Rad2Deg;
    }

    Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; }

    void LateUpdate()
    {
        // rod follows where you look (yaw only)
        Quaternion yaw = Quaternion.LookRotation(Flat(head.forward));
        rodRoot.position = head.position + yaw * new Vector3(0.32f, -0.55f, 0.2f);
        rodRoot.rotation = yaw * Quaternion.Euler(-35f + rodSwing, 0f, 0f);
        bool showRod = !FishBook.IsOpen && !blocked;   // the rod would be in front of the open fish book; no rod on land or while driving
        if (rodRoot.gameObject.activeSelf != showRod) rodRoot.gameObject.SetActive(showRod);

        line.enabled = bobber.gameObject.activeSelf;
        if (line.enabled) { line.SetPosition(0, rodTip.position); line.SetPosition(1, bobber.position); }

        bool canCast = Active && !Busy && CaughtThisRound < MaxCatch && !blocked;
        float tilt = TiltRight();
        if (!canCast) { if (charging && trigger) trigger.enabled = true; charging = false; aimMarker.gameObject.SetActive(false); powerBar.SetActive(false); return; }

        if (tapCast)
        {
            // hold the Cardboard button: the longer you hold, the further you throw; release to cast where you look
            aimMarker.gameObject.SetActive(false);
            if (!charging && PressBegan())
            {
                charging = true;
                charge = 0f;
                if (trigger) trigger.enabled = false;
            }
            if (!charging) return;
            charge = Mathf.Min(1f, charge + Time.deltaTime / chargeTime);
            rodSwing = Mathf.Lerp(rodSwing, -30f * charge, 10f * Time.deltaTime);
            aimDir = Flat(head.forward);   // the ring on the water shows where the bait will land
            aimMarker.gameObject.SetActive(true);
            aimMarker.position = Landing(Mathf.Lerp(minDistance, maxDistance, charge)) + Vector3.up * 0.15f;   // a bit higher: waves
            powerBar.SetActive(true);
            powerFill.localScale = new Vector3(Mathf.Max(0.001f, charge), 1f, 1f);
            powerFill.localPosition = new Vector3(-0.5f + charge / 2f, 0f, -0.001f);
            if (!PressHeld())
            {
                charging = false;
                powerBar.SetActive(false);
                aimMarker.gameObject.SetActive(false);
                if (trigger) trigger.enabled = true;
                aimDir = Flat(head.forward);
                StartCoroutine(Cast(Landing(Mathf.Lerp(minDistance, maxDistance, charge))));
            }
            return;
        }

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

    /// Where your gaze meets the water, kept between the shortest and the longest throw.
    Vector3 GazeLanding()
    {
        Vector3 f = head.forward;
        Vector3 flat = Flat(f);
        float horiz = new Vector2(f.x, f.z).magnitude;
        float d = maxDistance;
        if (f.y < -0.01f) d = head.position.y / -f.y * horiz;
        d = Mathf.Clamp(d, minDistance, maxDistance);
        Vector3 p = head.position + flat * d;
        p.y = 0f;
        return p;
    }

    /// The Cardboard button pressed (a touch on the screen) while you are not looking at a button or tile.
    bool PressBegan()
    {
        if (debugHold > 0f) return true;
        if (CameraInteract.selected != null || InstructionOverlay.IsOpen || FishBook.IsOpen) return false;
        Touchscreen ts = Touchscreen.current;
        if (ts != null)
            foreach (var t in ts.touches)
                if (t.press.wasPressedThisFrame && t.position.ReadValue().y < Screen.height * 0.85f) return true;   // not the gear / close buttons at the top
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame) return true;
#endif
        return false;
    }

    bool PressHeld()
    {
        if (debugHold > 0f) { debugHold -= Time.deltaTime; return debugHold > 0f; }
        Touchscreen ts = Touchscreen.current;
        if (ts != null) foreach (var t in ts.touches) if (t.press.isPressed) return true;
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.fKey.isPressed) return true;
#endif
        return false;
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
            Hint(Loc.T("Ohi pyörteestä – yritä uudelleen!", "Missed the swirl – try again!"));
            yield return Bob(1.5f);
        }
        else if (tapCast ? !game.CanTake(0) : !game.TryTakeFish(0))
        {
            Hint(Loc.T("Mikään ei käy syöttiin... järvi on tyhjä.", "Nothing bites... the lake is empty."));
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
                Hint(Loc.T("<color=#80ff80>Nappaa!</color>", "<color=#80ff80>A bite!</color>"));
                if (!tapCast)
                {
                    CaughtThisRound++;
                    yield return game.Reel(0, fish, land, bobber);
                }
                else
                {
                    bool landed = false;
                    yield return Fight(fish, land, r => landed = r);
                    if (landed && game.TryTakeFish(0))
                    {
                        CaughtThisRound++;
                        if (relocateSpots)
                        {
                            // this swirl is fished out: it moves somewhere you are not looking, and its fish follow
                            Vector3 old = spot.transform.position;
                            spot.transform.position = FreeSpot(spot, float.NaN, true);
                            game.school.MoveHotspot(old, spot.transform.position);
                        }
                        Hint(Loc.T("<color=#80ff80>Sait sen!</color>", "<color=#80ff80>Got it!</color>"));
                        if (GameSettings.FishingFreeMode && FishBook.Instance) FishBook.Instance.Record(fish);   // fish book (free mode): may say "new fish!"
                        yield return game.Reel(0, fish, fish.position, bobber);
                    }
                    else
                    {
                        if (landed) Hint(Loc.T("Kala luiskahti pois...", "The fish slipped away..."));
                        yield return GetAway(fish);
                    }
                }
            }
        }
        bobber.gameObject.SetActive(false);
        rodSwing = 0f;
        Busy = false;
        if (CaughtThisRound < MaxCatch && Active)
        {
            if (tapCast) StartCoroutine(ClearHintLater(1.6f)); else Hint("");
        }
    }

    static bool fightExplained;

    /// The fish is reeled in automatically but pulls left and right; tilt your head the other way to keep it in the middle.
    IEnumerator Fight(Transform fish, Vector3 land, System.Action<bool> done)
    {
        Vector3 boat = head.position; boat.y = 0f;
        Vector3 out_ = land - boat; out_.y = 0f;
        float dist = out_.magnitude;
        out_ = out_.sqrMagnitude > 1e-4f ? out_.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, out_);     // your right when you look at the fish
        float x = 0f, outside = 0f, pull = Random.value < 0.5f ? -1f : 1f;
        float nextSwitch = Time.time + Random.Range(0.8f, 2f), nextSplash = Time.time + 0.5f, seed = Random.value * 10f;
        if (fightHud) fightHud.SetActive(true);
        if (!fightExplained) Hint(Loc.T("Pidä kala keskellä: kallista päätä vastakkaiseen suuntaan!", "Keep the fish in the middle: tilt your head the other way!"));
        fightExplained = true;
        bool escaped = false;
        while (dist > 1.7f)
        {
            float dt = Time.deltaTime;
            if (Time.time > nextSwitch)
            {
                pull = Random.value < 0.7f ? -pull : pull;    // the fish changes direction now and then
                nextSwitch = Time.time + Random.Range(0.9f, 2.4f);
            }
            float strength = fightStrength * (0.6f + 0.8f * Mathf.PerlinNoise(seed, Time.time * 0.9f));
            float drive = pull * strength + pullBias * fightStrength;
            float counter = Mathf.Clamp(TiltRight() / tiltForFull, -1.5f, 1.5f);   // tilt right moves the fish to the right
            x = Mathf.Clamp(x + (drive + counter * 0.9f) * dt, -1f, 1f);
            bool inMiddle = Mathf.Abs(x) <= centerZone;
            outside = inMiddle ? Mathf.Max(0f, outside - dt * 1.5f) : outside + dt;
            if (outside > escapeTime) { escaped = true; break; }
            dist -= reelSpeed * dt * (inMiddle ? 1f : 0.3f);   // reeling is slow while it pulls away

            Vector3 p = boat + out_ * dist + side * x * Mathf.Min(2.5f, dist * 0.4f) + Vector3.up * -0.2f;
            Vector3 dir = boat - p; dir.y = 0f;
            fish.position = Vector3.Lerp(fish.position, p, 1f - Mathf.Exp(-10f * dt));
            fish.rotation = Quaternion.LookRotation(-dir.normalized + side * pull * 0.6f) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 18f) * 15f, 0f);
            bobber.position = new Vector3(fish.position.x, 0.02f + Mathf.Sin(Time.time * 9f) * 0.02f, fish.position.z);
            rodSwing = Mathf.Lerp(rodSwing, 12f + Mathf.Sin(Time.time * 11f) * 3f, 8f * dt);   // rod bent forward
            if (Time.time > nextSplash) { game.PlaySplash(bobber.position, 0.25f); nextSplash = Time.time + Random.Range(0.6f, 1.4f); }

            if (fightMarker)
            {
                fightMarker.localPosition = new Vector3(x * fightHudHalfWidth, 0f, -0.002f);
                if (fightMarkerRenderer)
                {
                    float danger = Mathf.Clamp01(outside / escapeTime);
                    fightMarkerRenderer.material.color = inMiddle ? new Color(0.45f, 1f, 0.5f) : Color.Lerp(new Color(1f, 0.75f, 0.2f), new Color(1f, 0.2f, 0.15f), danger);
                }
            }
            yield return null;
        }
        if (fightHud) fightHud.SetActive(false);
        rodSwing = 0f;
        if (escaped) Hint(Loc.T("<color=#ff9070>Kala pääsi karkuun!</color>", "<color=#ff9070>The fish got away!</color>"));
        done(!escaped);
    }

    /// The fish swims off into the deep and is back in the water (the stock does not change).
    IEnumerator GetAway(Transform fish)
    {
        Vector3 from = fish.position;
        Vector3 away = from - head.position; away.y = 0f; away = away.normalized;
        game.PlaySplash(new Vector3(from.x, 0f, from.z), 0.6f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1f)
        {
            fish.position = from + away * t * 3f + Vector3.down * t * 1.5f;
            fish.rotation = Quaternion.LookRotation(away) * Quaternion.Euler(20f, Mathf.Sin(Time.time * 25f) * 20f, 0f);
            yield return null;
        }
        game.school.Return(fish);
        game.school.Spawn(1, true);   // it is back in the school, coming up from the deep
        Vector3 b = bobber.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.5f) { bobber.position = Vector3.Lerp(b, rodTip.position, t); yield return null; }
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

    IEnumerator ClearHintLater(float delay)
    {
        string was = hint ? hint.text : "";
        yield return new WaitForSeconds(delay);
        if (hint && hint.text == was && !Busy) Hint("");
    }

    public void Hint(string s) { if (hint) hint.text = s; }
}
