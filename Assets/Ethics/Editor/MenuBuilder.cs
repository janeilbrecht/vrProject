using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Shared pieces for every scene: the floating menu behind the player (level select, game select, volume),
/// walkable floors (look at the floor + twist the head to move there) and the impact effect.
/// </summary>
public static partial class EthicsSceneBuilder
{
    const int UILayer = 5;

    /// Travellers walk around this spot.
    static void Obstacle(Transform parent, Vector3 pos, float radius)
    {
        GameObject o = new GameObject("NpcObstacle");
        o.transform.SetParent(parent, false);
        o.transform.position = pos;
        o.AddComponent<NpcObstacle>().radius = radius;
    }

    /// Free-standing information screen on two posts with a small roof; returns the text on the screen.
    static TextMeshPro InfoBooth(Transform parent, Vector3 pos, Vector3 faceTowards, float width, float height, float bottom, float fontMax)
    {
        Transform b = new GameObject("InfoBooth").transform;
        b.SetParent(parent, false);
        b.position = pos;
        Vector3 d = pos - faceTowards; d.y = 0f;
        b.rotation = Quaternion.LookRotation(d);
        Material post = Mat("BoothSteel", new Color(0.24f, 0.29f, 0.29f));
        Material screen = Mat("BoothScreen", new Color(0.04f, 0.05f, 0.07f));
        Material frame = Mat("BoothFrame", new Color(0.08f, 0.15f, 0.38f));
        float cy = bottom + height / 2f;
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Post", b, new Vector3(s * (width / 2f + 0.08f), (bottom + height + 0.25f) / 2f, 0.05f), new Vector3(0.1f, bottom + height + 0.25f, 0.1f), post);
        Prim(PrimitiveType.Cube, "Frame", b, new Vector3(0, cy, 0.06f), new Vector3(width + 0.16f, height + 0.16f, 0.08f), frame);
        Prim(PrimitiveType.Cube, "Screen", b, new Vector3(0, cy, 0.01f), new Vector3(width, height, 0.02f), screen);
        Prim(PrimitiveType.Cube, "Roof", b, new Vector3(0, bottom + height + 0.3f, -0.1f), new Vector3(width + 0.5f, 0.06f, 0.5f), frame, rot: Quaternion.Euler(-8, 0, 0));
        TextMeshPro t = Text("Text", b, new Vector3(0, cy, -0.01f), new Vector2(width - 0.15f, height - 0.12f), "", Color.white, fontMax);
        if (parent == null) Obstacle(b, pos, width / 2f + 0.2f);
        return t;
    }

    /// Birds circling high above (see BirdFlock).
    static void MakeBirds(Transform parent, int count, Vector3 center, float minHeight, float maxHeight, bool calls)
    {
        Transform root = new GameObject("Birds").transform;
        root.SetParent(parent, false);
        root.position = center;
        Material white = Mat("BirdWhite", new Color(0.95f, 0.95f, 0.95f));
        Material grey = Mat("BirdGrey", new Color(0.55f, 0.58f, 0.62f));
        Material beak = Mat("BirdBeak", new Color(0.95f, 0.7f, 0.15f));
        var birds = new System.Collections.Generic.List<Transform>();
        var lw = new System.Collections.Generic.List<Transform>();
        var rw = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < count; i++)
        {
            Transform bird = new GameObject("Bird").transform;
            bird.SetParent(root, false);
            Prim(PrimitiveType.Sphere, "Body", bird, Vector3.zero, new Vector3(0.14f, 0.12f, 0.42f), white);
            Prim(PrimitiveType.Sphere, "Head", bird, new Vector3(0, 0.04f, 0.22f), Vector3.one * 0.1f, white);
            Prim(PrimitiveType.Cube, "Beak", bird, new Vector3(0, 0.03f, 0.29f), new Vector3(0.025f, 0.025f, 0.07f), beak);
            Prim(PrimitiveType.Cube, "Tail", bird, new Vector3(0, 0f, -0.25f), new Vector3(0.12f, 0.015f, 0.1f), grey);
            foreach (int s in new[] { -1, 1 })
            {
                Transform pivot = new GameObject(s < 0 ? "WingL" : "WingR").transform;
                pivot.SetParent(bird, false);
                pivot.localPosition = new Vector3(s * 0.05f, 0.02f, 0.02f);
                Prim(PrimitiveType.Cube, "Wing", pivot, new Vector3(s * 0.32f, 0, 0), new Vector3(0.62f, 0.015f, 0.18f), grey);
                Prim(PrimitiveType.Cube, "Tip", pivot, new Vector3(s * 0.66f, 0, -0.03f), new Vector3(0.12f, 0.014f, 0.12f), Mat("BirdTip", new Color(0.15f, 0.15f, 0.17f)));
                (s < 0 ? lw : rw).Add(pivot);
            }
            foreach (var r in bird.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            birds.Add(bird);
        }
        BirdFlock flock = root.gameObject.AddComponent<BirdFlock>();
        flock.birds = birds.ToArray();
        flock.leftWings = lw.ToArray();
        flock.rightWings = rw.ToArray();
        flock.minHeight = minHeight; flock.maxHeight = maxHeight;
        if (calls)
        {
            AudioSource a = new GameObject("BirdCall").AddComponent<AudioSource>();
            a.transform.SetParent(root, false);
            a.spatialBlend = 1f; a.minDistance = 15f; a.maxDistance = 120f; a.playOnAwake = false;
            flock.call = a;
        }
    }   // built-in "UI" layer: instruction screens and the crosshair

    /// Dark full-view instruction screen (see InstructionOverlay). Returns the overlay; openButton is optional.
    static InstructionOverlay InstructionScreen(Transform player, string key, string title, string body, MenuButton openButton, bool openOnFirstVisit)
        => InstructionScreen(player, key, title, title, body, body, openButton, openOnFirstVisit);

    /// Finnish + English version (Finnish is the default language).
    static InstructionOverlay InstructionScreen(Transform player, string key, string titleFi, string titleEn, string bodyFi, string bodyEn, MenuButton openButton, bool openOnFirstVisit)
    {
        string title = titleFi, body = bodyFi;
        Camera cam = player.GetComponentInChildren<Camera>();
        GameObject root = new GameObject("Instructions (" + key + ")");
        InstructionOverlay o = root.AddComponent<InstructionOverlay>();
        GameObject panel = new GameObject("Panel");
        panel.transform.SetParent(root.transform, false);

        Material line = Mat("InstrLine", new Color(0.75f, 0.2f, 0.15f));
        TextMeshPro t = LText("Title", panel.transform, new Vector3(0, 0.78f, 0), new Vector2(2.6f, 0.3f), titleFi, titleEn, new Color(0.95f, 0.45f, 0.35f), 2.6f);
        t.fontStyle = FontStyles.Bold;
        Prim(PrimitiveType.Cube, "Line", panel.transform, new Vector3(0, 0.6f, 0.01f), new Vector3(2.4f, 0.008f, 0.005f), line);
        TextMeshPro b = LText("Body", panel.transform, new Vector3(0, -0.05f, 0), new Vector2(2.5f, 1.2f), bodyFi, bodyEn, new Color(0.92f, 0.92f, 0.9f), 1.0f);
        b.alignment = TextAlignmentOptions.Center;
        Prim(PrimitiveType.Cube, "Line", panel.transform, new Vector3(0, -0.72f, 0.01f), new Vector3(2.4f, 0.008f, 0.005f), line);
        MenuButton ok = MakeMenuButton(panel.transform, "OK", new Vector3(0, -0.98f, 0), "OK", Mat("InstrOk", new Color(0.45f, 0.12f, 0.1f)), MenuButton.Action.Custom, null, 0.5f);
        ok.normalColor = new Color(0.45f, 0.12f, 0.1f);
        ok.hoverColor = new Color(0.85f, 0.3f, 0.2f);
        foreach (Transform x in panel.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = UILayer;

        o.panel = panel;
        o.cam = cam;
        o.okButton = ok;
        o.openButton = openButton;
        o.key = key;
        o.openOnFirstVisit = openOnFirstVisit;
        return o;
    }

    const float MenuDistance = 1.3f;   // behind the player; fits inside the driver's cab

    static void FloatingMenu(Transform player, Transform head, string firstScene, string firstLabel)
    {
        Material panel = Mat("MenuPanel", new Color(0.12f, 0.13f, 0.16f));
        Material buttonMat = Mat("MenuButton", new Color(0.2f, 0.3f, 0.5f));
        Material gearMat = Mat("Gear", new Color(0.85f, 0.85f, 0.88f));

        Transform menu = new GameObject("FloatingMenu (behind you)").transform;
        menu.SetParent(player, false);
        // floats behind you (relative to the scene forward), follows you and turns towards you (see FloatingMenuFollow)
        FloatingMenuFollow follow = menu.gameObject.AddComponent<FloatingMenuFollow>();
        follow.player = player;
        follow.head = head;
        follow.offset = new Vector3(0f, 0.1f, -1.4f);   // behind you, relative to the scene forward
        menu.position = head.position + Quaternion.Euler(0, player.eulerAngles.y, 0) * follow.offset;
        menu.rotation = Quaternion.LookRotation(menu.position - head.position);

        Prim(PrimitiveType.Cube, "Panel", menu, new Vector3(0, 0, 0.03f), new Vector3(1.45f, 0.62f, 0.02f), panel, true);
        LText("Title", menu, new Vector3(0, 0.22f, -0.01f), new Vector2(1.3f, 0.12f), "Valikko", "Menu", Color.white, 0.9f);

        MenuButton first = MakeMenuButton(menu, "LevelSelect", new Vector3(-0.47f, -0.05f, 0), firstLabel, buttonMat, MenuButton.Action.LoadScene, firstScene);
        LocalizeLabel(first, FinnishMenuLabel(firstLabel), firstLabel);
        MenuButton back = MakeMenuButton(menu, "GameSelect", new Vector3(0f, -0.05f, 0), "Class-\nroom", buttonMat, MenuButton.Action.LoadScene, currentClassroom);
        LocalizeLabel(back, "Luokka-\nhuone", "Class-\nroom");
        MenuButton gear = MakeMenuButton(menu, "Settings", new Vector3(0.47f, -0.05f, 0), "", buttonMat, MenuButton.Action.ToggleSettings, null);
        Gear(gear.transform, gearMat);
        LText("Label", gear.transform, new Vector3(0, -0.105f, -0.04f), new Vector2(0.38f, 0.07f), "Asetukset", "Settings", Color.white, 0.5f);

        // settings: volume - / +
        GameObject settings = new GameObject("SettingsPanel");
        settings.transform.SetParent(menu, false);
        settings.transform.localPosition = new Vector3(-1.3f, 0, 0);   // further to the left
        Prim(PrimitiveType.Cube, "Panel", settings.transform, new Vector3(0, -0.2f, 0.03f), new Vector3(1.0f, 0.8f, 0.02f), panel, true);
        // in case the Cardboard gear on the screen is hard to hit: scan the viewer's QR code from here
        MenuButton scan = MakeMenuButton(settings.transform, "ScanViewer", new Vector3(0, -0.4f, 0), "Scan viewer\nQR code", buttonMat, MenuButton.Action.ScanViewer, null, 0.55f);
        LocalizeLabel(scan, "Skannaa lasien\nQR-koodi", "Scan viewer\nQR code");
        TextMeshPro vol = Text("Volume", settings.transform, new Vector3(0, 0, -0.01f), new Vector2(0.36f, 0.3f), "Volume\n100 %", Color.white, 0.6f);
        MenuButton down = MakeMenuButton(settings.transform, "VolumeDown", new Vector3(-0.33f, 0, 0), "-", buttonMat, MenuButton.Action.VolumeDown, null, 0.26f);
        MenuButton up = MakeMenuButton(settings.transform, "VolumeUp", new Vector3(0.33f, 0, 0), "+", buttonMat, MenuButton.Action.VolumeUp, null, 0.26f);
        down.volumeLabel = vol;
        up.volumeLabel = vol;
        gear.settingsPanel = settings;
        settings.SetActive(false);
    }

    static string FinnishMenuLabel(string en)
    {
        switch (en)
        {
            case "Level\nselect": return "Tason\nvalinta";
            case "Class\nroom": return "Alkuun";
            case "Restart\ngame": return "Aloita\nalusta";
            default: return en;
        }
    }

    static MenuButton MakeMenuButton(Transform parent, string name, Vector3 pos, string label, Material mat, MenuButton.Action action, string scene, float size = 0.4f)
    {
        GameObject b = new GameObject(name);
        b.transform.SetParent(parent, false);
        b.transform.localPosition = pos;
        float h = size * 0.7f;
        if (size < 0.3f) h = size;
        GameObject face = Prim(PrimitiveType.Cube, "Face", b.transform, Vector3.zero, new Vector3(size, h, 0.03f), mat);
        if (!string.IsNullOrEmpty(label))
            Text("Label", b.transform, new Vector3(0, 0, -0.025f), new Vector2(size * 0.9f, h * 0.85f), label, Color.white, size < 0.3f ? 1.6f : 0.75f);
        BoxCollider bc = b.AddComponent<BoxCollider>();
        bc.size = new Vector3(size, h, 0.04f);
        MenuButton mb = b.AddComponent<MenuButton>();
        mb.action = action;
        mb.targetScene = scene;
        mb.face = face.GetComponent<Renderer>();
        mb.interactModeOverride = InteractMode.Press;
        return mb;
    }

    static void Gear(Transform parent, Material m)
    {
        Transform g = new GameObject("Gear").transform;
        g.SetParent(parent, false);
        g.localPosition = new Vector3(0, 0.025f, -0.025f);
        Prim(PrimitiveType.Cylinder, "Ring", g, Vector3.zero, new Vector3(0.13f, 0.01f, 0.13f), m, rot: Quaternion.Euler(90, 0, 0));
        Prim(PrimitiveType.Cylinder, "Hole", g, new Vector3(0, 0, -0.012f), new Vector3(0.055f, 0.004f, 0.055f), Mat("MenuButton", new Color(0.2f, 0.3f, 0.5f)), rot: Quaternion.Euler(90, 0, 0));
        for (int i = 0; i < 8; i++)
        {
            Quaternion r = Quaternion.Euler(0, 0, i * 45f);
            Prim(PrimitiveType.Cube, "Tooth", g, r * new Vector3(0, 0.075f, 0), new Vector3(0.035f, 0.04f, 0.02f), m, rot: r);
        }
    }

    /// Look at this floor and twist your head to move there.
    static void Walkable(GameObject floor)
    {
        if (floor.GetComponent<Collider>() == null) floor.AddComponent<BoxCollider>();
        TeleportSurface ts = floor.AddComponent<TeleportSurface>();
        ts.interactModeOverride = InteractMode.Twist;
        ts.twistMultiplierOverride = 2.5f;   // about 18° of head roll
    }

    static BloodEffect MakeBlood()
    {
        GameObject go = new GameObject("BloodEffect");
        BloodEffect be = go.AddComponent<BloodEffect>();
        be.bloodMat = Mat("Blood", new Color(0.38f, 0.01f, 0.01f));
        be.bloodMat.SetFloat("_Glossiness", 0.85f);
        be.bloodDarkMat = Mat("BloodDark", new Color(0.2f, 0f, 0f));
        be.bloodDarkMat.SetFloat("_Glossiness", 0.7f);

        GameObject ps = new GameObject("Spray");
        ps.transform.SetParent(go.transform, false);
        ParticleSystem p = ps.AddComponent<ParticleSystem>();
        p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = p.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0f, 0f), new Color(0.25f, 0f, 0f));
        main.gravityModifier = 1.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 800;
        var emission = p.emission;
        emission.rateOverTime = 0f;
        var shape = p.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 40f;
        shape.radius = 0.35f;
        var col = p.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.Planes;
        GameObject ground = new GameObject("BloodGroundPlane");
        ground.transform.SetParent(go.transform, false);
        ground.transform.position = new Vector3(0, 0.2f, 0);
        col.SetPlane(0, ground.transform);
        col.dampen = 0.9f;
        col.bounce = 0f;
        col.lifetimeLoss = 0f;

        Material pm = Mat("BloodParticle", Color.white, "Sprites/Default");
        Texture2D tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
        if (tex) pm.mainTexture = tex;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = pm;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        be.spray = p;
        return be;
    }
}
