using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Menu: Ethics > Build All Scenes
/// Generates the white selection room, the train station (level select) and level 1 (trolley problem),
/// and puts them into the Build Settings. Safe to run again: the three scenes are rebuilt from scratch.
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string Root = "Assets/Ethics";
    const string MatDir = Root + "/Materials";
    const string SceneDir = Root + "/Scenes";
    const string SelectionPath = "Assets/Trolley Classroom.unity";   // (the old single classroom was split into two)
    const string TrolleyClassroom = "Trolley Classroom", FishingClassroom = "Fishing Classroom";
    static string ClassroomPath(string name) => "Assets/" + name + ".unity";
    /// The classroom the "back" buttons lead to; set while building each game's scenes.
    static string currentClassroom = TrolleyClassroom;
    const string StationPath = SceneDir + "/TrainStation.unity";
    const string Level1Path = SceneDir + "/Level_Trolley1.unity";
    const string InteractorPath = "Assets/CardboardInteract/Interactor.prefab";
    const string KenneyFbx = "Assets/kenney_train-kit/Models/FBX format/";

    const float EyeHeight = 1.7f;
    const float TrainWidth = 3.0f;      // metres, the Kenney models are scaled to this width
    const float TrainModelYaw = 0f;     // set to 180 if the train drives backwards
    const float RailTop = 0.26f;

    // Materials (created once per build)
    static Material fadeMat, tileMat, lockedMat, boardMat;
    static Material railMat, sleeperMat, ballastMat;

    [MenuItem("Ethics/Build All Scenes")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(Root);
        EnsureFolder(MatDir);
        EnsureFolder(SceneDir);
        CommonMaterials();

        BuildClassroom(TrolleyClassroom);
        BuildClassroom(FishingClassroom);
        currentClassroom = TrolleyClassroom;
        BuildStation();
        BuildLevels();
        BuildHospital();
        currentClassroom = FishingClassroom;
        BuildFishing();
        BuildFishing2();
        currentClassroom = TrolleyClassroom;
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();

        EditorSceneManager.OpenScene(SelectionPath);
        Debug.Log("[Ethics] Built Selection, TrainStation and the four levels and added them to the Build Settings.");
    }

    // ---------------------------------------------------------------- scenes

    static void BuildWhiteRoomOld()   // replaced by the classroom (ClassroomBuilder)
    {
        Scene scene = NewScene(new Color(0.8f, 0.8f, 0.8f));
        Sun(new Vector3(50, -30, 0), 0.6f);

        Material white = Mat("RoomWhite", new Color(0.96f, 0.96f, 0.96f));
        Material floor = Mat("RoomFloor", new Color(0.88f, 0.88f, 0.9f));
        Material platform = Mat("Platform", new Color(0.55f, 0.6f, 0.7f));

        Transform room = new GameObject("WhiteRoom").transform;
        float w = 14f, h = 6f;
        Walkable(Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, 0), new Vector3(w, 0.1f, w), floor));
        Prim(PrimitiveType.Cube, "Ceiling", room, new Vector3(0, h, 0), new Vector3(w, 0.1f, w), white);
        Prim(PrimitiveType.Cube, "Wall N", room, new Vector3(0, h / 2, w / 2), new Vector3(w, h, 0.1f), white, true);
        Prim(PrimitiveType.Cube, "Wall S", room, new Vector3(0, h / 2, -w / 2), new Vector3(w, h, 0.1f), white, true);
        Prim(PrimitiveType.Cube, "Wall E", room, new Vector3(w / 2, h / 2, 0), new Vector3(0.1f, h, w), white, true);
        Prim(PrimitiveType.Cube, "Wall W", room, new Vector3(-w / 2, h / 2, 0), new Vector3(0.1f, h, w), white, true);
        Walkable(Prim(PrimitiveType.Cylinder, "Platform", room, new Vector3(0, 0.15f, 0), new Vector3(3f, 0.15f, 3f), platform)); // top at y = 0.3

        Transform menu = new GameObject("GameMenu").transform;
        PlaceToSide(menu, 0.3f + 1.65f, 3.2f);
        menu.gameObject.AddComponent<FacePlayer>();   // keeps facing you while you walk around
        Prim(PrimitiveType.Cube, "Board", menu, new Vector3(0, 0, 0.06f), new Vector3(3.1f, 3.1f, 0.05f), boardMat, true);
        Text("Title", menu, new Vector3(0, 1.85f, 0), new Vector2(3.2f, 0.45f), "Choose an experiment", new Color(0.15f, 0.15f, 0.2f), 3f);

        string[] titles = { "Trolley\nProblem", "Fishing\nLake", "Coming\nsoon", "Coming\nsoon", "Coming\nsoon", "Coming\nsoon", "Coming\nsoon", "Coming\nsoon", "Coming\nsoon" };
        string[] scenes = { "TrainStation", "Fishing_Lake", null, null, null, null, null, null, null };
        Grid(menu, titles, scenes);

        Rig(new Vector3(0, 0.3f, 0));
        EditorSceneManager.SaveScene(scene, SelectionPath);
    }

    static void BuildLevel1()
    {
        Scene scene = NewScene(new Color(0.55f, 0.57f, 0.6f));
        Sun(new Vector3(45, -40, 0), 1.1f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.75f, 0.82f, 0.9f);
        RenderSettings.fogStartDistance = 60f;
        RenderSettings.fogEndDistance = 220f;

        Material grass = Mat("Grass", new Color(0.35f, 0.5f, 0.3f));
        Material body = Mat("PersonBody", new Color(0.2f, 0.45f, 0.75f));
        Material head = Mat("PersonHead", new Color(0.85f, 0.7f, 0.55f));
        Material leverBase = Mat("LeverBase", new Color(0.25f, 0.25f, 0.28f));
        Material leverKnob = Mat("LeverKnob", new Color(0.8f, 0.1f, 0.1f));

        Prim(PrimitiveType.Plane, "Ground", null, Vector3.zero, new Vector3(40, 1, 40), grass);

        // Layout: train comes from +Z towards the player. Switch at z = 55.
        // Main track (do nothing) at x = -3 with 2 people, side track (lever) at x = +3 with 1 person.
        Vector3 junction = new Vector3(0, 0, 55);
        Vector3[] approach = { new Vector3(0, 0, 150), junction };
        Vector3[] main = { junction, new Vector3(-3, 0, 40), new Vector3(-3, 0, -80) };
        Vector3[] side = { junction, new Vector3(3, 0, 40), new Vector3(3, 0, -80) };
        BuildTrack("Track Approach", new[] { new Vector3(0, 0, 200), junction });
        BuildTrack("Track Main (2 people)", main);
        BuildTrack("Track Side (1 person)", side);

        GameObject trainGo = MakeTrain("Train");
        TrolleyTrain train = trainGo.AddComponent<TrolleyTrain>();
        train.approachPath = Lift(approach);
        train.mainBranch = Lift(main);
        train.sideBranch = Lift(side);
        trainGo.transform.position = train.approachPath[0];
        trainGo.transform.rotation = Quaternion.LookRotation(Vector3.back);

        var spots = new[] { new Vector3(-3, 0, 14f), new Vector3(-3, 0, 17f), new Vector3(3, 0, 15.5f) };
        var people = new List<PersonFigure>();
        for (int i = 0; i < spots.Length; i++)
            people.Add(MakeLyingPerson(spots[i], i) ?? MakePerson(spots[i], body, head));

        LeverInteractable lever = MakeLever(new Vector3(0.7f, 0, 1.0f), leverBase, leverKnob);   // beside the player, so it does not block the view down the track

        GameObject infoRoot = new GameObject("Info");
        TextMeshPro info = Text("InfoText", infoRoot.transform, new Vector3(0, 3.2f, 9f), new Vector2(5f, 1.6f), "", Color.white, 4f);

        TrolleyLevel level = new GameObject("TrolleyLevel").AddComponent<TrolleyLevel>();
        level.train = train;
        level.lever = lever;
        level.people = people.ToArray();
        level.infoText = info;

        Rig(Vector3.zero);
        EditorSceneManager.SaveScene(scene, Level1Path);
    }

    // ---------------------------------------------------------------- building blocks

    const string PlayerPrefabPath = Root + "/Prefabs/CardboardPlayer.prefab";

    /// Uses a copy of the Player rig from the HelloCardboard sample (the setup that worked on the phone),
    /// plus the fade quad, the editor test controls and the Cardboard startup + 120 Hz settings.
    static Transform Rig(Vector3 feet, string menuScene = "TrainStation", string menuLabel = "Level\nselect")
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
        if (prefab == null) { Debug.LogError("[Ethics] Missing " + PlayerPrefabPath); return null; }
        GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        player.name = "Player";
        player.transform.SetPositionAndRotation(feet + Vector3.up * EyeHeight, Quaternion.identity);
        player.AddComponent<DesktopTestControls>();

        Camera cam = player.GetComponentInChildren<Camera>();
        GameObject camGo = cam.gameObject;
        cam.farClipPlane = 400f;
        cam.clearFlags = CameraClearFlags.Skybox;

        GameObject fade = Prim(PrimitiveType.Quad, "Fade", camGo.transform, new Vector3(0, 0, 0.15f), new Vector3(3f, 3f, 1f), fadeMat);
        fade.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        fade.GetComponent<Renderer>().enabled = false;   // hidden while editing; FadeScreen turns it on at runtime
        FadeScreen fs = camGo.AddComponent<FadeScreen>();
        fs.fadeRenderer = fade.GetComponent<Renderer>();

        GameObject boot = new GameObject("CardboardBoot");
        boot.AddComponent<CardboardBoot>();   // like the sample CardboardStartup, but with a more reliable gear button
        boot.AddComponent<PerformanceSettings>();

        // tell the gaze interaction which object is the player (otherwise it falls back to Camera.main)
        CameraInteract ci = player.GetComponentInChildren<CameraInteract>(true);
        if (ci)
        {
            var so = new SerializedObject(ci);
            so.FindProperty("player").objectReferenceValue = camGo.transform.parent ? camGo.transform.parent : player.transform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        player.AddComponent<RecenterYaw>().head = camGo.transform;
        foreach (Transform t in camGo.GetComponentsInChildren<Transform>(true))
            if (t != camGo.transform) t.gameObject.layer = UILayer;   // crosshair stays visible on instruction screens
        FloatingMenu(player.transform, camGo.transform, menuScene, menuLabel);
        TeleportRing(camGo.transform);
        return player.transform;
    }

    /// Ring on the floor where you would arrive when teleporting (see TeleportMarker).
    static void TeleportRing(Transform cam)
    {
        GameObject go = new GameObject("TeleportTarget");
        TeleportMarker tm = go.AddComponent<TeleportMarker>();
        tm.cam = cam;
        Material m = Mat("TeleportRing", Color.white, "Sprites/Default");
        LineRenderer Circle(string name, float r, float w)
        {
            GameObject c = new GameObject(name);
            c.transform.SetParent(go.transform, false);
            LineRenderer lr = c.AddComponent<LineRenderer>();
            lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 40; lr.widthMultiplier = w;
            lr.sharedMaterial = m; lr.shadowCastingMode = ShadowCastingMode.Off;
            for (int i = 0; i < 40; i++) { float a = i / 40f * Mathf.PI * 2f; lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); }
            c.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // lie flat on the floor
            lr.enabled = false;
            return lr;
        }
        tm.ring = Circle("Ring", 0.35f, 0.045f);
        tm.inner = Circle("Dot", 0.06f, 0.06f);
    }

    // Menus stand 40 degrees to the right, so the crosshair isn't on the menu when a scene starts:
    // you have to turn your head to it first.
    const float MenuAngle = 40f;
    static void PlaceToSide(Transform menu, float height, float distance)
    {
        Quaternion rot = Quaternion.Euler(0f, MenuAngle, 0f);
        menu.SetPositionAndRotation(rot * new Vector3(0f, 0f, distance) + Vector3.up * height, rot);
    }

    static void Grid(Transform parent, string[] titles, string[] scenes)
    {
        const float spacing = 0.95f, size = 0.85f;
        for (int i = 0; i < 9; i++)
        {
            int row = i / 3, col = i % 3;
            Vector3 pos = new Vector3((col - 1) * spacing, (1 - row) * spacing, 0);
            Tile(parent, "Tile " + (i + 1), pos, size, titles[i], scenes[i]);
        }
    }

    static void Tile(Transform parent, string name, Vector3 localPos, float size, string title, string scene)
    {
        bool unlocked = !string.IsNullOrEmpty(scene);
        GameObject tile = new GameObject(name);
        tile.transform.SetParent(parent, false);
        tile.transform.localPosition = localPos;

        GameObject face = Prim(PrimitiveType.Cube, "Face", tile.transform, Vector3.zero, new Vector3(size, size, 0.05f), unlocked ? tileMat : lockedMat);
        Text("Label", tile.transform, new Vector3(0, 0, -0.04f), new Vector2(size * 0.85f, size * 0.85f), title,
             unlocked ? Color.white : new Color(0.35f, 0.35f, 0.35f), 2f);

        if (!unlocked) return;
        BoxCollider bc = tile.AddComponent<BoxCollider>();
        bc.size = new Vector3(size, size, 0.06f);
        MenuTile mt = tile.AddComponent<MenuTile>();
        mt.targetScene = scene;
        mt.face = face.GetComponent<Renderer>();
        mt.interactModeOverride = InteractMode.Press;
    }

    static void BuildTrack(string name, Vector3[] pts)
    {
        Transform root = new GameObject(name).transform;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            Vector3 a = pts[i], b = pts[i + 1];
            Vector3 d = b - a;
            float len = d.magnitude;
            Vector3 dir = d / len;
            Quaternion rot = Quaternion.LookRotation(dir);
            Vector3 right = rot * Vector3.right;
            Vector3 mid = (a + b) * 0.5f;

            Prim(PrimitiveType.Cube, "Ballast", root, mid + Vector3.up * 0.05f, new Vector3(2.8f, 0.1f, len + 0.5f), ballastMat, rot: rot);
            for (int s = -1; s <= 1; s += 2)
                Prim(PrimitiveType.Cube, "Rail", root, mid + right * (0.72f * s) + Vector3.up * 0.2f, new Vector3(0.08f, 0.12f, len), railMat, rot: rot);

            int n = Mathf.FloorToInt(len / 0.9f);
            for (int k = 0; k <= n; k++)
                Prim(PrimitiveType.Cube, "Sleeper", root, a + dir * (k * 0.9f) + Vector3.up * 0.12f, new Vector3(2.2f, 0.08f, 0.25f), sleeperMat, rot: rot);
        }
        foreach (Transform t in root)
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    /// Train made of Kenney models. Pivot = front of the locomotive, train points along +Z.
    static GameObject MakeTrain(string name, params string[] parts)
    {
        // modern electric train instead of the toy-like kit models: as many cars as parts, livery from the old part names
        if (parts != null && parts.Length > 0)
        {
            string first = parts[0];
            int livery = first.Contains("electric-city") ? 0 : first.Contains("passenger") ? 1 : 2;
            return MakeModernTrain(name, parts.Length, livery);
        }
        GameObject root = new GameObject(name);
        if (parts == null || parts.Length == 0)
            parts = new[] { "train-locomotive-a", "train-carriage-box", "train-carriage-container-red" };
        float scale = -1f;
        float z = 0f;

        foreach (string part in parts)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(KenneyFbx + part + ".fbx");
            if (asset == null) { Debug.LogWarning("[Ethics] Missing model " + part); continue; }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localRotation = Quaternion.Euler(0, TrainModelYaw, 0);

            if (scale < 0f)
            {
                Bounds b0 = WorldBounds(inst);
                scale = b0.size.x > 0.001f ? TrainWidth / b0.size.x : 1f;
            }
            inst.transform.localScale = Vector3.one * scale;

            Bounds b = WorldBounds(inst);
            inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, z - b.max.z);
            z -= b.size.z + 0.4f;
        }
        return root;
    }

    static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static PersonFigure MakePerson(Vector3 pos, Material body, Material head)
    {
        GameObject root = new GameObject("Person");
        root.transform.position = pos;
        Transform wiggle = new GameObject("Body").transform;
        wiggle.SetParent(root.transform, false);
        wiggle.localPosition = new Vector3(0, 0.45f, 0);

        // lying across the rails (along X)
        GameObject torso = Prim(PrimitiveType.Capsule, "Torso", wiggle, Vector3.zero, new Vector3(0.45f, 0.75f, 0.35f), body, rot: Quaternion.Euler(0, 0, 90));
        GameObject h = Prim(PrimitiveType.Sphere, "Head", wiggle, new Vector3(-0.95f, 0.02f, 0), Vector3.one * 0.3f, head);

        PersonFigure pf = root.AddComponent<PersonFigure>();
        pf.renderers = new[] { torso.GetComponent<Renderer>(), h.GetComponent<Renderer>() };
        pf.wiggleRoot = wiggle;
        return pf;
    }

    static LeverInteractable MakeLever(Vector3 pos, Material baseMat, Material knobMat)
    {
        GameObject root = new GameObject("Lever");
        root.transform.position = pos;
        Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.3f, 0.4f), baseMat);

        Transform pivot = new GameObject("HandlePivot").transform;
        pivot.SetParent(root.transform, false);
        pivot.localPosition = new Vector3(0, 0.3f, 0);
        Prim(PrimitiveType.Cylinder, "Bar", pivot, new Vector3(0, 0.45f, 0), new Vector3(0.06f, 0.45f, 0.06f), baseMat);
        GameObject knob = Prim(PrimitiveType.Sphere, "Knob", pivot, new Vector3(0, 0.92f, 0), Vector3.one * 0.14f, knobMat);

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, 0.65f, 0);
        bc.size = new Vector3(0.7f, 1.3f, 0.9f);

        LeverInteractable lever = root.AddComponent<LeverInteractable>();
        lever.handlePivot = pivot;
        lever.handleRenderer = knob.GetComponent<Renderer>();
        lever.interactModeOverride = InteractMode.Press;

        Text("LeverLabel", root.transform, new Vector3(0, 1.45f, 0), new Vector2(1.2f, 0.25f), "LEVER", Color.white, 2f);

        // make it obvious: glowing knob, a turning arrow above it and a ring on the ground
        knobMat.EnableKeyword("_EMISSION");
        Material glow = Mat("LeverGlow", new Color(1f, 0.8f, 0.15f));
        glow.EnableKeyword("_EMISSION");
        glow.SetColor("_EmissionColor", new Color(1f, 0.7f, 0.1f));
        Transform arrow = new GameObject("Arrow").transform;
        arrow.SetParent(root.transform, false);
        arrow.localPosition = new Vector3(0, 1.75f, 0);
        GameObject arrowMesh = new GameObject("ArrowMesh");
        arrowMesh.transform.SetParent(arrow, false);
        arrowMesh.AddComponent<MeshFilter>().sharedMesh = ArrowMesh();
        arrowMesh.AddComponent<MeshRenderer>().sharedMaterial = glow;
        LineRenderer ring = root.AddComponent<LineRenderer>();
        ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 32; ring.widthMultiplier = 0.06f;
        ring.sharedMaterial = Mat("LeverRing", new Color(1f, 0.8f, 0.2f, 0.8f), "Sprites/Default");
        ring.shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i < 32; i++) { float a = i / 32f * Mathf.PI * 2f; ring.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.65f, 0.03f, Mathf.Sin(a) * 0.65f)); }
        LeverHighlight hl = root.AddComponent<LeverHighlight>();
        hl.lever = lever;
        hl.arrow = arrow;
        hl.ring = ring;
        return lever;
    }

    /// A proper 3D arrow pointing down (tip at y = 0): square shaft and a four-sided pointed head.
    static Mesh ArrowMesh()
    {
        string path = Root + "/Meshes/ArrowDown.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(Root + "/Meshes");
        const float headH = 0.28f, headW = 0.17f, shaftW = 0.065f, shaftH = 0.36f;
        var v = new System.Collections.Generic.List<Vector3>();
        var t = new System.Collections.Generic.List<int>();
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) { Vector3 x = b; b = c; c = x; }
            int o = v.Count; v.Add(a); v.Add(b); v.Add(c); t.Add(o); t.Add(o + 1); t.Add(o + 2);
        }
        Vector3 tip = Vector3.zero;
        Vector3[] head = { new Vector3(-headW, headH, -headW), new Vector3(headW, headH, -headW), new Vector3(headW, headH, headW), new Vector3(-headW, headH, headW) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = head[i], b = head[(i + 1) % 4];
            Tri(tip, a, b, (a + b) / 2f - new Vector3(0, headH * 0.5f, 0));
        }
        Tri(head[0], head[1], head[2], Vector3.up); Tri(head[0], head[2], head[3], Vector3.up);   // underside of the head's back
        Vector3[] lo = { new Vector3(-shaftW, headH, -shaftW), new Vector3(shaftW, headH, -shaftW), new Vector3(shaftW, headH, shaftW), new Vector3(-shaftW, headH, shaftW) };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = lo[i], b = lo[(i + 1) % 4], au = a + Vector3.up * shaftH, bu = b + Vector3.up * shaftH;
            Vector3 outward = new Vector3((a.x + b.x) / 2f, 0, (a.z + b.z) / 2f);
            Tri(a, b, bu, outward); Tri(a, bu, au, outward);
        }
        Vector3 up = Vector3.up * shaftH;
        Tri(lo[0] + up, lo[1] + up, lo[2] + up, Vector3.up); Tri(lo[0] + up, lo[2] + up, lo[3] + up, Vector3.up);
        m = new Mesh { name = "ArrowDown" };
        m.SetVertices(v); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // ---------------------------------------------------------------- helpers

    static Scene NewScene(Color ambient)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = false;
        return scene;
    }

    static void Sun(Vector3 euler, float intensity)
    {
        GameObject go = new GameObject("Directional Light");
        Light l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.intensity = intensity;
        l.shadows = LightShadows.None;
        go.transform.rotation = Quaternion.Euler(euler);
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat,
                           bool collider = false, Quaternion? rot = null)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static TextMeshPro Text(string name, Transform parent, Vector3 pos, Vector2 size, string text, Color color, float maxFontSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        TextMeshPro tmp = go.AddComponent<TextMeshPro>();
        tmp.rectTransform.localPosition = pos;
        tmp.rectTransform.sizeDelta = size;
        tmp.text = text;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = 0.05f;
        tmp.fontSizeMax = maxFontSize;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    /// Text with a Finnish and an English version (Finnish is the default; see Loc / LocText).
    static TextMeshPro LText(string name, Transform parent, Vector3 pos, Vector2 size, string fi, string en, Color color, float maxFontSize)
    {
        TextMeshPro t = Text(name, parent, pos, size, fi, color, maxFontSize);
        Localize(t, fi, en);
        return t;
    }

    static void Localize(TMP_Text t, string fi, string en)
    {
        if (t == null) return;
        t.text = fi;
        LocText l = t.GetComponent<LocText>() ?? t.gameObject.AddComponent<LocText>();
        l.fi = fi;
        l.en = en;
    }

    /// Localizes the label of a button or tile.
    static void LocalizeLabel(Component c, string fi, string en) => Localize(c.GetComponentInChildren<TMP_Text>(true), fi, en);

    static Vector3[] Lift(Vector3[] pts)
    {
        var r = new Vector3[pts.Length];
        for (int i = 0; i < pts.Length; i++) r[i] = pts[i] + Vector3.up * RailTop;
        return r;
    }

    static void CommonMaterials()
    {
        fadeMat = Mat("FadeBlack", Color.black, "Sprites/Default");
        tileMat = Mat("TileBlue", new Color(0.25f, 0.45f, 0.85f));
        lockedMat = Mat("TileLocked", new Color(0.75f, 0.75f, 0.75f));
        boardMat = Mat("Board", new Color(0.3f, 0.32f, 0.36f));
        railMat = Mat("Rail", new Color(0.5f, 0.48f, 0.45f));
        sleeperMat = Mat("Sleeper", new Color(0.35f, 0.25f, 0.18f));
        ballastMat = Mat("Ballast", new Color(0.45f, 0.43f, 0.4f));
    }

    static Material Mat(string name, Color color, string shader = "Standard")
    {
        string path = MatDir + "/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
        }
        else if (m.shader == null || m.shader.name != shader)
        {
            m.shader = Shader.Find(shader);
        }
        m.color = color;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int slash = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
    }

    static readonly string[] TrolleyScenes = { "Assets/Trolley Classroom.unity", StationPath, LevelPath("Level1_ControlRoom"), LevelPath("Level2_Platform"), LevelPath("Level3_Cab"), LevelPath("Level4_OnTheTrack") };
    static readonly string[] FishingScenes = { "Assets/Fishing Classroom.unity", LevelPath("Fishing_Lake") };
    static readonly string[] Fishing2AppScenes = { "Assets/Max Fishing Classroom.unity", LevelPath("MaxFishing_Lake"), LevelPath("MaxFishing_Sea"), LevelPath("MaxFishing_River") };

    /// Keeps the build list as it is (which app is enabled is chosen with Ethics > Build settings: ...), only adds missing scenes.
    static void UpdateBuildSettings()
    {
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.RemoveAll(x => !x.path.StartsWith("Packages/") && !System.IO.File.Exists(x.path));   // scenes that were renamed or removed (package scenes, like the ruler, are kept)
        foreach (string p in TrolleyScenes) if (!list.Exists(x => x.path == p)) list.Add(new EditorBuildSettingsScene(p, true));
        foreach (string p in FishingScenes) if (!list.Exists(x => x.path == p)) list.Add(new EditorBuildSettingsScene(p, false));
        foreach (string p in Fishing2AppScenes) if (!list.Exists(x => x.path == p)) list.Add(new EditorBuildSettingsScene(p, false));
        EditorBuildSettings.scenes = list.ToArray();
    }

    [MenuItem("Ethics/Build settings: Trolley app")]
    static void BuildSettingsTrolley() => SetApp(TrolleyScenes);

    [MenuItem("Ethics/Build settings: Fishing app")]
    static void BuildSettingsFishing() => SetApp(FishingScenes);

    [MenuItem("Ethics/Build settings: Max Fishing app")]
    static void BuildSettingsFishing2() => SetApp(Fishing2AppScenes);

    /// Only this app's scenes enabled, its classroom first (the start scene of the build).
    static void SetApp(string[] scenes)
    {
        var list = new List<EditorBuildSettingsScene>();
        // the DPI calibration plugin's ruler scenes must stay at build index 0 and 1 (its scripts count on that)
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (s.path.Contains("/Ruler/Ruler_Scene_")) list.Add(new EditorBuildSettingsScene(s.path, true));
        foreach (string p in scenes) list.Add(new EditorBuildSettingsScene(p, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            if (!list.Exists(x => x.path == s.path)) list.Add(new EditorBuildSettingsScene(s.path, false));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[Ethics] Build settings: " + System.IO.Path.GetFileNameWithoutExtension(scenes[0]) + " app (start scene first)");
    }
}
