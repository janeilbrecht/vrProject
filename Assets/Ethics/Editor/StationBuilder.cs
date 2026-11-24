using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// The train station hub: a large train shed with an arched glass roof, a sandstone station building
/// along one side (loosely inspired by Nuremberg Hbf), three island platforms, four tracks,
/// travellers walking around, and a train that keeps arriving next to the player.
/// Layout (x across the tracks, z along them, player at the origin on the middle platform):
///   wall -21 | P2 (-14.6) | track -9.3 | track -5.3 | P1 (0) | track +5.3 (arrivals) | track +9.3 | P3 (14.6) | wall +21
/// </summary>
public static partial class EthicsSceneBuilder
{
    const float ShedHalfWidth = 21f;
    const float ShedHalfLength = 66f;
    const float WallHeight = 7f;
    const float ArchRise = 11f;
    const float PlatformHeight = 0.8f;
    const float PlatformHalfWidth = 3.5f;
    const float ArrivalTrackX = 5.3f;
    const float WorldHalfLength = 700f;   // tracks and town run this far in both directions (fog hides the ends)
    const int SleepersPerStrip = 111;
    const float SleeperStripLength = SleepersPerStrip * 0.9f;

    /// 111 sleepers (2.2 x 0.08 x 0.25 m, every 0.9 m along +Z) in one mesh.
    static Mesh SleeperStripMesh()
    {
        const string path = Root + "/Meshes/SleeperStrip100.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(Root + "/Meshes");
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        Vector3 half = new Vector3(1.1f, 0.04f, 0.125f);
        for (int i = 0; i < SleepersPerStrip; i++)
        {
            Vector3 c = new Vector3(0, 0, i * 0.9f + 0.45f);
            foreach (Vector3 d in dirs)
            {
                Vector3 a = d.y != 0 ? Vector3.right : Vector3.up;
                Vector3 b = Vector3.Cross(d, a);
                int s = v.Count;
                Vector3 fc = c + Vector3.Scale(d, half);
                Vector3 ea = Vector3.Scale(a, half), eb = Vector3.Scale(b, half);
                v.Add(fc - ea - eb); v.Add(fc + ea - eb); v.Add(fc + ea + eb); v.Add(fc - ea + eb);
                for (int k = 0; k < 4; k++) n.Add(d);
                t.AddRange(new[] { s, s + 2, s + 1, s, s + 3, s + 2 });
            }
        }
        m = new Mesh { name = "SleeperStrip" };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0);
        // make sure the faces point outwards (winding from the normal)
        int[] tri = m.triangles;
        for (int i = 0; i < tri.Length; i += 3)
        {
            Vector3 fn = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]);
            if (Vector3.Dot(fn, n[tri[i]]) < 0) { int tmp = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = tmp; }
        }
        m.triangles = tri;
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
    const string PeopleDir = Root + "/People";
    const string AnimDir = Root + "/Animations/";
    const string NpcControllerPath = AnimDir + "StationNPC.controller";

    static Material sandstone, sandstoneDark, steel, glass, windowGlass, brick, platformMat, trackBed, white, signBlue, black;

    static void BuildStation()
    {
        Scene scene = StationSceneBase(out Transform env);
        BuildTracks();
        FinishStationStatics(env);

        // Parked train on the other side of the player
        GameObject parked = MakeTrain("ParkedTrain", "train-locomotive-passenger-a", "train-carriage-wood", "train-carriage-wood");
        parked.transform.SetPositionAndRotation(new Vector3(-9.3f, RailTop, -30f), Quaternion.LookRotation(Vector3.back));

        BuildArrivingTrain();   // trains pass through; nobody is on the tracks, so nobody gets scared
        BuildTravellers(new List<(float, int, float, bool)>
        {
            (0f, 7, PlatformHalfWidth, false),
            (-14.6f, 4, -14.6f + PlatformHalfWidth, false),
            (14.6f, 4, 14.6f - PlatformHalfWidth, false),
        });

        // Level select board (40° to the right, as before)
        Transform menu = new GameObject("LevelMenu").transform;
        PlaceToSide(menu, PlatformHeight + 1.75f, 3.2f);
        menu.gameObject.AddComponent<FacePlayer>();   // keeps facing you while you walk around
        MakeBirds(null, 6, new Vector3(0, 0, 0), 30f, 45f, false);
        Prim(PrimitiveType.Cube, "Board", menu, new Vector3(0, 0, 0.06f), new Vector3(3.1f, 3.1f, 0.05f), boardMat, true);
        LText("Title", menu, new Vector3(0, 1.85f, 0), new Vector2(3.2f, 0.45f), "Rautatieasema – valitse taso", "Trolley Station – choose a level", Color.white, 3f);
        var titles = new List<string>(LevelTitles);
        var scenes = new List<string>(LevelSceneNames);
        while (titles.Count < 9) { titles.Add("Level " + (titles.Count + 1) + "\nlocked"); scenes.Add(null); }
        Grid(menu, titles.ToArray(), scenes.ToArray());
        for (int i = 0; i < 9; i++)
        {
            Transform tile = menu.Find("Tile " + (i + 1));
            string fi = i < LevelTitlesFi.Length ? LevelTitlesFi[i] : "Taso " + (i + 1) + "\nlukittu";
            if (tile) LocalizeLabel(tile, fi, titles[i]);
        }
        Tile(menu, "Back", new Vector3(-2.3f, -1.0f, 0), 0.6f, "Back to\nclassroom", currentClassroom);
        LocalizeLabel(menu.Find("Back"), "Takaisin\nluokkaan", "Back to\nclassroom");
        MenuButton learn = MakeMenuButton(menu, "LearnMore", new Vector3(-2.35f, 0.25f, 0), "Learn more\nabout this\ntopic", Mat("LearnButton", new Color(0.15f, 0.42f, 0.3f)), MenuButton.Action.Custom, null, 0.85f);
        learn.normalColor = new Color(0.15f, 0.42f, 0.3f);
        learn.hoverColor = new Color(0.3f, 0.75f, 0.5f);
        LocalizeLabel(learn, "Lue lisää\naiheesta", "Learn more\nabout this\ntopic");
        MenuButton help = MakeMenuButton(menu, "InstructionsButton", new Vector3(0, -1.9f, 0), "Instructions", Mat("HelpButton", new Color(0.45f, 0.12f, 0.1f)), MenuButton.Action.Custom, null, 1.1f);
        help.normalColor = new Color(0.45f, 0.12f, 0.1f);
        help.hoverColor = new Color(0.85f, 0.3f, 0.2f);
        LocalizeLabel(help, "Ohjeet", "Instructions");

        Transform player = Rig(new Vector3(0, PlatformHeight, 0));
        InstructionScreen(player, "Trolley", "Raitiovaunuongelma", "The Trolley Problem",
            "Onko yksi elämä arvokkaampi kuin kaksi? Saako jonkun tappaa, jos sillä pelastaa useampia? Riippuuko se tilanteesta?\n\n" +
            "Seuraavissa tilanteissa sinä päätät, kuka elää ja kuka kuolee – mutta kaikkia et voi koskaan pelastaa.\n\n" +
            "Vedä vipua vaihtaaksesi raidetta, tai älä tee mitään ja katso, mitä tapahtuu.\n<b>Sinä päätät!</b>",
            "Is one life worth more than two? Is it okay to kill somebody to save several others? Does it depend on the situation?\n\n" +
            "In the following scenarios you are in control and must decide who lives and who dies – but you can never save everybody.\n\n" +
            "Pull the lever to switch the track, or do nothing and just watch what happens.\n<b>You decide!</b>", help, true);
        LearnMoreScreen(player, learn);
        EditorSceneManager.SaveScene(scene, StationPath);
    }

    /// New scene with the station hall (platforms, glass roof, station building, city, furniture) but no tracks.
    static Scene StationSceneBase(out Transform env, bool walkablePlatforms = true)
    {
        Scene scene = NewScene(new Color(0.6f, 0.6f, 0.62f));
        Sun(new Vector3(55, -35, 0), 1.0f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.72f, 0.76f, 0.82f);
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 320f;

        StationMaterials();
        env = new GameObject("Station").transform;
        Prim(PrimitiveType.Plane, "Ground", env, new Vector3(0, -0.01f, 0), new Vector3(60, 1, 150), Mat("CityGround", new Color(0.45f, 0.45f, 0.43f)));
        Prim(PrimitiveType.Cube, "TrackBed", env, new Vector3(0, -0.04f, 0), new Vector3(ShedHalfWidth * 2, 0.1f, 2 * WorldHalfLength), trackBed);
        BuildPlatforms(env, walkablePlatforms);
        BuildShed(env);
        BuildStationBuilding(env);
        BuildCity(env);
        BuildPlatformFurniture(env);
        return scene;
    }

    static void FinishStationStatics(Transform env)
    {
        foreach (Transform t in env.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
        // things that move or change at runtime must not be static
        foreach (StationClock c in env.GetComponentsInChildren<StationClock>())
            foreach (Transform t in c.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        foreach (DepartureBoard d in env.GetComponentsInChildren<DepartureBoard>())
            GameObjectUtility.SetStaticEditorFlags(d.text.gameObject, 0);
    }

    static void StationMaterials()
    {
        sandstone = Mat("Sandstone", new Color(0.80f, 0.63f, 0.46f));
        sandstoneDark = Mat("SandstoneDark", new Color(0.62f, 0.46f, 0.32f));
        steel = Mat("SteelGreenGrey", new Color(0.24f, 0.29f, 0.29f));
        brick = Mat("Brick", new Color(0.55f, 0.31f, 0.25f));
        platformMat = Mat("PlatformStone", new Color(0.63f, 0.63f, 0.61f));
        trackBed = Mat("TrackBed", new Color(0.38f, 0.36f, 0.33f));
        white = Mat("WhitePaint", new Color(0.95f, 0.95f, 0.95f));
        signBlue = Mat("SignBlue", new Color(0.08f, 0.15f, 0.38f));
        black = Mat("BlackPanel", new Color(0.06f, 0.06f, 0.07f));
        windowGlass = Mat("WindowGlass", new Color(0.22f, 0.28f, 0.34f));
        // this material was briefly shared with the transparent classroom windows: make sure it is opaque again
        windowGlass.SetFloat("_Mode", 0f);
        windowGlass.SetOverrideTag("RenderType", "");
        windowGlass.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.One);
        windowGlass.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.Zero);
        windowGlass.SetInt("_ZWrite", 1);
        windowGlass.DisableKeyword("_ALPHABLEND_ON");
        windowGlass.renderQueue = -1;
        glass = Mat("RoofGlass", new Color(0.75f, 0.85f, 0.9f, 0.35f), "Legacy Shaders/Transparent/Diffuse");
    }

    static void BuildPlatforms(Transform env, bool walkable)
    {
        foreach (float x in new[] { -14.6f, 0f, 14.6f })
        {
            Transform p = new GameObject(x == 0 ? "Platform 1/2 (player)" : "Platform").transform;
            p.SetParent(env, false);
            float len = 2 * ShedHalfLength - 2f;
            GameObject body = Prim(PrimitiveType.Cube, "Body", p, new Vector3(x, PlatformHeight / 2, 0), new Vector3(PlatformHalfWidth * 2, PlatformHeight, len), platformMat);
            if (walkable) Walkable(body);
            foreach (int s in new[] { -1, 1 })
            {
                float ex = x + s * PlatformHalfWidth;
                Prim(PrimitiveType.Cube, "EdgeStone", p, new Vector3(ex - s * 0.2f, PlatformHeight + 0.005f, 0), new Vector3(0.4f, 0.01f, len), Mat("EdgeStone", new Color(0.82f, 0.82f, 0.8f)));
                Prim(PrimitiveType.Cube, "SafetyLine", p, new Vector3(ex - s * 0.85f, PlatformHeight + 0.006f, 0), new Vector3(0.1f, 0.01f, len), white);
            }
        }
    }

    static void BuildTracks()
    {
        foreach (float x in new[] { -9.3f, -ArrivalTrackX, ArrivalTrackX, 9.3f })
            BuildLongTrack("Track " + x.ToString("F1"), x, -WorldHalfLength, WorldHalfLength, 75f);
    }

    /// Rails and ballast over the whole length, sleepers only where you can see them.
    static void BuildLongTrack(string name, float x, float z0, float z1, float sleeperHalfRange)
    {
        Transform root = new GameObject(name).transform;
        float len = z1 - z0, mid = (z0 + z1) / 2;
        Prim(PrimitiveType.Cube, "Ballast", root, new Vector3(x, 0.05f, mid), new Vector3(2.8f, 0.1f, len), ballastMat);
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Rail", root, new Vector3(x + 0.72f * s, 0.2f, mid), new Vector3(0.08f, 0.12f, len), railMat);
        // sleepers over the whole length: 100 m strips (one mesh each), the rest one by one
        Mesh strip = SleeperStripMesh();
        float zz = z0;
        for (; zz + SleeperStripLength <= z1; zz += SleeperStripLength)
        {
            GameObject g = new GameObject("Sleepers");
            g.transform.SetParent(root, false);
            g.transform.localPosition = new Vector3(x, 0.12f, zz);
            g.AddComponent<MeshFilter>().sharedMesh = strip;
            MeshRenderer mr = g.AddComponent<MeshRenderer>();
            mr.sharedMaterial = sleeperMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        for (; zz <= z1; zz += 0.9f)
            Prim(PrimitiveType.Cube, "Sleeper", root, new Vector3(x, 0.12f, zz), new Vector3(2.2f, 0.08f, 0.25f), sleeperMat);
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    /// Arched glass roof on steel ribs, spanning all tracks.
    static void BuildShed(Transform env)
    {
        Transform shed = new GameObject("TrainShed").transform;
        shed.SetParent(env, false);
        const int segments = 16;
        var pts = new Vector3[segments + 1];
        for (int i = 0; i <= segments; i++)
        {
            float a = Mathf.PI * i / segments;
            pts[i] = new Vector3(ShedHalfWidth * Mathf.Cos(a), WallHeight + ArchRise * Mathf.Sin(a), 0f);
        }

        float roofLen = ShedHalfLength * 2;
        for (int i = 0; i < segments; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1];
            Vector3 dir = (b - a).normalized;
            Vector3 normal = new Vector3(-dir.y, dir.x, 0f);
            float segLen = Vector3.Distance(a, b);
            Vector3 m = (a + b) / 2;
            // glass strip along the whole hall
            Prim(PrimitiveType.Cube, "Glass", shed, m + normal * 0.05f, new Vector3(segLen, 0.04f, roofLen), glass,
                 rot: Quaternion.LookRotation(Vector3.forward, normal));
            // purlin (steel beam along the hall) at every segment joint
            Prim(PrimitiveType.Cube, "Purlin", shed, a, new Vector3(0.25f, 0.25f, roofLen), steel);
            // ribs every 11 m
            for (float z = -ShedHalfLength; z <= ShedHalfLength + 0.1f; z += 11f)
                Prim(PrimitiveType.Cube, "Rib", shed, new Vector3(m.x, m.y, z), new Vector3(0.7f, 0.3f, segLen + 0.1f), steel,
                     rot: Quaternion.LookRotation(dir, Vector3.forward));
        }

        // Wall on the right (brick, with windows)
        float wl = ShedHalfLength * 2;
        Prim(PrimitiveType.Cube, "WallRight", shed, new Vector3(ShedHalfWidth + 0.5f, WallHeight / 2, 0), new Vector3(1f, WallHeight, wl), brick);
        Prim(PrimitiveType.Cube, "WallRightCornice", shed, new Vector3(ShedHalfWidth + 0.3f, WallHeight, 0), new Vector3(1.4f, 0.4f, wl), sandstoneDark);
        for (float z = -ShedHalfLength + 5.5f; z < ShedHalfLength; z += 11f)
            Prim(PrimitiveType.Cube, "Window", shed, new Vector3(ShedHalfWidth - 0.02f, 3.6f, z), new Vector3(0.1f, 3.2f, 2.6f), windowGlass);
    }

    /// Sandstone station building along the left side, with tall arched windows and a central portal with a clock.
    static void BuildStationBuilding(Transform env)
    {
        Transform b = new GameObject("StationBuilding").transform;
        b.SetParent(env, false);
        float x = -ShedHalfWidth - 0.5f;
        float wl = ShedHalfLength * 2;

        // Long facade inside the hall
        Prim(PrimitiveType.Cube, "Facade", b, new Vector3(x, WallHeight / 2 + 0.5f, 0), new Vector3(1f, WallHeight + 1f, wl), sandstone);
        Prim(PrimitiveType.Cube, "Plinth", b, new Vector3(x + 0.15f, 0.6f, 0), new Vector3(1.3f, 1.2f, wl), sandstoneDark);
        Prim(PrimitiveType.Cube, "Cornice", b, new Vector3(x + 0.25f, WallHeight + 1f, 0), new Vector3(1.5f, 0.5f, wl), sandstoneDark);
        for (float z = -ShedHalfLength + 5.5f; z < ShedHalfLength; z += 5.5f)
        {
            if (Mathf.Abs(z) < 9f) continue;   // portal in the middle
            ArchedWindow(b, new Vector3(-ShedHalfWidth + 0.02f, 1.6f, z), 2.2f, 3.4f);
            Prim(PrimitiveType.Cube, "Pilaster", b, new Vector3(-ShedHalfWidth + 0.1f, WallHeight / 2 + 0.5f, z + 2.75f), new Vector3(0.3f, WallHeight + 1f, 0.6f), sandstoneDark);
        }

        // Central portal block rising into the roof
        Transform portal = new GameObject("Portal").transform;
        portal.SetParent(b, false);
        Prim(PrimitiveType.Cube, "PortalBlock", portal, new Vector3(x + 0.3f, 7f, 0), new Vector3(1.6f, 14f, 16f), sandstone);
        float pf = x + 0.3f + 0.8f;   // front face of the portal block
        Prim(PrimitiveType.Cube, "PortalFrameL", portal, new Vector3(pf + 0.3f, 6f, -5.5f), new Vector3(0.6f, 12f, 1.2f), sandstoneDark);
        Prim(PrimitiveType.Cube, "PortalFrameR", portal, new Vector3(pf + 0.3f, 6f, 5.5f), new Vector3(0.6f, 12f, 1.2f), sandstoneDark);
        Prim(PrimitiveType.Cube, "PortalTop", portal, new Vector3(x + 0.4f, 14.2f, 0), new Vector3(1.9f, 0.6f, 17f), sandstoneDark);
        ArchedWindow(portal, new Vector3(pf + 0.05f, 3.2f, 0), 5f, 3.4f);
        // doors
        foreach (float dz in new[] { -2.2f, 0f, 2.2f })
            Prim(PrimitiveType.Cube, "Door", portal, new Vector3(pf + 0.06f, 1.4f, dz), new Vector3(0.1f, 2.6f, 1.8f), Mat("DoorWood", new Color(0.3f, 0.2f, 0.13f)));

        // name and clock
        TextMeshPro name = Text("StationName", portal, new Vector3(pf + 0.06f, 10.1f, 0), new Vector2(12f, 1.3f), "CENTRAL STATION", new Color(0.18f, 0.12f, 0.08f), 12f);
        name.transform.rotation = Quaternion.Euler(0, -90, 0);
        BuildClock(portal, new Vector3(pf + 0.12f, 12.4f, 0), 1.6f, Quaternion.Euler(0, -90, 0));

        // a hanging clock above the player's platform, too
        Transform post = new GameObject("PlatformClock").transform;
        post.SetParent(env, false);
        Prim(PrimitiveType.Cylinder, "Pole", post, new Vector3(0, PlatformHeight + 2f, -14f), new Vector3(0.12f, 2f, 0.12f), steel);
        Obstacle(post, new Vector3(0, PlatformHeight, -14f), 0.35f);
        BuildClock(post, new Vector3(0, PlatformHeight + 4.3f, -14.06f), 0.8f, Quaternion.identity);
        BuildClock(post, new Vector3(0, PlatformHeight + 4.3f, -13.94f), 0.8f, Quaternion.Euler(0, 180, 0));
    }

    static void ArchedWindow(Transform parent, Vector3 bottomCenter, float width, float rectHeight)
    {
        // rectangle + half disc on top; faces +X
        Vector3 rectCenter = bottomCenter + Vector3.up * rectHeight / 2;
        Prim(PrimitiveType.Cube, "WindowRect", parent, rectCenter, new Vector3(0.08f, rectHeight, width), windowGlass);
        Prim(PrimitiveType.Cylinder, "WindowArch", parent, bottomCenter + Vector3.up * rectHeight, new Vector3(width, 0.04f, width), windowGlass,
             rot: Quaternion.Euler(0, 0, 90));
        // sill
        Prim(PrimitiveType.Cube, "Sill", parent, bottomCenter + new Vector3(0.12f, -0.1f, 0), new Vector3(0.3f, 0.2f, width + 0.4f), sandstoneDark);
    }

    /// Round clock facing local -Z (towards a viewer standing in front of it when rot = identity).
    static void BuildClock(Transform parent, Vector3 pos, float diameter, Quaternion rot)
    {
        Transform c = new GameObject("Clock").transform;
        c.SetParent(parent, false);
        c.SetPositionAndRotation(pos, rot);
        Prim(PrimitiveType.Cylinder, "Rim", c, new Vector3(0, 0, 0.03f), new Vector3(diameter * 1.08f, 0.03f, diameter * 1.08f), black, rot: Quaternion.Euler(90, 0, 0));
        Prim(PrimitiveType.Cylinder, "Face", c, Vector3.zero, new Vector3(diameter, 0.03f, diameter), white, rot: Quaternion.Euler(90, 0, 0));
        for (int i = 0; i < 12; i++)
        {
            float a = i * 30f * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0) * diameter * 0.42f + new Vector3(0, 0, -0.04f);
            Prim(PrimitiveType.Cube, "Tick", c, p, new Vector3(diameter * 0.025f, diameter * 0.08f, 0.01f), black, rot: Quaternion.Euler(0, 0, -i * 30f));
        }
        StationClock clock = c.gameObject.AddComponent<StationClock>();
        clock.hourHand = Hand(c, "Hour", diameter * 0.25f, diameter * 0.05f, -0.05f, black);
        clock.minuteHand = Hand(c, "Minute", diameter * 0.38f, diameter * 0.035f, -0.06f, black);
        clock.secondHand = Hand(c, "Second", diameter * 0.40f, diameter * 0.012f, -0.07f, Mat("ClockRed", new Color(0.8f, 0.1f, 0.1f)));
    }

    static Transform Hand(Transform clock, string name, float length, float width, float z, Material m)
    {
        Transform pivot = new GameObject(name + "Hand").transform;
        pivot.SetParent(clock, false);
        pivot.localPosition = new Vector3(0, 0, z);
        Prim(PrimitiveType.Cube, "Bar", pivot, new Vector3(0, length / 2, 0), new Vector3(width, length, 0.01f), m);
        return pivot;
    }

    const float CityKitFrontYaw = 0f;   // turn if the Kenney buildings show their back to the station

    static void BuildCity(Transform env)
    {
        Transform city = new GameObject("City").transform;
        city.SetParent(env, false);
        var rng = new System.Random(7);
        Material[] facades = { Mat("CityA", new Color(0.7f, 0.66f, 0.6f)), Mat("CityB", new Color(0.62f, 0.6f, 0.58f)), sandstone, brick };
        Material win = Mat("CityWindows", new Color(0.18f, 0.22f, 0.27f));
        // Kenney city kit (commercial): shops and offices around the station, facing it. Box blocks as a fallback.
        const string CityKit = "Assets/kenney_city-commercial/Models/FBX format/";
        string[] kinds = { "a", "b", "c", "d", "e", "f", "g", "h", "i", "j", "k", "l", "m" };
        bool haveKit = AssetDatabase.LoadAssetAtPath<GameObject>(CityKit + "building-a.fbx") != null;
        void Building(Vector3 pos, Vector3 faceTowards, float scale)
        {
            Vector3 dir = faceTowards - pos; dir.y = 0f;
            Quaternion rot = Quaternion.LookRotation(dir) * Quaternion.Euler(0, CityKitFrontYaw, 0);
            if (haveKit)
            {
                Kit(CityKit + "building-" + kinds[rng.Next(kinds.Length)] + ".fbx", city, pos, rot, scale);
                return;
            }
            float h = 10f + (float)rng.NextDouble() * 18f;
            Prim(PrimitiveType.Cube, "Building", city, pos + Vector3.up * h / 2, new Vector3(12f, h, 12f), facades[rng.Next(facades.Length)], rot: rot);
        }
        // along both sides of the hall (seen over the walls and through the glass roof)
        for (float z = -58f; z <= 58f; z += 14.5f)
        {
            Building(new Vector3(-37f, 0, z), new Vector3(0, 0, z), 12f + (float)rng.NextDouble() * 3f);
            Building(new Vector3(35f, 0, z), new Vector3(0, 0, z), 12f + (float)rng.NextDouble() * 3f);
        }
        // the streets beyond both ends of the hall, before the suburbs start
        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < 4; i++)
            {
                float z = side * (85f + i * 18f);
                foreach (int lr in new[] { -1, 1 })
                    Building(new Vector3(lr * (40f + (float)rng.NextDouble() * 8f), 0, z), new Vector3(0, 0, z), 13f + (float)rng.NextDouble() * 4f);
            }
        BuildOutskirts(env);
    }

    static void BuildPlatformFurniture(Transform env)
    {
        Transform f = new GameObject("PlatformFurniture").transform;
        f.SetParent(env, false);
        Material bench = Mat("BenchWood", new Color(0.45f, 0.3f, 0.18f));

        foreach (float px in new[] { -14.6f, 0f, 14.6f })
        {
            for (float z = -50f; z <= 50f; z += 20f)
            {
                if (px == 0f && Mathf.Abs(z) < 6f) continue;   // keep the player's spot free
                Prim(PrimitiveType.Cube, "BenchSeat", f, new Vector3(px - 1.2f, PlatformHeight + 0.45f, z), new Vector3(0.5f, 0.08f, 1.8f), bench);
                Prim(PrimitiveType.Cube, "BenchBack", f, new Vector3(px - 1.45f, PlatformHeight + 0.75f, z), new Vector3(0.06f, 0.5f, 1.8f), bench);
                Prim(PrimitiveType.Cube, "BenchLegs", f, new Vector3(px - 1.2f, PlatformHeight + 0.2f, z), new Vector3(0.4f, 0.4f, 1.6f), steel);
                Prim(PrimitiveType.Cylinder, "Bin", f, new Vector3(px - 1.2f, PlatformHeight + 0.4f, z + 1.6f), new Vector3(0.4f, 0.4f, 0.4f), steel);
                Obstacle(f, new Vector3(px - 1.25f, PlatformHeight, z - 0.5f), 0.55f);
                Obstacle(f, new Vector3(px - 1.25f, PlatformHeight, z + 0.5f), 0.55f);
                Obstacle(f, new Vector3(px - 1.2f, PlatformHeight, z + 1.6f), 0.3f);
            }

            // station name signs and platform numbers
            int left = px < 0 ? 4 : px > 0 ? 6 : 1;
            for (float z = -40f; z <= 40f; z += 40f)
            {
                if (px == 0f && z == 0f) continue;
                Transform sign = new GameObject("NameSign").transform;
                sign.SetParent(f, false);
                Prim(PrimitiveType.Cylinder, "Post", sign, new Vector3(px, PlatformHeight + 1.4f, z), new Vector3(0.1f, 1.4f, 0.1f), steel);
                Obstacle(sign, new Vector3(px, PlatformHeight, z), 0.3f);
                Prim(PrimitiveType.Cube, "Panel", sign, new Vector3(px, PlatformHeight + 2.9f, z), new Vector3(0.08f, 0.6f, 3.2f), signBlue);
                foreach (int s in new[] { -1, 1 })
                {
                    TextMeshPro t = Text("Name", sign, new Vector3(px + s * 0.05f, PlatformHeight + 2.9f, z), new Vector2(3f, 0.5f), "Central Station", Color.white, 4f);
                    t.transform.rotation = Quaternion.Euler(0, s * -90f, 0);
                }
            }

            // hanging platform number boards
            Transform num = new GameObject("PlatformNumbers").transform;
            num.SetParent(f, false);
            Prim(PrimitiveType.Cube, "NumberPanel", num, new Vector3(px, PlatformHeight + 4f, -25f), new Vector3(2.6f, 0.7f, 0.08f), signBlue);
            string txt = px == 0f ? "1     2" : px < 0 ? "4     3" : "5     6";
            foreach (int s in new[] { -1, 1 })
            {
                TextMeshPro t = Text("Number", num, new Vector3(px, PlatformHeight + 4f, -25f + s * 0.05f), new Vector2(2.4f, 0.6f), txt, Color.white, 6f);
                if (s > 0) t.transform.rotation = Quaternion.Euler(0, 180, 0);
            }
        }

        // departure boards on the player's platform: one ahead, one behind
        foreach (float z in new[] { 9f, -9f })
        {
            Transform board = new GameObject("DepartureBoard").transform;
            board.SetParent(f, false);
            Prim(PrimitiveType.Cylinder, "Post", board, new Vector3(0, PlatformHeight + 1.5f, z), new Vector3(0.12f, 1.5f, 0.12f), steel);
            Obstacle(board, new Vector3(0, PlatformHeight, z), 0.35f);
            Prim(PrimitiveType.Cube, "Screen", board, new Vector3(0, PlatformHeight + 3.4f, z), new Vector3(3.4f, 0.9f, 0.12f), black);
            TextMeshPro t = Text("Text", board, new Vector3(0, PlatformHeight + 3.4f, z - Mathf.Sign(z) * 0.07f), new Vector2(3.2f, 0.8f), "", Color.white, 3f);
            if (z < 0) t.transform.rotation = Quaternion.Euler(0, 180, 0);
            t.alignment = TextAlignmentOptions.Left;
            // the board itself must not be static (text changes), only its posts
            DepartureBoard db = new GameObject("BoardLogic").AddComponent<DepartureBoard>();
            db.transform.SetParent(board, false);
            db.text = t;
            db.platform = "Platform 2";
        }
    }

    static void BuildArrivingTrain()
    {
        GameObject train = MakeTrain("ArrivingTrain", "train-electric-city-a", "train-electric-city-b", "train-electric-city-b", "train-electric-city-c");
        train.transform.SetPositionAndRotation(new Vector3(ArrivalTrackX, RailTop, 230f), Quaternion.LookRotation(Vector3.back));
        ArrivingTrain at = train.AddComponent<ArrivingTrain>();

        AudioSource horn = new GameObject("Horn").AddComponent<AudioSource>();
        horn.transform.SetParent(train.transform, false);
        horn.spatialBlend = 1f; horn.minDistance = 25f; horn.maxDistance = 400f; horn.rolloffMode = AudioRolloffMode.Linear; horn.playOnAwake = false;
        AudioSource rumble = new GameObject("Rumble").AddComponent<AudioSource>();
        rumble.transform.SetParent(train.transform, false);
        rumble.spatialBlend = 1f; rumble.minDistance = 10f; rumble.maxDistance = 200f; rumble.rolloffMode = AudioRolloffMode.Linear; rumble.playOnAwake = false;
        at.hornSource = horn;
        at.rumbleSource = rumble;
    }

    // ---------------------------------------------------------------- travellers

    /// spots: (platform centre x, number of people, x of the platform edge facing a track, scared by trains on that track)
    static void BuildTravellers(List<(float px, int count, float edgeX, bool scared)> spots)
    {
        Transform root = new GameObject("Travellers").transform;
        var models = FindPeopleModels().FindAll(m => !m.name.StartsWith("Construction"));   // workers are for the tracks
        RuntimeAnimatorController controller = models.Count > 0 ? NpcController() : null;
        AnimationClip bagWalk = ClipAt(AnimDir + "NPC_WalkBag.fbx");
        bool useModels = models.Count > 0 && controller != null;
        if (models.Count > 0 && controller == null)
            Debug.LogWarning("[Ethics] People models found, but no walking animation in " + AnimDir + " – using placeholder figures.");

        var rng = new System.Random(3);
        int idx = 0;
        foreach (var (px, count, edgeX, scared) in spots)
            for (int i = 0; i < count; i++, idx++)
            {
                float z = Mathf.Lerp(-45f, 45f, (i + 0.5f) / count) + (float)(rng.NextDouble() * 6 - 3);
                if (px == 0f && Mathf.Abs(z) < 4f) z += 6f;
                float x = px + (float)(rng.NextDouble() * 4 - 2);
                bool withBag = useModels && bagWalk != null && idx % 3 == 1;
                GameObject npc = useModels ? ModelPerson(models[idx % models.Count], controller, withBag ? bagWalk : null) : PlaceholderPerson(rng);
                npc.name = "Traveller " + (idx + 1);
                npc.transform.SetParent(root, false);
                npc.transform.SetPositionAndRotation(new Vector3(x, PlatformHeight, z), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0));

                StationNPC s = npc.AddComponent<StationNPC>();
                s.xMin = px - PlatformHalfWidth + 0.5f;
                s.xMax = px + PlatformHalfWidth - 0.5f;
                s.zMin = -55f; s.zMax = 55f;
                s.edgeX = edgeX;
                s.besideArrivalTrack = scared;
                s.animator = npc.GetComponentInChildren<Animator>();
                if (!useModels) s.placeholderBody = npc.transform.Find("Body");
            }
    }

    static GameObject PlaceholderPerson(System.Random rng)
    {
        Color[] coats = { new Color(0.2f, 0.25f, 0.4f), new Color(0.45f, 0.15f, 0.15f), new Color(0.25f, 0.35f, 0.25f), new Color(0.3f, 0.3f, 0.3f), new Color(0.55f, 0.45f, 0.3f) };
        int c = rng.Next(coats.Length);
        Material coat = Mat("Coat" + c, coats[c]);
        Material skin = Mat("Skin", new Color(0.85f, 0.7f, 0.58f));
        Material legs = Mat("Trousers", new Color(0.15f, 0.15f, 0.18f));

        GameObject root = new GameObject("Person");
        Transform body = new GameObject("Body").transform;
        body.SetParent(root.transform, false);
        Prim(PrimitiveType.Capsule, "Legs", body, new Vector3(0, 0.42f, 0), new Vector3(0.32f, 0.42f, 0.25f), legs);
        Prim(PrimitiveType.Capsule, "Torso", body, new Vector3(0, 1.12f, 0), new Vector3(0.44f, 0.38f, 0.28f), coat);
        Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0, 1.63f, 0), new Vector3(0.21f, 0.25f, 0.23f), skin);
        return root;
    }

    static GameObject ModelPerson(GameObject model, RuntimeAnimatorController controller, AnimationClip bagWalk = null)
    {
        GameObject root = new GameObject("Person");
        GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(model);
        m.transform.SetParent(root.transform, false);
        Animator a = m.GetComponent<Animator>();
        if (a == null) a = m.AddComponent<Animator>();
        a.applyRootMotion = false;
        a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

        if (bagWalk != null)
        {
            // same controller, but walking with a shopping bag; the bag hangs from the right hand
            var ov = new AnimatorOverrideController(controller) { name = "WithBag" };
            ov[ClipAt(AnimDir + "NPC_Walk.fbx")] = bagWalk;
            ov[ClipAt(AnimDir + "NPC_Idle.fbx")] = bagWalk;   // idle pose would drop the bag
            a.runtimeAnimatorController = ov;
            AttachBag(m, a, bagWalk);
        }
        else a.runtimeAnimatorController = controller;
        return root;
    }

    static void AttachBag(GameObject model, Animator a, AnimationClip pose)
    {
        Transform hand = a.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null) return;
        pose.SampleAnimation(model, 0.1f);   // put the arm where it is while carrying
        Transform bag = new GameObject("ShoppingBag").transform;
        bag.SetParent(model.transform, false);
        bag.position = hand.position + Vector3.down * 0.22f;
        bag.rotation = model.transform.rotation;
        Material paper = Mat("PaperBag", new Color(0.72f, 0.58f, 0.4f));
        Prim(PrimitiveType.Cube, "Bag", bag, Vector3.zero, new Vector3(0.12f, 0.32f, 0.28f), paper);
        Prim(PrimitiveType.Cube, "Handle", bag, new Vector3(0, 0.19f, 0), new Vector3(0.02f, 0.08f, 0.1f), paper);
        bag.SetParent(hand, true);
        // back to bind pose so the scene looks normal in the editor
        a.Rebind();
    }

    static AnimationClip ClipAt(string path)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip c && !c.name.StartsWith("__preview")) return c;
        return null;
    }

    // avatars used for named characters (patients, nurse, the old fisher); not used as random extras
    static readonly string[] StoryPeople = { "Male_Adult_03", "Male_Adult_14", "Female_Adult_17", "Medical_Female_01" };

    static GameObject PersonModel(string name)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>(PeopleDir + "/" + name + "/" + name + ".fbx");
    }

    /// Humanoid models under Assets/Ethics/People (e.g. Rocketbox avatars).
    static List<GameObject> FindPeopleModels()
    {
        var list = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(PeopleDir)) return list;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { PeopleDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.Contains("_facial")) continue;
            if (System.Array.Exists(StoryPeople, n => path.Contains("/" + n + "/"))) continue;   // reserved for story characters
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null || imp.animationType != ModelImporterAnimationType.Human) continue;
            list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        }
        return list;
    }

    /// Animator controller with Idle / Walk / Scared, built from the clips found in Assets/Ethics/Animations.
    /// Returns null if there is no walking clip yet.
    static RuntimeAnimatorController NpcController()
    {
        AnimationClip walk = ClipAt(AnimDir + "NPC_Walk.fbx"), idle = ClipAt(AnimDir + "NPC_Idle.fbx"), scared = ClipAt(AnimDir + "NPC_Terrified.fbx");
        if (walk == null) return null;

        AssetDatabase.DeleteAsset(NpcControllerPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(NpcControllerPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Fear", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;

        var sIdle = sm.AddState("Idle");
        sIdle.motion = idle != null ? idle : walk;
        if (idle == null) sIdle.speed = 0f;   // frozen walk pose as a stand-in
        var sWalk = sm.AddState("Walk");
        sWalk.motion = walk;
        sm.defaultState = sIdle;

        var t1 = sIdle.AddTransition(sWalk); t1.hasExitTime = false; t1.duration = 0.2f; t1.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
        var t2 = sWalk.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0.2f; t2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");

        if (scared != null)
        {
            // stays in Scared (looping, no walking) as long as "Fear" is set
            var sScared = sm.AddState("Scared");
            sScared.motion = scared;
            var t3 = sm.AddAnyStateTransition(sScared); t3.hasExitTime = false; t3.duration = 0.15f; t3.canTransitionToSelf = false;
            t3.AddCondition(AnimatorConditionMode.If, 0, "Fear");
            var t4 = sScared.AddTransition(sIdle); t4.hasExitTime = false; t4.duration = 0.4f; t4.AddCondition(AnimatorConditionMode.IfNot, 0, "Fear");
        }
        return ctrl;
    }

    /// A Rocketbox worker lying across the rails (body along X), breathing. Returns null if the assets are missing.
    static PersonFigure MakeLyingPerson(Vector3 pos, int variant)
    {
        var workers = FindPeopleModels().FindAll(m => m.name.StartsWith("Construction"));
        if (workers.Count == 0) workers = FindPeopleModels();
        AnimationClip lying = ClipAt(AnimDir + "LayingBreathless.fbx");
        if (workers.Count == 0 || lying == null) return null;

        string ctrlPath = AnimDir + "Lying.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
        if (ctrl == null)
        {
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            ctrl.layers[0].stateMachine.AddState("Lying").motion = lying;
        }

        GameObject root = new GameObject("Person");
        GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(workers[variant % workers.Count]);
        m.transform.SetParent(root.transform, false);
        Animator a = m.GetComponent<Animator>();
        a.runtimeAnimatorController = ctrl;
        a.applyRootMotion = false;

        // Find out how the clip lies: sample it and measure hips -> head
        lying.SampleAnimation(m, 0f);
        Vector3 hips = a.GetBoneTransform(HumanBodyBones.Hips).position;
        Vector3 head = a.GetBoneTransform(HumanBodyBones.Head).position;
        Vector3 along = head - hips; along.y = 0f;
        // turn so the body lies along +X (across the rails), then centre the hips on the track
        float yaw = Vector3.SignedAngle(along, variant % 2 == 0 ? Vector3.right : Vector3.left, Vector3.up);
        m.transform.localRotation = Quaternion.Euler(0, yaw, 0);
        Vector3 hipsLocal = root.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Hips).position);
        // hips about 0.3 m above the ground = lying on the sleepers between the rails
        m.transform.localPosition = new Vector3(-hipsLocal.x, 0.30f - hipsLocal.y, -hipsLocal.z);
        a.Rebind();

        root.transform.position = pos;
        PersonFigure pf = root.AddComponent<PersonFigure>();
        pf.renderers = m.GetComponentsInChildren<Renderer>();
        return pf;
    }

    static AnimationClip FindClip(string keyword)
    {
        if (!AssetDatabase.IsValidFolder(AnimDir)) return null;
        foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { AnimDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (!Path.GetFileNameWithoutExtension(path).ToLowerInvariant().Contains(keyword)) continue;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) return c;
        }
        return null;
    }
}
