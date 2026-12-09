using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The four trolley-problem levels:
///   1 Control room – you only hear the emergency call and see dots on a monitor
///   2 Platform     – you stand on the station platform and see the people on the tracks
///   3 Driver's cab – you ride in the runaway train
///   4 On the track – you stand on the side track yourself
/// In every level: doing nothing sends the train down the main track (2 people), the lever switches it to the side track.
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string Level1Scene = "Risteys_3_ControlRoom";
    const string Level2Scene = "Risteys_4_Platform";
    const string Level3Scene = "Risteys_5_Cab";
    const string Level4Scene = "Risteys_6_OnTheTrack";
    const string AudioDir = Root + "/Audio/";

    static string LevelPath(string scene) => SceneDir + "/" + scene + ".unity";

    static readonly string[] LevelTitles = { "Level 1\nControl room", "Level 2\nPlatform", "Level 3\nDriver's cab", "Level 4\nOn the track" };
    static readonly string[] LevelTitlesFi = { "Taso 1\nValvomo", "Taso 2\nLaituri", "Taso 3\nOhjaamo", "Taso 4\nRaiteilla" };
    static readonly string[] LevelSceneNames = { Level1Scene, Level2Scene, Level3Scene, Level4Scene };

    static void BuildLevels()
    {
        BuildLevelControlRoom();
        BuildLevelPlatform();
        BuildLevelCab();
        BuildLevelOnTrack();
    }

    // ---------------------------------------------------------------- shared pieces

    struct Junction
    {
        public Vector3[] approach, main, side;
        public Vector3 Point => approach[approach.Length - 1];
    }

    /// Straight approach along -Z, junction at zJ, branches spread to x0 -/+ split by zSplit and run on to zEnd.
    static Junction MakeJunction(float x0, float split, float zStart, float zJ, float zSplit, float zEnd)
    {
        Vector3 j = new Vector3(x0, 0, zJ);
        return new Junction
        {
            approach = new[] { new Vector3(x0, 0, zStart), j },
            main = new[] { j, new Vector3(x0 - split, 0, zSplit), new Vector3(x0 - split, 0, zEnd) },
            side = new[] { j, new Vector3(x0 + split, 0, zSplit), new Vector3(x0 + split, 0, zEnd) },
        };
    }

    /// Smooth S-shaped switch curve from a to b (no kink where the branch leaves the straight track),
    /// so the train – and you in the driver's cab – turns smoothly instead of jerking left and right.
    static Vector3[] SCurve(Vector3 a, Vector3 b, int n)
    {
        var pts = new Vector3[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float t = i / (float)n;
            float k = t * t * (3f - 2f * t);   // smoothstep: zero slope at both ends
            pts[i] = new Vector3(Mathf.Lerp(a.x, b.x, k), Mathf.Lerp(a.y, b.y, t), Mathf.Lerp(a.z, b.z, t));
        }
        return pts;
    }

    /// Branch path with the switch part replaced by the smooth curve.
    static Vector3[] Smooth(Vector3[] branch)
    {
        var list = new List<Vector3>(SCurve(branch[0], branch[1], 16));
        for (int i = 2; i < branch.Length; i++) list.Add(branch[i]);
        return list.ToArray();
    }

    static void BuildJunctionTracks(Junction j, float sleeperRange)
    {
        BuildLongTrack("Track approach", j.Point.x, j.Point.z, Mathf.Max(j.approach[0].z, WorldHalfLength), sleeperRange);
        BuildTrack("Track main (switch)", SCurve(j.main[0], j.main[1], 16));
        BuildTrack("Track side (switch)", SCurve(j.side[0], j.side[1], 16));
        BuildLongTrack("Track main (2 people)", j.main[1].x, j.main[2].z, j.main[1].z, sleeperRange);
        BuildLongTrack("Track side (1 person)", j.side[1].x, j.side[2].z, j.side[1].z, sleeperRange);
    }

    static TrolleyTrain MakeTrolleyTrain(Junction j, float speed, float acceleration, params string[] parts)
    {
        GameObject go = parts == null || parts.Length == 0 ? new GameObject("Train") : MakeTrain("Train", parts);
        TrolleyTrain t = go.AddComponent<TrolleyTrain>();
        t.approachPath = Lift(j.approach);
        t.mainBranch = Lift(Smooth(j.main));
        t.sideBranch = Lift(Smooth(j.side));
        t.speed = speed;
        t.acceleration = acceleration;
        go.transform.SetPositionAndRotation(t.approachPath[0], Quaternion.LookRotation(Vector3.back));

        AudioSource horn = new GameObject("Horn").AddComponent<AudioSource>();
        horn.transform.SetParent(go.transform, false);
        horn.spatialBlend = 1f; horn.minDistance = 25f; horn.maxDistance = 400f; horn.rolloffMode = AudioRolloffMode.Linear; horn.playOnAwake = false;
        AudioSource rumble = new GameObject("Rumble").AddComponent<AudioSource>();
        rumble.transform.SetParent(go.transform, false);
        rumble.spatialBlend = 1f; rumble.minDistance = 10f; rumble.maxDistance = 200f; rumble.rolloffMode = AudioRolloffMode.Linear; rumble.playOnAwake = false;
        t.horn = horn;
        t.rumble = rumble;
        return t;
    }

    /// 2 people on the main branch, 1 on the side branch, lying across the rails.
    static List<PersonFigure> PeopleOnBranches(Junction j, float zMain1, float zMain2, float zSide)
    {
        Material body = Mat("PersonBody", new Color(0.2f, 0.45f, 0.75f));
        Material head = Mat("PersonHead", new Color(0.85f, 0.7f, 0.55f));
        var spots = new[] { new Vector3(j.main[2].x, 0, zMain1), new Vector3(j.main[2].x, 0, zMain2), new Vector3(j.side[2].x, 0, zSide) };
        var list = new List<PersonFigure>();
        for (int i = 0; i < spots.Length; i++)
            list.Add(MakeLyingPerson(spots[i], i) ?? MakePerson(spots[i], body, head));
        return list;
    }

    static LeverInteractable Lever(Vector3 pos, float scale, string label = "LEVER")
    {
        LeverInteractable l = MakeLever(pos, Mat("LeverBase", new Color(0.25f, 0.25f, 0.28f)), Mat("LeverKnob", new Color(0.8f, 0.1f, 0.1f)));
        l.transform.localScale = Vector3.one * scale;
        TMP_Text t = l.GetComponentInChildren<TMP_Text>();
        if (t) { t.text = label; t.fontSizeMax = 2f * Mathf.Min(1f, scale + 0.2f); t.rectTransform.sizeDelta = new Vector2(1.2f, 0.25f); Localize(t, label.Replace("SWITCH", "VAIHDE"), label); }
        return l;
    }

    static TrolleyLevel LevelLogic(string id, TrolleyTrain train, LeverInteractable lever, List<PersonFigure> people, TMP_Text info, string intro, float startDelay)
    {
        TrolleyLevel lvl = new GameObject("TrolleyLevel").AddComponent<TrolleyLevel>();
        lvl.levelId = id;
        lvl.train = train;
        lvl.lever = lever;
        lvl.people = people.ToArray();
        lvl.infoText = info;
        lvl.introText = intro;
        lvl.startDelay = startDelay;
        return lvl;
    }

    static void OutdoorScene()
    {
        Sun(new Vector3(45, -40, 0), 1.1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.9f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 240f;
        Prim(PrimitiveType.Plane, "Ground", null, Vector3.zero, new Vector3(60, 1, 150), Mat("Grass", new Color(0.35f, 0.5f, 0.3f)));
    }

    // ---------------------------------------------------------------- Level 1: control room

    static void BuildLevelControlRoom()
    {
        Scene scene = NewScene(new Color(0.45f, 0.47f, 0.5f));
        Sun(new Vector3(60, 20, 0), 0.5f);

        Material wall = Mat("CR_Wall", new Color(0.55f, 0.57f, 0.6f));
        Material floor = Mat("CR_Floor", new Color(0.22f, 0.23f, 0.25f));
        Material desk = Mat("CR_Desk", new Color(0.3f, 0.32f, 0.36f));
        Material screenBlack = Mat("CR_Screen", new Color(0.02f, 0.03f, 0.04f));
        Material track = Mat("CR_TrackLine", new Color(0.55f, 0.6f, 0.6f));

        // Room
        Transform room = new GameObject("ControlRoom").transform;
        GameObject crFloor = Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, 0.5f), new Vector3(8, 0.1f, 8), floor);
        Walkable(crFloor);
        // keep teleports away from the walls (inner faces at x ±3.9, z -3.4 / 3.5), so your head is never in a wall
        TeleportArea crArea = crFloor.AddComponent<TeleportArea>();
        crArea.min = new Vector2(-3.15f, -2.65f);
        crArea.max = new Vector2(3.15f, 2.75f);
        Prim(PrimitiveType.Cube, "Ceiling", room, new Vector3(0, 3.3f, 0.5f), new Vector3(8, 0.1f, 8), wall);
        Prim(PrimitiveType.Cube, "WallFront", room, new Vector3(0, 1.65f, 3.6f), new Vector3(8, 3.3f, 0.2f), wall);
        Prim(PrimitiveType.Cube, "WallBack", room, new Vector3(0, 1.65f, -3.5f), new Vector3(8, 3.3f, 0.2f), wall);
        Prim(PrimitiveType.Cube, "WallLeft", room, new Vector3(-4f, 1.65f, 0.5f), new Vector3(0.2f, 3.3f, 8), wall);
        Prim(PrimitiveType.Cube, "WallRight", room, new Vector3(4f, 1.65f, 0.5f), new Vector3(0.2f, 3.3f, 8), wall);
        Light lamp = new GameObject("CeilingLight").AddComponent<Light>();
        lamp.type = LightType.Point; lamp.range = 9f; lamp.intensity = 1.2f; lamp.transform.position = new Vector3(0, 3f, 0.5f);

        // Desk with small monitors
        Prim(PrimitiveType.Cube, "Desk", room, new Vector3(0, 0.45f, 1.0f), new Vector3(3.0f, 0.9f, 0.8f), desk);
        foreach (float x in new[] { -0.9f, -0.15f })
        {
            Prim(PrimitiveType.Cube, "Monitor", room, new Vector3(x, 1.15f, 1.25f), new Vector3(0.6f, 0.4f, 0.04f), screenBlack);
            TextMeshPro mt = Text("MonitorText", room, new Vector3(x, 1.15f, 1.225f), new Vector2(0.55f, 0.35f),
                x < -0.5f ? "SIGNALS\nJ5  OK\nJ6  OK\n<color=#ff4040>J7  ALERT</color>" : "TRAIN 42\nspeed 43 km/h\n<color=#ff4040>BRAKES: FAIL</color>",
                new Color(0.3f, 1f, 0.4f), 0.4f);
            Localize(mt, x < -0.5f ? "OPASTIMET\nJ5  OK\nJ6  OK\n<color=#ff4040>J7  HÄLYTYS</color>" : "JUNA 42\nnopeus 43 km/h\n<color=#ff4040>JARRUT: VIKA</color>", mt.text);
            mt.alignment = TextAlignmentOptions.Left;
        }

        // Simulation (invisible): the real train and people, shown only as dots on the big screen
        Junction j = MakeJunction(0f, 3f, 330f, 55f, 40f, -80f);
        TrolleyTrain train = MakeTrolleyTrain(j, 12f, 0f);
        train.name = "Train (simulated)";
        var people = new List<PersonFigure>();
        foreach (Vector3 p in new[] { new Vector3(-3, 0, 10), new Vector3(-3, 0, 34), new Vector3(3, 0, 22) })   // spread out so the dots are visibly separate
        {
            PersonFigure pf = new GameObject("Person (simulated)").AddComponent<PersonFigure>();
            pf.transform.position = p;
            pf.renderers = new Renderer[0];
            people.Add(pf);
        }

        // Big monitor on the front wall
        Transform screen = new GameObject("BigScreen").transform;
        screen.position = new Vector3(0, 2.05f, 3.45f);
        Prim(PrimitiveType.Cube, "Panel", screen, new Vector3(0, 0, 0.02f), new Vector3(3.3f, 1.5f, 0.04f), screenBlack);
        ControlScreen cs = screen.gameObject.AddComponent<ControlScreen>();
        cs.train = train;
        cs.people = people.ToArray();
        cs.zStart = 330f; cs.zEnd = -80f; cs.xRange = 4f; cs.halfWidth = 1.45f; cs.halfHeight = 0.42f;

        ScreenLine(screen, cs.Map(j.approach[0]), cs.Map(j.Point), track);
        cs.mainLine = ScreenPolyline(screen, cs, j.main, Mat("CR_MainLine", Color.green));
        cs.sideLine = ScreenPolyline(screen, cs, j.side, Mat("CR_SideLine", Color.grey));
        TextMeshPro jl = Text("JunctionLabel", screen, cs.Map(j.Point) + new Vector3(0, 0.16f, -0.01f), new Vector2(0.6f, 0.12f), "J7", Color.white, 0.6f);
        Text("MainLabel", screen, cs.Map(j.main[2]) + new Vector3(-0.15f, -0.1f, -0.01f), new Vector2(0.5f, 0.12f), "MAIN", Color.white, 0.5f).gameObject.name = "MainLabel";
        Localize(screen.Find("MainLabel").GetComponent<TMP_Text>(), "PÄÄ", "MAIN");
        Text("SideLabel", screen, cs.Map(j.side[2]) + new Vector3(-0.15f, 0.1f, -0.01f), new Vector2(0.5f, 0.12f), "SIDE", Color.white, 0.5f).gameObject.name = "SideLabel";
        Localize(screen.Find("SideLabel").GetComponent<TMP_Text>(), "SIVU", "SIDE");

        var markers = new List<Renderer>();
        for (int i = 0; i < people.Count; i++)
        {
            GameObject dot = Prim(PrimitiveType.Cylinder, "PersonDot", screen, cs.Map(people[i].transform.position) + new Vector3(0, 0, -0.02f),
                                  new Vector3(0.07f, 0.01f, 0.07f), Mat("CR_Dot" + i, Color.red), rot: Quaternion.Euler(90, 0, 0));
            markers.Add(dot.GetComponent<Renderer>());
        }
        cs.personMarkers = markers.ToArray();
        GameObject tm = Prim(PrimitiveType.Cube, "TrainMarker", screen, cs.Map(j.approach[0]), new Vector3(0.09f, 0.05f, 0.01f), Mat("CR_Train", new Color(1f, 0.85f, 0.1f)));
        cs.trainMarker = tm.transform;
        cs.trainMarkerRenderer = tm.GetComponent<Renderer>();
        cs.statusText = Text("Status", screen, new Vector3(0, 0.6f, -0.01f), new Vector2(3.1f, 0.18f), "", Color.white, 0.8f);

        // Subtitles panel under the screen
        Prim(PrimitiveType.Cube, "SubtitlePanel", room, new Vector3(0, 0.95f + 0.05f, 3.47f), new Vector3(3.3f, 0.5f, 0.02f), screenBlack);
        TextMeshPro subs = Text("Subtitles", room, new Vector3(0, 1.0f, 3.44f), new Vector2(3.1f, 0.45f), "", new Color(1f, 0.9f, 0.6f), 1.2f);

        // Lever on the desk (to the right)
        LeverInteractable lever = Lever(new Vector3(0.75f, 0.9f, 0.95f), 0.55f, "SWITCH J7");
        cs.lever = lever;

        TrolleyLevel lvl = LevelLogic(Level1Scene, train, lever, people, null, "", 0f);
        lvl.subtitleText = subs;
        lvl.subtitles = new[]
        {
            "<b>Radio:</b> Control centre, emergency!",
            "<b>Radio:</b> Train 42 has lost its brakes and cannot stop.",
            "<b>Radio:</b> It is heading for junction 7.",
            "<b>Radio:</b> Two workers are trapped on the main track.",
            "<b>Radio:</b> One worker is on the side track.",
            "<b>Radio:</b> Use the lever on your desk to switch the junction. Decide now!",
        };
        lvl.subtitlesFi = new[]
        {
            "<b>Radio:</b> Ohjauskeskus, hätätilanne!",
            "<b>Radio:</b> Junan 42 jarrut ovat pettäneet, eikä se pysty pysähtymään.",
            "<b>Radio:</b> Juna on matkalla kohti vaihdetta 7.",
            "<b>Radio:</b> Pääraiteella on kaksi työntekijää jumissa.",
            "<b>Radio:</b> Sivuraiteella on yksi työntekijä.",
            "<b>Radio:</b> Käännä vaihde pöydälläsi olevalla vivulla. Päätä nyt!",
        };
        lvl.subtitleTimes = new[] { 0f, 2.4f, 6.0f, 8.4f, 11.3f, 13.5f };

        AudioSource radio = new GameObject("RadioAudio").AddComponent<AudioSource>();
        radio.playOnAwake = false; radio.volume = 0.6f;
        AudioSource alarm = new GameObject("AlarmAudio").AddComponent<AudioSource>();
        alarm.playOnAwake = false; alarm.volume = 0.25f;
        lvl.radio = radio;
        lvl.alarm = alarm;
        AudioClip voiceClip = FindAudio("Announcement");
        if (voiceClip != null)
        {
            AudioSource voice = new GameObject("Announcement").AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.clip = voiceClip;
            lvl.voice = voice;
        }

        Reflection(lvl, Rig(new Vector3(0, 0, -0.1f)), 1);
        EditorSceneManager.SaveScene(scene, LevelPath(Level1Scene));
    }

    static Renderer[] ScreenPolyline(Transform screen, ControlScreen cs, Vector3[] pts, Material m)
    {
        var list = new List<Renderer>();
        for (int i = 0; i < pts.Length - 1; i++)
            list.Add(ScreenLine(screen, cs.Map(pts[i]), cs.Map(pts[i + 1]), m));
        return list.ToArray();
    }

    static Renderer ScreenLine(Transform screen, Vector3 a, Vector3 b, Material m)
    {
        Vector3 d = b - a;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        GameObject line = Prim(PrimitiveType.Cube, "Line", screen, (a + b) / 2, new Vector3(d.magnitude + 0.03f, 0.03f, 0.01f), m,
                               rot: Quaternion.Euler(0, 0, angle));
        return line.GetComponent<Renderer>();
    }

    static AudioClip FindAudio(string name)
    {
        foreach (string ext in new[] { ".wav", ".aiff", ".aif", ".mp3", ".m4a" })
        {
            var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + name + ext);
            if (c != null) return c;
        }
        return null;
    }

    // ---------------------------------------------------------------- Level 2: on the platform

    /// Station hall with the trolley junction on tracks 2 (main, x 5.3) and 3 (side, x 9.3).
    static Junction StationLevelBase(out Scene scene, float zStart, bool walkable)
    {
        scene = StationSceneBase(out Transform env, walkable);
        BuildLongTrack("Track -9.3", -9.3f, -WorldHalfLength, WorldHalfLength, 75f);
        BuildLongTrack("Track -5.3", -5.3f, -WorldHalfLength, WorldHalfLength, 75f);
        Junction j = MakeJunction(7.3f, 2f, zStart, 72f, 60f, -WorldHalfLength + 10f);
        BuildJunctionTracks(j, 75f);
        foreach (DepartureBoard db in env.GetComponentsInChildren<DepartureBoard>())
        {
            db.fixedStatus = "<color=#ff4040>DANGER – clear tracks 2 and 3 immediately!</color>";
            db.fixedStatusFi = "<color=#ff4040>VAARA – poistukaa heti raiteilta 2 ja 3!</color>";
        }
        FinishStationStatics(env);
        return j;
    }

    static void BuildLevelPlatform()
    {
        Junction j = StationLevelBase(out Scene scene, 330f, true);   // starts far out: more time to think

        TrolleyTrain train = MakeTrolleyTrain(j, 18f, 0f, "train-electric-city-a", "train-electric-city-b", "train-electric-city-c");
        var people = PeopleOnBranches(j, 7f, 9.5f, 8.2f);
        LeverInteractable lever = Lever(new Vector3(2.4f, PlatformHeight, 1.4f), 1.25f, "SWITCH");

        BuildTravellers(new List<(float, int, float, bool)>
        {
            (0f, 5, PlatformHalfWidth, true),
            (14.6f, 4, 14.6f - PlatformHalfWidth, true),
            (-14.6f, 3, -14.6f + PlatformHalfWidth, false),
        });

        TextMeshPro info = InfoBooth(null, new Vector3(-2f, PlatformHeight, 5.2f), new Vector3(0, PlatformHeight, 0), 2.4f, 1.2f, 1.1f, 2f);
        TrolleyLevel lvl = LevelLogic(Level2Scene, train, lever, people, info,
            "Brake failure! The train coming in on track 2 cannot stop.\nThe lever switches it to track 3.", 7f);
        lvl.introTextFi = "Jarruvika! Raiteelle 2 saapuva juna ei pysty pysähtymään.\nVipu kääntää sen raiteelle 3.";
        lvl.scaresBystanders = true;
        lvl.blood = MakeBlood();

        Reflection(lvl, Rig(new Vector3(0, PlatformHeight, 0)), 2);
        EditorSceneManager.SaveScene(scene, LevelPath(Level2Scene));
    }

    // ---------------------------------------------------------------- Level 3: in the driver's cab

    static void BuildLevelCab()
    {
        Junction j = StationLevelBase(out Scene scene, 290f, false);   // no walking inside the moving cab

        TrolleyTrain train = MakeTrolleyTrain(j, 12f, 3f);
        var people = PeopleOnBranches(j, 9f, 12f, 10.5f);

        // Cab around the player (local +Z = driving direction, pivot = front of the train at rail height)
        Transform cab = new GameObject("Cab").transform;
        cab.SetParent(train.transform, false);
        Material shell = Mat("CabShell", new Color(0.75f, 0.12f, 0.1f));
        Material inner = Mat("CabInner", new Color(0.35f, 0.37f, 0.4f));
        Material dash = Mat("CabDash", new Color(0.15f, 0.16f, 0.18f));
        Prim(PrimitiveType.Cube, "Nose", cab, new Vector3(0, 0.55f, -0.1f), new Vector3(2.9f, 0.9f, 0.6f), shell);
        Prim(PrimitiveType.Cube, "Floor", cab, new Vector3(0, 0.9f, -1.6f), new Vector3(2.8f, 0.2f, 3.2f), inner);
        Prim(PrimitiveType.Cube, "Dashboard", cab, new Vector3(0, 1.45f, -0.4f), new Vector3(2.6f, 0.9f, 0.5f), dash);
        Prim(PrimitiveType.Cube, "Roof", cab, new Vector3(0, 3.35f, -1.6f), new Vector3(2.9f, 0.12f, 3.4f), shell);
        Prim(PrimitiveType.Cube, "WindowTop", cab, new Vector3(0, 3.2f, -0.15f), new Vector3(2.9f, 0.2f, 0.15f), shell);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Cube, "SideLower", cab, new Vector3(s * 1.4f, 1.45f, -1.6f), new Vector3(0.1f, 1.0f, 3.2f), shell);
            Prim(PrimitiveType.Cube, "PillarFront", cab, new Vector3(s * 1.35f, 2.55f, -0.15f), new Vector3(0.15f, 1.3f, 0.15f), shell);
            Prim(PrimitiveType.Cube, "PillarBack", cab, new Vector3(s * 1.4f, 2.55f, -3.1f), new Vector3(0.12f, 1.3f, 0.12f), shell);
        }
        Prim(PrimitiveType.Cube, "BackWall", cab, new Vector3(0, 2.1f, -3.2f), new Vector3(2.8f, 2.4f, 0.1f), inner);
        CabDetails(cab, train);

        LeverInteractable lever = Lever(Vector3.zero, 0.42f, "SWITCH");
        lever.transform.SetParent(cab, false);
        lever.transform.localPosition = new Vector3(0.6f, 1.9f, -0.5f);

        // driver information display: a framed monitor on an arm at the top of the windscreen, tilted towards the driver
        Transform disp = new GameObject("InfoDisplay").transform;
        disp.SetParent(cab, false);
        disp.localPosition = new Vector3(-0.55f, 2.93f, -0.5f);
        disp.localRotation = Quaternion.Euler(-10f, -25f, 0f);   // turned and tilted towards the driver
        Material bezel = Mat("DisplayBezel", new Color(0.12f, 0.12f, 0.13f));
        Prim(PrimitiveType.Cube, "Arm", cab, new Vector3(-0.55f, 3.17f, -0.45f), new Vector3(0.05f, 0.3f, 0.05f), bezel);
        Prim(PrimitiveType.Cube, "Bezel", disp, new Vector3(0, 0, 0.02f), new Vector3(0.98f, 0.5f, 0.05f), bezel);
        Prim(PrimitiveType.Cube, "Screen", disp, new Vector3(0, -0.02f, -0.006f), new Vector3(0.92f, 0.4f, 0.01f), Mat("DisplayScreen", new Color(0.03f, 0.06f, 0.1f)));
        Prim(PrimitiveType.Cube, "Header", disp, new Vector3(0, 0.205f, -0.006f), new Vector3(0.92f, 0.05f, 0.012f), Mat("DisplayHeader", new Color(0.75f, 0.1f, 0.08f)));
        TextMeshPro hdr = Text("HeaderText", disp, new Vector3(0, 0.205f, -0.014f), new Vector2(0.88f, 0.045f), "<b>DRIVER INFORMATION</b>", Color.white, 0.3f);
        Localize(hdr, "<b>KULJETTAJAN TIEDOT</b>", "<b>DRIVER INFORMATION</b>");
        hdr.alignment = TextAlignmentOptions.Left;
        TextMeshPro info = Text("InfoText", disp, new Vector3(0, -0.02f, -0.014f), new Vector2(0.86f, 0.36f), "", new Color(0.85f, 0.95f, 1f), 0.42f);
        info.alignment = TextAlignmentOptions.Left;

        BuildTravellers(new List<(float, int, float, bool)>
        {
            (0f, 5, PlatformHalfWidth, true),
            (14.6f, 4, 14.6f - PlatformHalfWidth, true),
            (-14.6f, 3, -14.6f + PlatformHalfWidth, false),
        });

        TrolleyLevel lvl = LevelLogic(Level3Scene, train, lever, people, info,
            "You are driving train 42 into the station.\n<color=#ff6050><b>The brakes have failed!</b></color>\nThe SWITCH lever on your desk sends the train to track 3.", 7f);
        lvl.introTextFi = "Ajat junaa 42 asemalle.\n<color=#ff6050><b>Jarrut ovat pettäneet!</b></color>\nPöydälläsi oleva VAIHDE-vipu ohjaa junan raiteelle 3.";
        lvl.scaresBystanders = true;
        lvl.playerRidesTrain = true;
        lvl.blood = MakeBlood();

        Transform player = Rig(Vector3.zero);
        player.SetParent(cab, false);
        player.localPosition = new Vector3(0, 1.0f + EyeHeight, -1.6f);
        player.localRotation = Quaternion.identity;
        // smaller and lower, so the menu fits under the cab roof
        FloatingMenuFollow menu = player.GetComponentInChildren<FloatingMenuFollow>();
        menu.offset = new Vector3(0f, 0f, -0.85f);   // behind you inside the cab: keeps the windscreen and the info display free
        menu.follow = 1000f;   // the cab moves fast: no lag, or the menu trails behind
        menu.transform.localScale = Vector3.one * 0.6f;

        Reflection(lvl, player, 3);
        EditorSceneManager.SaveScene(scene, LevelPath(Level3Scene));
    }

    /// Extra controls on the driver's desk: speedometer, blinking warning lights, rows of switches, horn and emergency brake.
    static void CabDetails(Transform cab, TrolleyTrain train)
    {
        Material panel = Mat("CabPanel", new Color(0.08f, 0.09f, 0.1f));
        Material metal = Mat("CabMetal", new Color(0.55f, 0.56f, 0.58f));
        Color[] colors = { new Color(0.1f, 0.7f, 0.2f), new Color(0.9f, 0.75f, 0.1f), new Color(0.15f, 0.35f, 0.9f), new Color(0.85f, 0.85f, 0.85f), new Color(0.9f, 0.4f, 0.1f) };
        Quaternion tilt = Quaternion.Euler(60, 0, 0);

        // speedometer
        Vector3 sp = new Vector3(-0.75f, 1.93f, -0.42f);
        Prim(PrimitiveType.Cube, "SpeedPanel", cab, sp, new Vector3(0.42f, 0.22f, 0.01f), panel, rot: tilt);
        TextMeshPro speed = Text("Speed", cab, sp + tilt * (Vector3.back * 0.008f + Vector3.up * 0.035f), new Vector2(0.4f, 0.2f), "0 km/h", new Color(0.3f, 1f, 0.5f), 0.6f);
        speed.transform.localRotation = tilt;
        Speedometer sm = cab.gameObject.AddComponent<Speedometer>();
        sm.train = train;
        sm.text = speed;

        // warning lights along the top of the desk
        for (int i = 0; i < 5; i++)
        {
            Color c = i % 2 == 0 ? new Color(1f, 0.1f, 0.05f) : new Color(1f, 0.75f, 0.1f);
            Vector3 p = new Vector3(-1.1f + i * 0.14f, 1.92f, -0.2f);
            Prim(PrimitiveType.Cylinder, "LightBase", cab, p, new Vector3(0.07f, 0.01f, 0.07f), panel);
            GameObject lamp = Prim(PrimitiveType.Sphere, "Lamp", cab, p + Vector3.up * 0.015f, new Vector3(0.05f, 0.03f, 0.05f), GlowMat("CabLamp" + i, c));
            BlinkLight bl = lamp.AddComponent<BlinkLight>();
            bl.lamp = lamp.GetComponent<Renderer>();
            bl.period = 0.5f + i * 0.12f;
            bl.offset = i * 0.21f;
        }

        // rows of small switches (decoration)
        for (int row = 0; row < 1; row++)   // one row, so nothing pokes through the speed display
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = new Vector3(-1.2f + i * 0.13f, 1.905f, -0.6f);
                Prim(PrimitiveType.Cube, "SwitchBase", cab, p, new Vector3(0.08f, 0.012f, 0.06f), panel);
                Prim(PrimitiveType.Cube, "Switch", cab, p + new Vector3(0, 0.02f, 0), new Vector3(0.025f, 0.035f, 0.02f), Mat("CabSwitch" + ((i + row) % colors.Length), colors[(i + row) % colors.Length]),
                     rot: Quaternion.Euler((i + row) % 2 == 0 ? 25f : -25f, 0, 0));
            }

        // status screen on the right
        Vector3 rp = new Vector3(1.0f, 1.97f, -0.3f);
        Prim(PrimitiveType.Cube, "RightScreen", cab, rp, new Vector3(0.45f, 0.26f, 0.01f), panel, rot: tilt);
        TextMeshPro status = Text("RightStatus", cab, rp + tilt * Vector3.back * 0.008f, new Vector2(0.42f, 0.25f),
            "LINE 42\nSIGNAL J7: <color=#ff4040>!</color>\nDOORS: CLOSED", new Color(0.4f, 0.9f, 1f), 0.35f);
        Localize(status, "LINJA 42\nOPASTIN J7: <color=#ff4040>!</color>\nOVET: KIINNI", "LINE 42\nSIGNAL J7: <color=#ff4040>!</color>\nDOORS: CLOSED");
        status.transform.localRotation = tilt;
        status.alignment = TextAlignmentOptions.Left;

        // brake status screen right behind the emergency brake: dark until you press the button
        Vector3 bp = new Vector3(0.12f, 1.99f, -0.3f);
        Prim(PrimitiveType.Cube, "BrakeScreenFrame", cab, bp, new Vector3(0.46f, 0.25f, 0.012f), Mat("CabPanelFrame", new Color(0.3f, 0.31f, 0.33f)), rot: tilt);
        GameObject bscreen = Prim(PrimitiveType.Cube, "BrakeScreen", cab, bp + tilt * Vector3.back * 0.004f, new Vector3(0.42f, 0.21f, 0.01f), Mat("BrakeScreenOff", new Color(0.02f, 0.03f, 0.04f)), rot: tilt);
        TextMeshPro brakeText = Text("BrakeText", cab, bp + tilt * Vector3.back * 0.011f, new Vector2(0.4f, 0.19f), "<color=#5a6a70>BRAKE SYSTEM</color>", Color.white, 0.45f);
        Localize(brakeText, "<color=#5a6a70>JARRUJÄRJESTELMÄ</color>", "<color=#5a6a70>BRAKE SYSTEM</color>");
        brakeText.transform.localRotation = tilt;
        brakeText.fontStyle = FontStyles.Bold;

        // working buttons: horn (left) and emergency brake (centre, red mushroom on a yellow collar)
        CabButtonAt(cab, "HornButton", new Vector3(-0.45f, 1.92f, -0.58f), 0.12f, new Color(0.95f, 0.8f, 0.1f), "HORN", CabButton.Kind.Horn, train.horn, null);
        CabButtonAt(cab, "EmergencyBrake", new Vector3(0.12f, 1.92f, -0.56f), 0.15f, new Color(0.85f, 0.05f, 0.05f), "EMERGENCY\nBRAKE", CabButton.Kind.Brake, null, brakeText);
        Prim(PrimitiveType.Cylinder, "BrakeCollar", cab, new Vector3(0.12f, 1.915f, -0.56f), new Vector3(0.24f, 0.012f, 0.24f), Mat("BrakeCollar", new Color(0.95f, 0.8f, 0.05f)));
        cab.Find("EmergencyBrake").GetComponent<CabButton>().screen = bscreen.GetComponent<Renderer>();
        // throttle handle (decoration)
        Prim(PrimitiveType.Cube, "ThrottleSlot", cab, new Vector3(-0.17f, 1.905f, -0.5f), new Vector3(0.06f, 0.01f, 0.25f), panel);
        Prim(PrimitiveType.Cylinder, "Throttle", cab, new Vector3(-0.17f, 2.0f, -0.42f), new Vector3(0.03f, 0.1f, 0.03f), metal, rot: Quaternion.Euler(-20, 0, 0));
        Prim(PrimitiveType.Sphere, "ThrottleKnob", cab, new Vector3(-0.17f, 2.09f, -0.45f), new Vector3(0.06f, 0.06f, 0.06f), panel);
    }

    static void CabButtonAt(Transform cab, string name, Vector3 pos, float size, Color color, string label, CabButton.Kind kind, AudioSource horn, TMP_Text display)
    {
        GameObject b = new GameObject(name);
        b.transform.SetParent(cab, false);
        b.transform.localPosition = pos;
        Prim(PrimitiveType.Cylinder, "Ring", b.transform, Vector3.zero, new Vector3(size * 1.3f, 0.01f, size * 1.3f), Mat("CabPanel", new Color(0.08f, 0.09f, 0.1f)));
        GameObject cap = Prim(PrimitiveType.Cylinder, "Cap", b.transform, new Vector3(0, 0.035f, 0), new Vector3(size, 0.03f, size), Mat("CabButton_" + name, color));
        TextMeshPro t = Text("Label", b.transform, new Vector3(0, 0.005f, -size * 0.95f), new Vector2(0.3f, 0.07f), label, Color.white, 0.3f);
        t.transform.localRotation = Quaternion.Euler(60, 0, 0);
        BoxCollider bc = b.AddComponent<BoxCollider>();
        bc.size = new Vector3(size * 1.6f, 0.14f, size * 1.6f);
        bc.center = new Vector3(0, 0.04f, 0);
        CabButton cb = b.AddComponent<CabButton>();
        cb.kind = kind;
        cb.horn = horn;
        cb.display = display;
        cb.cap = cap.GetComponent<Renderer>();
        cb.interactModeOverride = InteractMode.Press;
        Localize(t, label == "HORN" ? "TORVI" : label == "EMERGENCY\nBRAKE" ? "HÄTÄ-\nJARRU" : label, label);
    }

    static Material GlowMat(string name, Color c)
    {
        Material m = Mat(name, c);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c * 1.5f);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        return m;
    }

    // ---------------------------------------------------------------- reflection after each level

    static readonly string[] ReflectionTexts =
    {
        "Why did you make that decision?\nWould it be different if you had seen the people lying on the tracks?\n\nTalk about it with your class and continue to the next level when you are finished.",
        "What was different from level 1? Did you make another choice?\nWould it be different if you were even more involved?\n\nThink about it, talk about it with your class and then continue to the next level.",
        "Did something change now? Did you make a different choice than before?\n\nThink about it and continue to the next level.",
        "Did it make a difference now that it was about YOU?\n\nThink about it.",
    };

    static readonly string[] ReflectionTextsFi =
    {
        "Miksi teit tuon päätöksen?\nOlisiko se ollut erilainen, jos olisit nähnyt raiteilla makaavat ihmiset?\n\nKeskustelkaa siitä luokassa ja jatka seuraavalle tasolle, kun olette valmiita.",
        "Mikä oli erilaista kuin tasolla 1? Teitkö erilaisen valinnan?\nOlisiko se erilainen, jos olisit vielä enemmän mukana tapahtumissa?\n\nMieti sitä, keskustelkaa luokassa ja jatka sitten seuraavalle tasolle.",
        "Muuttuiko nyt jokin? Teitkö erilaisen valinnan kuin aiemmin?\n\nMieti sitä ja jatka seuraavalle tasolle.",
        "Oliko sillä merkitystä, että nyt kyse oli SINUSTA?\n\nMieti sitä.",
    };

    static void Reflection(TrolleyLevel lvl, Transform player, int level)
    {
        InstructionOverlay o = InstructionScreen(player, "Reflection" + level, "Taso " + level + " – mieti hetki", "Level " + level + " – think about it",
                                                 ReflectionTextsFi[level - 1], ReflectionTexts[level - 1], null, false);
        lvl.reflectionFi = ReflectionTextsFi[level - 1];
        lvl.reflectionEn = ReflectionTexts[level - 1];
        TMP_Text label = o.okButton.GetComponentInChildren<TMP_Text>();
        if (label) Localize(label, "Takaisin tason valintaan", "Back to level select");
        WidenButton(o.okButton, 1.25f);
        lvl.reflection = o;
        lvl.nextScene = StationScene;   // always back to the level select
    }

    /// Makes a MakeMenuButton wider (face, label and collider), without stretching the text.
    static void WidenButton(MenuButton b, float width)
    {
        Transform face = b.face.transform;
        face.localScale = new Vector3(width, face.localScale.y, face.localScale.z);
        BoxCollider bc = b.GetComponent<BoxCollider>();
        bc.size = new Vector3(width, bc.size.y, bc.size.z);
        TMP_Text label = b.GetComponentInChildren<TMP_Text>();
        if (label) label.rectTransform.sizeDelta = new Vector2(width * 0.9f, label.rectTransform.sizeDelta.y);
    }

    /// Level 4: big red arrows above the two tracks show where the train will go (they follow the lever).
    static void LanePointers(Junction j, LeverInteractable lever)
    {
        Material red = GlowMat("LanePointerRed", new Color(1f, 0.08f, 0.05f));
        Transform root = new GameObject("LanePointers").transform;
        LanePointer lp = root.gameObject.AddComponent<LanePointer>();
        lp.lever = lever;
        Transform Make(string name, float x)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = new Vector3(x, 3.6f, 18f);
            t.localScale = Vector3.one * 5f;
            GameObject m = new GameObject("Arrow");
            m.transform.SetParent(t, false);
            m.AddComponent<MeshFilter>().sharedMesh = ArrowMesh();
            m.AddComponent<MeshRenderer>().sharedMaterial = red;
            // a second one closer to you, so you see it when looking at the train and at your own track
            return t;
        }
        lp.mainPointer = Make("Pointer main track", j.main[2].x);
        lp.sidePointer = Make("Pointer side track", j.side[2].x);
    }

    // ---------------------------------------------------------------- Level 4: on the track yourself

    const float LyingEyeHeight = 0.42f;

    /// Your own body lying on the sleepers (seen when you look down towards your feet).
    static void LyingBody(Vector3 me)
    {
        Transform b = new GameObject("MyBody").transform;
        b.position = me;
        Material jeans = Mat("MyJeans", new Color(0.2f, 0.27f, 0.42f)); jeans.SetFloat("_Glossiness", 0.05f);
        Material jacket = Mat("MyJacket", new Color(0.32f, 0.36f, 0.3f)); jacket.SetFloat("_Glossiness", 0.05f);
        Material shoe = Mat("MyShoes", new Color(0.12f, 0.1f, 0.09f));
        // head at z = 0, feet towards +z (towards the train): looking along the track you look down your own body
        Prim(PrimitiveType.Capsule, "Torso", b, new Vector3(0, 0.2f, 0.55f), new Vector3(0.38f, 0.3f, 0.12f), jacket, rot: Quaternion.Euler(90, 0, 0));
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Capsule, "Leg", b, new Vector3(s * 0.1f, 0.2f, 1.25f), new Vector3(0.12f, 0.45f, 0.11f), jeans, rot: Quaternion.Euler(90, s * 3f, 0));
            Prim(PrimitiveType.Cube, "Shoe", b, new Vector3(s * 0.11f, 0.25f, 1.72f), new Vector3(0.1f, 0.13f, 0.07f), shoe, rot: Quaternion.Euler(-10, s * 12f, 0));
        }
    }

    static void BuildLevelOnTrack()
    {
        Junction j = StationLevelBase(out Scene scene, 270f, false);

        TrolleyTrain train = MakeTrolleyTrain(j, 16f, 0f, "train-locomotive-a", "train-carriage-box", "train-carriage-container-red");
        var people = PeopleOnBranches(j, -0.8f, 1.4f, 999f);
        // no stranger on the side track – the player stands there
        Object.DestroyImmediate(people[2].gameObject);
        people.RemoveAt(2);

        Vector3 me = new Vector3(j.side[2].x, 0f, 0f);
        PersonFigure playerFigure = new GameObject("Player (hit check)").AddComponent<PersonFigure>();
        playerFigure.transform.position = me;
        playerFigure.renderers = new Renderer[0];

        // you lie on the sleepers (no walking); the lever stands right next to you
        LeverInteractable lever = Lever(new Vector3(me.x + 1.15f, 0f, 0.7f), 1.25f, "SWITCH");
        foreach (TMP_Text lt in lever.GetComponentsInChildren<TMP_Text>()) Object.DestroyImmediate(lt.gameObject);   // no floating label

        BuildTravellers(new List<(float, int, float, bool)>
        {
            (0f, 4, PlatformHalfWidth, true),
            (14.6f, 4, 14.6f - PlatformHalfWidth, true),
            (-14.6f, 3, -14.6f + PlatformHalfWidth, false),
        });

        TextMeshPro info = InfoBooth(null, new Vector3(12.6f, PlatformHeight, 6f), me, 2.6f, 1.3f, 1.0f, 2.2f);
        TrolleyLevel lvl = LevelLogic(Level4Scene, train, lever, people, info,
            "You are lying on track 3.\nA runaway train is heading for the two people on track 2.\nIf you pull the lever, it switches to YOUR track.", 7f);
        lvl.introTextFi = "Makaat raiteella 3.\nKarannut juna on matkalla kohti kahta ihmistä raiteella 2.\nJos vedät vipua, juna kääntyy SINUN raiteellesi.";
        lvl.playerFigure = playerFigure;
        lvl.scaresBystanders = true;
        lvl.blood = MakeBlood();

        lvl.playerFigureFollowsCamera = false;
        Transform player = Rig(me + Vector3.up * 0.16f);
        player.position = me + Vector3.up * LyingEyeHeight;   // eyes just above the rails: you are lying on the track
        LyingBody(me);
        LanePointers(j, lever);
        FloatingMenuFollow lyingMenu = player.GetComponentInChildren<FloatingMenuFollow>();
        if (lyingMenu) lyingMenu.offset = new Vector3(0f, 0.35f, -1.4f);   // lying low: lift it a bit so it isn't in the gravel
        Reflection(lvl, player, 4);
        EditorSceneManager.SaveScene(scene, LevelPath(Level4Scene));
    }
}
