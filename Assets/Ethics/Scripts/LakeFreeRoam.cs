using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Max Fishing, lake, free mode: you start at a fisherman's house on the shore. Walk to the jetty and get into your boat,
/// drive anywhere on the lake (hold the button = forward, tilt your head = steer), stop driving to fish.
/// Your box holds 10 fish; then you drive back and sell them to the fisher in the house.
/// In the ethical mode none of this is active (you sit in the boat in the middle of the lake as before).
/// </summary>
[DefaultExecutionOrder(-50)]   // before the fishing rod places the swirls and before the fish are spawned
public class LakeFreeRoam : MonoBehaviour
{
    [Header("Scene")]
    public GameObject root;                 // free-mode only things (walkable colliders, buttons, extra swirls ...)
    public Transform player, head;
    public Transform boat;
    public FishingCaster caster;
    public FishingGame game;
    public FishSchool school;
    public FishingSpot[] extraSpots;
    public Transform spawn;                 // where you start (on the ground in front of the house)
    public Transform dock;                  // where the boat waits at the jetty
    public Transform jettyStand;            // where you stand when you get out
    public Collider[] walkables;            // ground, jetty, house floor: off while you are in the boat
    public Transform[] obstacles;           // the other boats
    public GameObject boatControls;         // the Drive / Get out buttons in the boat
    public Transform menuAnchor;            // on land the menu stands here (by the house door) instead of floating behind you
    [Header("Boat")]
    public Vector3 seatHead = new Vector3(0f, 1.07f, -0.75f);   // your eyes in the boat (boat space)
    public float maxSpeed = 3.5f, turnSpeed = 45f, lakeRadius = 60f, obstacleRadius = 3.5f;
    public MenuButton getIn, driveToggle, getOut;
    public AudioSource motor;
    [Header("Shop")]
    public int capacity = 10;
    public MenuButton sell;
    public TMP_Text moneyBoard, speech;
    public Animator shopkeeper;
    public string[] kinds = { "Pike", "Char", "Trout", "Carp", "Bream", "Perch" };
    public int[] prices = { 12, 10, 8, 7, 5, 4 };

    public static bool Active { get; private set; }
    public bool InBoat { get; private set; }
    public bool Driving { get; private set; }

    const string MoneyKey = "maxfishing_money";
    float speed, nextFullHint;
    bool holding, toldDrive;
    TriggerInteract trigger;
    TMP_Text driveLabel;

    void Awake()
    {
        Active = GameSettings.FishingFreeMode;
        if (!Active) { if (root) root.SetActive(false); if (boatControls) boatControls.SetActive(false); enabled = false; return; }
        root.SetActive(true);
        // swirls all over the lake: the extra ones join the rod's list and the fish gather at all of them
        var all = new System.Collections.Generic.List<FishingSpot>(caster.spots);
        foreach (var s in extraSpots) if (s) all.Add(s);
        caster.spots = all.ToArray();
        caster.lakeWide = true;
        caster.relocateSpots = true;
        caster.keepClearPoint = dock.position;
        var hs = new Transform[caster.spots.Length];
        for (int i = 0; i < hs.Length; i++) hs[i] = caster.spots[i].transform;
        school.hotspots = hs;
        school.center = Vector3.zero; school.minRadius = 6f; school.maxRadius = 50f;
        game.crateCapacity = capacity;
        // the boat waits at the jetty, you stand in front of the house
        boat.SetPositionAndRotation(dock.position, dock.rotation);
        player.SetParent(null, true);
        player.SetPositionAndRotation(spawn.position + Vector3.up * CameraInteract_PlayerHeight(), spawn.rotation);
    }

    static float CameraInteract_PlayerHeight() => 1.7f;   // the rig stands this high above the floor (as when teleporting)

    void Start()
    {
        trigger = FindAnyObjectByType<TriggerInteract>();
        getIn.onPress = GetIn;
        getOut.onPress = GetOut;
        driveToggle.onPress = ToggleDrive;
        sell.onPress = Sell;
        driveLabel = driveToggle.GetComponentInChildren<TMP_Text>(true);
        if (motor) { motor.clip = SoundFactory.Rumble(); motor.loop = true; motor.volume = 0f; motor.Play(); }
        menu = FindAnyObjectByType<FloatingMenuFollow>();
        SetWalking(true);
        UpdateMoney();
        if (speech) speech.text = Loc.T("Tervetuloa! Tuo kalasi tänne, niin ostan ne.", "Welcome! Bring me your fish and I'll buy them.");
    }

    // ------------------------------------------------------------------ boat

    FloatingMenuFollow menu;

    void SetWalking(bool on)
    {
        foreach (var c in walkables) if (c) c.enabled = on;
        // walking around, a menu floating behind you would end up in front of you (e.g. in the shop): it waits by the house
        if (menu) { menu.anchor = on ? menuAnchor : null; if (!on) menu.Snap(); }
    }

    void GetIn()
    {
        if (InBoat) return;
        InBoat = true;
        Driving = true;
        player.SetParent(boat, true);
        player.localPosition = seatHead;
        player.localRotation = Quaternion.identity;
        SetWalking(false);
        if (!toldDrive) caster.Hint(Loc.T("Pidä nappia painettuna ajaaksesi, kallista päätä kääntyäksesi", "Hold the button to drive, tilt your head to steer"));
        toldDrive = true;
    }

    void GetOut()
    {
        if (!InBoat || !NearDock) return;
        StartCoroutine(Dock());
    }

    IEnumerator Dock()
    {
        Driving = false; speed = 0f;
        Vector3 p0 = boat.position; Quaternion r0 = boat.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f)
        {
            boat.SetPositionAndRotation(Vector3.Lerp(p0, dock.position, Mathf.SmoothStep(0f, 1f, t)), Quaternion.Slerp(r0, dock.rotation, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        boat.SetPositionAndRotation(dock.position, dock.rotation);
        player.SetParent(null, true);
        player.SetPositionAndRotation(jettyStand.position + Vector3.up * CameraInteract_PlayerHeight(), jettyStand.rotation);
        InBoat = false;
        SetWalking(true);
        caster.Hint("");
    }

    void ToggleDrive()
    {
        if (!InBoat) return;
        Driving = !Driving;
        if (!Driving) caster.Hint(game.CrateCount >= capacity ? FullText() : caster.IdleHint());
        else caster.Hint("");
    }

    bool NearDock => Vector3.Distance(Flat(boat.position), Flat(dock.position)) < 7f;
    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    string FullText() => Loc.T($"Laatikko on täynnä ({capacity} kalaa)! Aja laiturille ja myy kalat talossa.",
                               $"Your box is full ({capacity} fish)! Drive to the jetty and sell them in the house.");

    bool Held()
    {
        if (CameraInteract.selected != null || InstructionOverlay.IsOpen || FishBook.IsOpen) return false;
        Touchscreen ts = Touchscreen.current;
        if (ts != null) foreach (var t in ts.touches) if (t.press.isPressed && t.position.ReadValue().y < Screen.height * 0.85f) return true;
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.wKey.isPressed) return true;
#endif
        return debugThrottle > 0f;
    }
    public static float debugThrottle;   // editor tests

    void Update()
    {
        // what you can do where
        bool full = game.CrateCount >= capacity;
        caster.blocked = !InBoat || Driving || full;
        if (!InBoat && caster.hint && caster.hint.text == caster.IdleHint()) caster.Hint("");   // no "cast" hint while you walk
        if (full && InBoat && !Driving && Time.time > nextFullHint) { caster.Hint(FullText()); nextFullHint = Time.time + 8f; }
        float toDock = Vector3.Distance(Flat(player.position), Flat(dock.position));
        getIn.gameObject.SetActive(!InBoat && toDock < 14f);
        driveToggle.gameObject.SetActive(InBoat);
        getOut.gameObject.SetActive(InBoat && NearDock && !Driving || InBoat && NearDock && speed < 0.3f);
        if (driveLabel) driveLabel.text = Driving ? Loc.T("Kalasta", "Fish") : Loc.T("Aja", "Drive");
        if (game.scores != null && game.scores.Length > 0 && game.scores[0])
            game.scores[0].text = Loc.T("Laatikko ", "Box ") + game.CrateCount + "/" + capacity;

        // driving: hold = forward, tilt your head = steer
        bool throttle = InBoat && Driving && Held();
        if (throttle && !holding && trigger) trigger.enabled = false;    // the Cardboard button's "hold to recenter" would fire
        if (!throttle && holding && trigger) trigger.enabled = true;
        holding = throttle;
        float dt = Time.deltaTime;
        speed = Mathf.MoveTowards(speed, throttle ? maxSpeed : 0f, (throttle ? 1.2f : 0.9f) * dt);
        if (InBoat && Driving)
        {
            float tilt = caster.TiltRight();
            float steer = Mathf.Sign(tilt) * Mathf.Clamp01((Mathf.Abs(tilt) - 6f) / 16f);
            boat.Rotate(0f, steer * turnSpeed * dt * Mathf.Lerp(0.4f, 1f, speed / maxSpeed), 0f, Space.World);
        }
        if (speed > 0.001f)
        {
            Vector3 p = boat.position + Flat(boat.forward).normalized * speed * dt;
            // stay on the lake and away from the other boats
            Vector3 f = Flat(p);
            if (f.magnitude > lakeRadius) { f = f.normalized * lakeRadius; speed *= 0.5f; }
            foreach (var o in obstacles)
            {
                if (!o) continue;
                Vector3 d = f - Flat(o.position);
                if (d.magnitude < obstacleRadius) { f = Flat(o.position) + d.normalized * obstacleRadius; speed *= 0.6f; }
            }
            boat.position = new Vector3(f.x, boat.position.y, f.z);
        }
        if (motor)
        {
            float k = speed / maxSpeed;
            motor.volume = Mathf.Lerp(motor.volume, InBoat && Driving ? 0.15f + 0.35f * k : 0f, 3f * dt);
            motor.pitch = 0.6f + 0.6f * k;
        }
    }

    void OnDisable() { if (trigger) trigger.enabled = true; }

    // ------------------------------------------------------------------ shop

    int Money { get => PlayerPrefs.GetInt(MoneyKey, 0); set { PlayerPrefs.SetInt(MoneyKey, value); PlayerPrefs.Save(); } }

    void UpdateMoney()
    {
        if (moneyBoard) moneyBoard.text = Loc.T("Rahasi: ", "Your money: ") + "<b>" + Money + " €</b>";
    }

    void Sell()
    {
        var sold = game.EmptyCrate();
        if (sold.Count == 0)
        {
            Say(Loc.T("Sinulla ei ole kaloja myytävänä. Kalasta ensin!", "You have no fish to sell. Go fishing first!"));
            return;
        }
        int total = 0;
        foreach (var k in sold)
        {
            int i = System.Array.IndexOf(kinds, k);
            total += i >= 0 ? prices[i] : 5;
        }
        Money += total;
        UpdateMoney();
        Say(Loc.T($"Kiitos! {sold.Count} kalaa – tässä {total} €.", $"Thank you! {sold.Count} fish – here are {total} €."));
        caster.Hint("");
    }

    void Say(string s)
    {
        if (speech) speech.text = s;
        if (shopkeeper) StartCoroutine(Talk());
    }

    IEnumerator Talk()
    {
        shopkeeper.SetBool("Talking", true);
        yield return new WaitForSeconds(2.5f);
        shopkeeper.SetBool("Talking", false);
    }
}
