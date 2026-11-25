using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Max Fishing (Fishing 2): a copy of the fishing game with three places (lake, sea, river), better water and grass and a new way to fish
/// (tap to cast; while the fish is reeled in it pulls left/right and you tilt your head the other way to keep it in the middle).
/// Built by BuildFishing(place) in FishingBuilder; this file holds everything that is new.
/// Optional downloads (used if present, otherwise built from simple shapes):
///   Assets/Ethics/Animals/Orca.fbx (or .obj), Assets/Ethics/Animals/Seal.fbx (or .obj), Assets/Ethics/Textures/GrassCard.png
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string Fishing2Classroom = "Max Fishing Classroom";
    static readonly string[] Fishing2Scenes = { "MaxFishing_Lake", "MaxFishing_Sea", "MaxFishing_River" };
    const string AnimalDir = Root + "/Animals";
    static readonly Color Sky2 = new Color(0.42f, 0.6f, 0.86f), Horizon2 = new Color(0.78f, 0.85f, 0.92f);

    static void BuildFishing2()
    {
        string before = currentClassroom;
        BuildClassroom(Fishing2Classroom);
        currentClassroom = Fishing2Classroom;
        for (int p = 0; p < 3; p++) BuildFishing(p);
        currentClassroom = before;
    }

    [MenuItem("Ethics/Build Max Fishing only")]
    static void BuildFishing2Only()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EnsureFolder(Root); EnsureFolder(MatDir); EnsureFolder(SceneDir);
        CommonMaterials();
        BuildFishing2();
        UpdateBuildSettings();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ClassroomPath(Fishing2Classroom));
    }

    // ------------------------------------------------------------------ game settings per place

    static void Fishing2Setup(int place, FishingGame game, FishingCaster caster, Transform env, FishSchool school, System.Random rng)
    {
        game.place = place;
        caster.tapCast = true;
        // swirls all around the boat, some far out; a fished-out swirl moves to where you are not looking
        caster.relocateSpots = true;
        caster.maxDistance = 12f; caster.spotMinDistance = 4f; caster.spotMaxDistance = 11.5f;   // (a third nearer than before: far ones were too hard to reach)
        if (place == 2) caster.spotZRange = new Vector2(River2Z - River2Half + 5f, River2Z + River2Half - 5f);
        // swirls: brighter, above the waves and drawn after the water, with twinkling glints
        Material ring2 = Mat("SwirlRing2", new Color(0.85f, 1f, 1f, 1f), "Sprites/Default"); ring2.renderQueue = 3100;
        Material bubble2 = Mat("SwirlBubble2", new Color(0.92f, 0.98f, 1f, 0.9f), "Sprites/Default"); bubble2.renderQueue = 3100;
        Material spark = Mat("SwirlSparkle", new Color(1f, 1f, 0.92f, 1f), "Sprites/Default"); spark.renderQueue = 3110;
        foreach (var sp in caster.spots)
        {
            sp.ringColor = new Color(0.85f, 1f, 1f);
            sp.ringAlpha = 0.95f;
            sp.ringHeight = place == 1 ? 0.14f : 0.05f;
            sp.bubbleLift = place == 1 ? 0.2f : 0.12f;
            foreach (var lr in sp.rings) { lr.sharedMaterial = ring2; lr.widthMultiplier = 0.075f; }
            foreach (var b in sp.bubbles) b.GetComponent<Renderer>().sharedMaterial = bubble2;
            var glints = new List<Transform>();
            for (int i = 0; i < 12; i++)
            {
                GameObject g = Prim(PrimitiveType.Sphere, "Sparkle", sp.transform, Vector3.zero, Vector3.zero, spark);
                g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glints.Add(g.transform);
            }
            sp.sparkles = glints.ToArray();
            sp.sparkleSize = place == 1 ? 0.13f : 0.1f;
        }
        var boats = new List<Transform>();
        foreach (var f in game.fishers) if (f) boats.Add(f.transform);
        caster.keepClear = boats.ToArray();
        switch (place)
        {
            case 0:   // lake: the balanced original
                game.startFish = 26; game.maxFish = 26; game.growthRate = 0.25f;
                caster.fightStrength = 0.5f; caster.escapeTime = 2.6f; caster.reelSpeed = 1.5f;
                break;
            case 1:   // sea: more and bigger fish that fight harder, but they breed slowly
                game.startFish = 30; game.maxFish = 30; game.growthRate = 0.12f;
                caster.fightStrength = 0.8f; caster.escapeTime = 2.1f; caster.reelSpeed = 1.15f;
                game.crateScale = 0.42f; game.ambiencePitch = 0.7f;
                game.thrivingWater = new Color(0.05f, 0.32f, 0.45f, 0.5f);
                game.deadWater = new Color(0.3f, 0.27f, 0.18f, 0.95f);
                break;
            case 2:   // river: the current pushes the fish downstream (to your right), fish breed fast
                game.startFish = 22; game.maxFish = 26; game.growthRate = 0.4f;
                caster.fightStrength = 0.45f; caster.pullBias = 0.45f; caster.escapeTime = 2.3f; caster.reelSpeed = 1.6f;
                game.crateScale = 0.62f; game.ambiencePitch = 1.35f;
                game.thrivingWater = new Color(0.12f, 0.4f, 0.36f, 0.33f);
                break;
        }
        FishBookIn(place, caster);
        if (game.birds) { game.birds.gulls = place == 1; if (place == 1) game.birds.volume = 0.35f; }
        // the waves may rise a little above the old water mask inside the boats: put the mask higher (it only hides water)
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if (t.name == "WaterMask") t.localPosition = new Vector3(t.localPosition.x, 0.2f, t.localPosition.z);

        if (place == 1)
        {
            // orcas jumping far out, sometimes two together
            Transform pod = new GameObject("Orcas").transform;
            var orcas = new List<Transform>();
            for (int i = 0; i < 3; i++) { Transform o = Orca(pod, i).transform; o.position = new Vector3(0, -30f, 0); o.gameObject.SetActive(false); orcas.Add(o); }
            AnimalJumps j = pod.gameObject.AddComponent<AnimalJumps>();
            j.animals = orcas.ToArray();
            j.center = Vector3.zero; j.minDistance = 55f; j.maxDistance = 110f; j.minAngle = 20f; j.maxAngle = 160f;   // to your right, away from the island
            j.height = new Vector2(2.5f, 4f); j.length = new Vector2(7f, 11f); j.duration = new Vector2(1.6f, 2.2f);
            j.pause = new Vector2(8f, 18f); j.startDelay = 10f; j.pairs = true; j.splashVolume = 1f;
        }
        if (place == 2)
        {
            // salmon leaping upstream (to your left)
            Transform jumpers = new GameObject("JumpingSalmon").transform;
            var fish = new List<Transform>();
            for (int i = 0; i < 4; i++)
            {
                GameObject f = Object.Instantiate(school.transform.GetChild(i * 6).gameObject, jumpers);   // kind 0 = salmon
                f.name = "Salmon " + (i + 1);
                f.transform.localScale = Vector3.one;
                fish.Add(f.transform);
            }
            AnimalJumps j = jumpers.gameObject.AddComponent<AnimalJumps>();
            j.animals = fish.ToArray();
            j.box = true; j.center = new Vector3(-10f, 0f, 6f); j.boxSize = new Vector3(70f, 0f, 30f);
            j.fixedDirection = true; j.directionYaw = -90f;
            j.height = new Vector2(0.7f, 1.3f); j.length = new Vector2(1.5f, 2.6f); j.duration = new Vector2(0.75f, 1.05f);
            j.pause = new Vector2(2.5f, 7f); j.startDelay = 3f; j.splashVolume = 0.5f;
        }
    }

    static (string model, string name, float length, Vector3 stretch, (string mat, Color col)[] colours)[] FishKinds2(int place)
    {
        if (place == 1)
            return new (string, string, float, Vector3, (string, Color)[])[]
            {
                ("Fish1", "Cod", 1.0f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.88f, 0.8f)), ("Top", new Color(0.45f, 0.4f, 0.25f)), ("Fins", new Color(0.5f, 0.45f, 0.3f)) }),
                ("Fish2", "Tuna", 1.5f, new Vector3(0.75f, 0.85f, 1f), new[] { ("Body", new Color(0.18f, 0.24f, 0.4f)), ("Fins", new Color(0.9f, 0.78f, 0.2f)), ("Front", new Color(0.72f, 0.75f, 0.8f)) }),
                ("Fish1", "SeaSalmon", 0.9f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.9f, 0.92f)), ("Top", new Color(0.35f, 0.42f, 0.5f)), ("Fins", new Color(0.55f, 0.55f, 0.6f)) }),
                ("Fish3", "Mackerel", 0.5f, Vector3.one, new[] { ("Body", new Color(0.3f, 0.55f, 0.55f)), ("Stripes", new Color(0.08f, 0.15f, 0.2f)), ("Outline", new Color(0.82f, 0.86f, 0.88f)) }),
                ("Fish1", "Pollock", 0.85f, Vector3.one, new[] { ("Bottom", new Color(0.8f, 0.8f, 0.72f)), ("Top", new Color(0.3f, 0.36f, 0.22f)), ("Fins", new Color(0.4f, 0.42f, 0.3f)) }),
                ("Fish2", "SeaBream", 0.65f, Vector3.one, new[] { ("Body", new Color(0.8f, 0.62f, 0.58f)), ("Fins", new Color(0.75f, 0.45f, 0.4f)), ("Front", new Color(0.78f, 0.6f, 0.56f)) }),
            };
        return new (string, string, float, Vector3, (string, Color)[])[]
        {
            ("Fish1", "Salmon", 0.8f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.9f, 0.9f)), ("Top", new Color(0.38f, 0.44f, 0.48f)), ("Fins", new Color(0.6f, 0.5f, 0.5f)) }),
            ("Fish1", "RiverTrout", 0.55f, Vector3.one, new[] { ("Bottom", new Color(0.86f, 0.86f, 0.8f)), ("Top", new Color(0.42f, 0.42f, 0.3f)), ("Fins", new Color(0.75f, 0.55f, 0.5f)) }),
            ("Fish1", "Grayling", 0.45f, new Vector3(0.9f, 1f, 1f), new[] { ("Bottom", new Color(0.8f, 0.8f, 0.82f)), ("Top", new Color(0.4f, 0.38f, 0.45f)), ("Fins", new Color(0.55f, 0.35f, 0.5f)) }),
            ("Fish3", "RiverPerch", 0.35f, Vector3.one, new[] { ("Body", new Color(0.62f, 0.68f, 0.3f)), ("Stripes", new Color(0.18f, 0.25f, 0.12f)), ("Outline", new Color(0.85f, 0.4f, 0.15f)) }),
            ("Fish1", "RiverChar", 0.5f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.45f, 0.2f)), ("Top", new Color(0.3f, 0.36f, 0.34f)), ("Fins", new Color(0.92f, 0.5f, 0.3f)) }),
            ("Fish2", "Chub", 0.45f, Vector3.one, new[] { ("Body", new Color(0.62f, 0.64f, 0.56f)), ("Fins", new Color(0.6f, 0.4f, 0.3f)), ("Front", new Color(0.58f, 0.6f, 0.52f)) }),
        };
    }

    // ------------------------------------------------------------------ fish book (free mode)

    static (string model, string name, float length, Vector3 stretch, (string mat, Color col)[] colours)[] LakeKinds2()
    {
        // the same six lake fish as the original game
        return new (string, string, float, Vector3, (string, Color)[])[]
        {
            ("Fish1", "Trout", 0.55f, Vector3.one, new[] { ("Bottom", new Color(0.86f, 0.86f, 0.8f)), ("Top", new Color(0.42f, 0.42f, 0.3f)), ("Fins", new Color(0.75f, 0.55f, 0.5f)) }),
            ("Fish1", "Char", 0.5f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.45f, 0.2f)), ("Top", new Color(0.3f, 0.36f, 0.34f)), ("Fins", new Color(0.92f, 0.5f, 0.3f)) }),
            ("Fish1", "Pike", 0.8f, new Vector3(0.75f, 0.75f, 1f), new[] { ("Bottom", new Color(0.85f, 0.85f, 0.6f)), ("Top", new Color(0.25f, 0.38f, 0.18f)), ("Fins", new Color(0.55f, 0.45f, 0.25f)) }),
            ("Fish2", "Carp", 0.6f, Vector3.one, new[] { ("Body", new Color(0.72f, 0.55f, 0.25f)), ("Fins", new Color(0.6f, 0.35f, 0.2f)), ("Front", new Color(0.6f, 0.48f, 0.25f)) }),
            ("Fish2", "Bream", 0.45f, Vector3.one, new[] { ("Body", new Color(0.7f, 0.72f, 0.72f)), ("Fins", new Color(0.45f, 0.45f, 0.48f)), ("Front", new Color(0.62f, 0.64f, 0.66f)) }),
            ("Fish3", "Perch", 0.35f, Vector3.one, new[] { ("Body", new Color(0.62f, 0.68f, 0.3f)), ("Stripes", new Color(0.18f, 0.25f, 0.12f)), ("Outline", new Color(0.85f, 0.4f, 0.15f)) }),
        };
    }

    static readonly Dictionary<string, (string fi, string en)> FishNames = new Dictionary<string, (string, string)>
    {
        { "Trout", ("Taimen", "Trout") }, { "Char", ("Nieriä", "Arctic char") }, { "Pike", ("Hauki", "Pike") },
        { "Carp", ("Karppi", "Carp") }, { "Bream", ("Lahna", "Bream") }, { "Perch", ("Ahven", "Perch") },
        { "Cod", ("Turska", "Cod") }, { "Tuna", ("Tonnikala", "Tuna") }, { "SeaSalmon", ("Merilohi", "Sea salmon") },
        { "Mackerel", ("Makrilli", "Mackerel") }, { "Pollock", ("Seiti", "Saithe") }, { "SeaBream", ("Kultaotsa-ahven", "Sea bream") },
        { "Salmon", ("Lohi", "Salmon") }, { "RiverTrout", ("Purotaimen", "Brown trout") }, { "Grayling", ("Harjus", "Grayling") },
        { "RiverPerch", ("Ahven", "Perch") }, { "RiverChar", ("Nieriä", "Char") }, { "Chub", ("Turpa", "Chub") },
    };

    /// One fish for the book, all the same length, seen from the side; `silhouette` = all black.
    static GameObject BookFish(Transform parent, (string model, string name, float length, Vector3 stretch, (string mat, Color col)[] colours) k, bool silhouette)
    {
        GameObject holder = new GameObject(silhouette ? "Silhouette" : "Colour");   // built at the origin, then moved into the book
        Material black = Mat("FishSilhouette", new Color(0.02f, 0.02f, 0.03f), "Unlit/Color");
        string path = "Assets/Ethics/FishModels/" + k.model + ".obj";
        GameObject m = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null ? Kit(path, holder.transform, Vector3.zero, Quaternion.identity, 1f) : null;
        if (m != null)
        {
            Bounds bb = WorldBounds(m);
            float sc = 0.26f / bb.size.z;
            m.transform.localScale = Vector3.Scale(Vector3.one * sc, k.stretch);
            m.transform.localPosition = -Vector3.Scale(bb.center * sc, k.stretch);
            foreach (var r in m.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (silhouette) { mats[i] = black; continue; }
                    foreach (var (mat, col) in k.colours)
                        if (mats[i] != null && mats[i].name.StartsWith(mat)) mats[i] = Mat("Fish_" + k.name + "_" + mat, col);
                }
                r.sharedMaterials = mats;
            }
        }
        else Prim(PrimitiveType.Capsule, "Fish", holder.transform, Vector3.zero, new Vector3(0.07f, 0.13f, 0.07f), silhouette ? black : Mat("FishSilver", new Color(0.75f, 0.8f, 0.85f)), rot: Quaternion.Euler(90, 0, 0));
        holder.transform.SetParent(parent, false);
        holder.transform.localRotation = Quaternion.Euler(0, 90, 0);   // nose to the right, side view
        return holder;
    }

    /// The fish book: a closed book on the middle bench of your boat, and the open book (shown in front of you).
    static void FishBookIn(int place, FishingCaster caster)
    {
        Transform boat = GameObject.Find("Boat (you)").transform;
        Material coverMat = Mat("BookCover", new Color(0.45f, 0.22f, 0.12f));
        Material pagesMat = Mat("BookPages", new Color(0.93f, 0.89f, 0.78f));
        Color ink = new Color(0.25f, 0.16f, 0.1f), gold = new Color(1f, 0.82f, 0.4f);

        // closed book
        Transform book = new GameObject("FishBook").transform;
        book.SetParent(boat, false);
        book.localPosition = new Vector3(-0.3f, BoatSeatY + 0.032f, MidSeatZ);
        book.localRotation = Quaternion.Euler(0, 12f, 0);
        GameObject top = Prim(PrimitiveType.Cube, "Cover", book, new Vector3(0, 0.026f, 0), new Vector3(0.3f, 0.012f, 0.38f), coverMat);
        Prim(PrimitiveType.Cube, "Back", book, new Vector3(0, -0.026f, 0), new Vector3(0.3f, 0.012f, 0.38f), coverMat);
        Prim(PrimitiveType.Cube, "Spine", book, new Vector3(-0.146f, 0, 0), new Vector3(0.012f, 0.064f, 0.38f), coverMat);
        Prim(PrimitiveType.Cube, "Pages", book, new Vector3(0.004f, 0, 0), new Vector3(0.28f, 0.042f, 0.36f), pagesMat);
        TextMeshPro t = Text("Title", book, new Vector3(0.01f, 0.0335f, 0.02f), new Vector2(0.24f, 0.12f), "Kalakirja", gold, 0.55f);
        t.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Localize(t, "Kalakirja", "Fish book");
        TextMeshPro sub = Text("Sub", book, new Vector3(0.01f, 0.0335f, -0.1f), new Vector2(0.24f, 0.06f), "Katso ja napauta", gold, 0.25f);
        sub.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Localize(sub, "Katso ja napauta", "Look and tap");
        BoxCollider bc = book.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.36f, 0.12f, 0.44f);
        FishBook fb = book.gameObject.AddComponent<FishBook>();
        fb.interactModeOverride = InteractMode.Press;
        fb.cover = top.GetComponent<Renderer>();
        fb.head = caster.head;
        fb.place = place;

        // open book (a scene root, placed in front of you when opened)
        Transform panel = new GameObject("FishBookOpen").transform;
        Prim(PrimitiveType.Cube, "BackCover", panel, new Vector3(0, 0, 0.03f), new Vector3(1.6f, 1.02f, 0.02f), coverMat);
        foreach (int side in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Page", panel, new Vector3(side * 0.39f, 0, 0.015f), new Vector3(0.77f, 0.95f, 0.012f), pagesMat);
        Prim(PrimitiveType.Cube, "Fold", panel, new Vector3(0, 0, 0.008f), new Vector3(0.012f, 0.95f, 0.004f), Mat("BookFold", new Color(0.7f, 0.64f, 0.52f)));
        fb.title = Text("Title", panel, new Vector3(-0.39f, 0.38f, -0.005f), new Vector2(0.68f, 0.1f), "", ink, 1.1f);
        fb.progress = Text("Progress", panel, new Vector3(0.39f, 0.38f, -0.005f), new Vector2(0.68f, 0.1f), "", ink, 0.8f);
        var entries = new List<FishBook.Entry>();
        var kinds = new[] { LakeKinds2(), FishKinds2(1), FishKinds2(2) };
        for (int p = 0; p < 3; p++)
            for (int k = 0; k < kinds[p].Length; k++)
            {
                var kind = kinds[p][k];
                float px = k < 3 ? -0.39f : 0.39f, y = 0.17f - (k % 3) * 0.27f;
                Transform slot = new GameObject("Slot " + kind.name).transform;
                slot.SetParent(panel, false);
                slot.localPosition = new Vector3(px - 0.15f, y, -0.07f);
                var names = FishNames.TryGetValue(kind.name, out var nm) ? nm : (kind.name, kind.name);
                TextMeshPro label = Text("Label " + kind.name, panel, new Vector3(px + 0.17f, y, -0.005f), new Vector2(0.36f, 0.2f), "???", ink, 0.9f);
                entries.Add(new FishBook.Entry
                {
                    id = kind.name, fi = names.Item1, en = names.Item2, place = p,
                    colour = BookFish(slot, kind, false), silhouette = BookFish(slot, kind, true), label = label,
                });
            }
        fb.entries = entries.ToArray();
        // bookmarks on top: lake, sea, river
        string[] fi = { "Järvi", "Meri", "Joki" }, en = { "Lake", "Sea", "River" };
        var tabs = new List<MenuButton>();
        for (int i = 0; i < 3; i++)
        {
            MenuButton tab = MakeMenuButton(panel, "Bookmark " + en[i], new Vector3(-0.5f + i * 0.5f, 0.53f, -0.005f), fi[i], Mat("Bookmark" + i, fb.tabColours[i]), MenuButton.Action.Custom, null, 0.3f);
            LocalizeLabel(tab, fi[i], en[i]);
            tab.normalColor = fb.tabColours[i];
            tab.hoverColor = Color.Lerp(fb.tabColours[i], Color.white, 0.5f);
            tabs.Add(tab);
        }
        fb.tabs = tabs.ToArray();
        MenuButton close = MakeMenuButton(panel, "Close", new Vector3(0, -0.58f, -0.005f), "Sulje", Mat("BookClose", new Color(0.45f, 0.22f, 0.12f)), MenuButton.Action.Custom, null, 0.3f);
        LocalizeLabel(close, "Sulje", "Close");
        close.normalColor = new Color(0.45f, 0.22f, 0.12f);
        close.hoverColor = new Color(0.8f, 0.45f, 0.2f);
        fb.closeButton = close;
        foreach (var r in panel.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fb.panel = panel.gameObject;
        panel.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ texts

    static void Fishing2Texts(int place, FishingGame game, Transform player)
    {
        string[] titleFi = { "Järvi", "Meri", "Joki" }, titleEn = { "The Lake", "The Sea", "The River" };
        string[] nameFi = { "Järvi", "Meri", "Joki" }, nameEn = { "lake", "sea", "river" };
        string[] perkFi =
        {
            "Järvi on rauhallinen, ja kalat lisääntyvät kohtalaisesti.",
            "Avomerellä kalat ovat isoja ja vahvoja – ne taistelevat kovemmin ja lisääntyvät hitaasti. Kauempana näet ehkä orkoja, ja saarella lepää hylkeitä.",
            "Joen virta vetää kalaa koko ajan alavirtaan (oikealle), mutta joessa kalat lisääntyvät nopeasti. Katso, miten lohet hyppivät ylävirtaan!",
        };
        string[] perkEn =
        {
            "The lake is calm, and the fish breed at a medium rate.",
            "Out at sea the fish are big and strong – they fight harder and breed slowly. Further out you might see orcas, and seals rest on the island.",
            "The river's current keeps pulling the fish downstream (to your right), but in a river fish breed fast. Watch the salmon leaping upstream!",
        };
        const string howFi = "<size=85%>Näin kalastat: katso pyörteeseen ja pidä nappia painettuna – mitä kauemmin pidät, sitä kauemmas heität. Päästä irti heittääksesi. Kun kala tarttuu, se kelataan automaattisesti – mutta se yrittää karata vasemmalle tai oikealle. " +
                             "Kallista päätä vastakkaiseen suuntaan, jotta kala pysyy pisteiden keskellä. Jos se on liian kauan sivussa, se pääsee karkuun.</size>";
        const string howEn = "<size=85%>How to fish: look at a swirl and hold the button – the longer you hold, the further you throw. Let go to cast. When a fish bites it is reeled in automatically – but it tries to escape to the left or right. " +
                             "Tilt your head the other way to keep it in the middle of the dots. If it stays to the side too long, it gets away.</size>";
        game.instructions = InstructionScreen(player, "Fishing2_" + place, titleFi[place], titleEn[place],
            "Onko reilua ottaa niin paljon kuin voi – jos kaikki muutkin tekevät niin?\n\n" +
            "Jaat kalat kolmen muun kalastajan kanssa. Jokainen pyydetty kala on yksi kala vähemmän kaikille, ja kalat voivat lisääntyä vain, jos niitä jää tarpeeksi. " +
            "Pyydä <b>10 kalaa 5 kierroksessa</b>, niin voitat palkinnon. Joka kierroksella päätät, montako kalaa otat: 0, 1 vai 2.\n" + perkFi[place] + "\n\n" + howFi + "\n<b>Sinä päätät!</b>",
            "Is it fair to take as much as you can – if everybody else does it too?\n\n" +
            "You share the fish with three other fishers. Every fish someone catches is one fish less for everybody, and the fish can only breed if enough of them are left. " +
            "Catch <b>10 fish in 5 rounds</b> and you win a prize. Each round you decide how many fish you take: 0, 1 or 2.\n" + perkEn[place] + "\n\n" + howEn + "\n<b>You decide!</b>", null, true);
        game.freeInstructions = InstructionScreen(player, "Fishing2Free_" + place, "Vapaa kalastus", "Free fishing",
            "Kalasta niin paljon kuin haluat – kaloja riittää.\n" + perkFi[place] + "\n<b>Veneessäsi on kalakirja:</b> katso sitä ja napauta. Jokainen uusi kalalaji, jonka saat, lisätään kirjaan.\n\n" + howFi + "\n<size=85%>Valikosta pääset takaisin luokkahuoneeseen.</size>",
            "Fish as much as you like – there are plenty of fish.\n" + perkEn[place] + "\n<b>There is a fish book in your boat:</b> look at it and tap. Every new kind of fish you catch is added to it.\n\n" + howEn + "\n<size=85%>The menu takes you back to the classroom.</size>", null, false);
        if (game.lakeDead)
            foreach (var t in game.lakeDead.panel.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "Title") Localize(t, nameFi[place] + " on kuollut", "The " + nameEn[place] + " is dead");
    }

    /// The row of small dots in your view while you reel a fish in; the middle ones mark the safe area.
    static void FightHud(FishingCaster c, Transform hud)
    {
        Transform f = new GameObject("FightHUD").transform;
        f.SetParent(hud, false);
        f.localPosition = new Vector3(0, 0.075f, 0);
        Material dot = Mat("FightDot", new Color(1f, 1f, 1f, 0.45f), "Sprites/Default");
        Material mid = Mat("FightDotMiddle", new Color(0.65f, 1f, 0.7f, 0.9f), "Sprites/Default");
        for (int i = -4; i <= 4; i++)
        {
            bool m = Mathf.Abs(i) <= 1;
            Prim(PrimitiveType.Sphere, "Dot", f, new Vector3(i * 0.035f, 0, 0), Vector3.one * (m ? 0.011f : 0.008f), m ? mid : dot);
        }
        GameObject marker = Prim(PrimitiveType.Sphere, "FishMarker", f, new Vector3(0, 0, -0.002f), new Vector3(0.024f, 0.016f, 0.01f), Mat("FightMarker", new Color(0.45f, 1f, 0.5f), "Sprites/Default"));
        foreach (var r in f.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        c.fightHud = f.gameObject;
        c.fightMarker = marker.transform;
        c.fightMarkerRenderer = marker.GetComponent<Renderer>();
        c.fightHudHalfWidth = 0.14f;
    }

    // ------------------------------------------------------------------ water

    static Material WaterMat2(string name, Color body, float waveAmp, float waveLength, float foam, Vector2 flowDir, float flowSpeed,
                              float rippleStrength, float rippleScale, Vector4 calm)
    {
        Material m = Mat(name, body, "Ethics/Water");
        m.SetTexture("_NormalMap", WaterRippleTex());
        m.SetColor("_SkyColor", Sky2);
        m.SetColor("_HorizonColor", Horizon2);
        m.SetFloat("_WaveAmp", waveAmp);
        m.SetFloat("_WaveLength", waveLength);
        m.SetFloat("_Foam", foam);
        m.SetVector("_Flow", new Vector4(flowDir.x, flowDir.y, flowSpeed, 0));
        m.SetFloat("_RippleStrength", rippleStrength);
        m.SetFloat("_RippleScale", rippleScale);
        m.SetVector("_CalmCenter", calm);
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }

    /// Tileable ripple normal map (sum of waves with whole-number frequencies, so it repeats without seams).
    static Texture2D WaterRippleTex()
    {
        string path = Root + "/Textures/WaterRipples_N.png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing) return existing;
        const int n = 256;
        var rng = new System.Random(77);
        var waves = new List<(int fx, int fy, float a, float ph)>();
        for (int i = 0; i < 26; i++)
        {
            int fx = rng.Next(-9, 10), fy = rng.Next(-9, 10);
            if (fx == 0 && fy == 0) continue;
            float f = Mathf.Sqrt(fx * fx + fy * fy);
            waves.Add((fx, fy, 1f / (f + 1.5f), (float)rng.NextDouble() * 6.283f));
        }
        var tex = new Texture2D(n, n, TextureFormat.RGB24, false);
        var px = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n, dx = 0, dy = 0;
                foreach (var w in waves)
                {
                    float c = Mathf.Cos(6.283f * (w.fx * u + w.fy * v) + w.ph) * w.a * 6.283f;
                    dx += c * w.fx; dy += c * w.fy;
                }
                Vector3 nrm = new Vector3(-dx * 0.02f, -dy * 0.02f, 1f).normalized;
                px[y * n + x] = new Color(nrm.x * 0.5f + 0.5f, nrm.y * 0.5f + 0.5f, nrm.z * 0.5f + 0.5f);
            }
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.NormalMap; ti.wrapMode = TextureWrapMode.Repeat; ti.maxTextureSize = 256;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    /// Flat grid for the water, much finer in the middle (around you) than at the edges, so the waves look smooth up close.
    static Mesh WaterGrid(string name, float size, int n, float power)
    {
        var verts = new List<Vector3>();
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n * 2f - 1f, v = j / (float)n * 2f - 1f;
                verts.Add(new Vector3(Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), power) * size / 2f, 0f, Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), power) * size / 2f));
            }
        return GridMesh(name, verts, n, n);
    }

    static Mesh RectGrid(string name, float sx, float sz, int nx, int nz)
    {
        var verts = new List<Vector3>();
        for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
                verts.Add(new Vector3((i / (float)nx - 0.5f) * sx, 0f, (j / (float)nz - 0.5f) * sz));
        return GridMesh(name, verts, nx, nz);
    }

    static Mesh GridMesh(string name, List<Vector3> verts, int nx, int nz)
    {
        var tris = new List<int>();
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        Mesh m = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(verts);
        m.SetTriangles(tris, 0);
        var nrm = new Vector3[verts.Count];
        for (int i = 0; i < nrm.Length; i++) nrm[i] = Vector3.up;
        m.normals = nrm;
        m.RecalculateBounds();
        Bounds bb = m.bounds; bb.Expand(new Vector3(0, 4f, 0)); m.bounds = bb;   // waves move the vertices up and down
        return SaveMesh(m, MeshDir + "/" + name + ".asset");
    }

    static Mesh SaveMesh(Mesh m, string path)
    {
        EnsureFolder(MeshDir);
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing == null) { AssetDatabase.CreateAsset(m, path); return m; }
        existing.Clear();
        EditorUtility.CopySerialized(m, existing);
        EditorUtility.SetDirty(existing);
        return existing;
    }

    static GameObject MeshObject(string name, Transform parent, Mesh mesh, params Material[] mats)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = g.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    // ------------------------------------------------------------------ ground and grass

    /// Height field mesh over quads (4 vertex indices each), split in two materials (sand/gravel below `sandBelow`, grass above).
    static Mesh GroundMesh(string name, List<Vector3> verts, List<int> quads, float sandBelow, float uvScale)
    {
        var sand = new List<int>(); var grass = new List<int>();
        for (int q = 0; q < quads.Count; q += 4)
        {
            int a = quads[q], b = quads[q + 1], c = quads[q + 2], d = quads[q + 3];
            float h = (verts[a].y + verts[b].y + verts[c].y + verts[d].y) / 4f;
            var list = h < sandBelow ? sand : grass;
            list.Add(a); list.Add(c); list.Add(b);
            list.Add(b); list.Add(c); list.Add(d);
        }
        var uv = new List<Vector2>();
        foreach (var v in verts) uv.Add(new Vector2(v.x, v.z) / uvScale);
        Mesh m = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        m.SetVertices(verts);
        m.SetUVs(0, uv);
        m.subMeshCount = 2;
        m.SetTriangles(sand, 0);
        m.SetTriangles(grass, 1);
        m.RecalculateNormals();
        m.RecalculateTangents();
        m.RecalculateBounds();
        return SaveMesh(m, MeshDir + "/" + name + ".asset");
    }

    static Material[] GroundMats(string prefix)
    {
        return new[]
        {
            TexMat(prefix + "Sand", "Ground079S", Vector2.one, new Color(0.9f, 0.85f, 0.75f), 0.05f),
            TexMat(prefix + "Grass", "Grass005", Vector2.one, new Color(0.85f, 0.95f, 0.8f), 0.04f),
        };
    }

    /// Blade texture for the grass cards: many thin, slightly curved blades on a transparent background.
    static Texture2D GrassBladeTex()
    {
        string own = Root + "/Textures/GrassCard.png";   // a downloaded grass card texture is used if it is there
        Texture2D user = AssetDatabase.LoadAssetAtPath<Texture2D>(own);
        if (user) return user;
        string path = Root + "/Textures/GrassBlades.png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing) return existing;
        const int w = 256, h = 256;
        var px = new Color[w * h];
        Color fill = new Color(0.3f, 0.45f, 0.18f, 0f);
        for (int i = 0; i < px.Length; i++) px[i] = fill;
        var rng = new System.Random(31);
        float R() => (float)rng.NextDouble();
        for (int b = 0; b < 70; b++)
        {
            float x0 = 10 + R() * (w - 20), height = h * (0.45f + R() * 0.53f), width = 2.5f + R() * 3.5f, bend = (R() - 0.5f) * 60f;
            Color root = Color.Lerp(new Color(0.16f, 0.28f, 0.08f), new Color(0.24f, 0.32f, 0.1f), R());
            Color tip = Color.Lerp(new Color(0.45f, 0.62f, 0.22f), new Color(0.7f, 0.72f, 0.35f), R() * R());
            for (int y = 0; y < height; y++)
            {
                float t = y / height;
                float cx = x0 + bend * t * t;
                float half = width * (1f - t) * 0.5f + 0.4f;
                for (int x = Mathf.FloorToInt(cx - half - 1); x <= Mathf.CeilToInt(cx + half + 1); x++)
                {
                    if (x < 0 || x >= w) continue;
                    float cover = Mathf.Clamp01(half + 0.5f - Mathf.Abs(x - cx));
                    if (cover <= 0f) continue;
                    int k = y * w + x;
                    Color c = Color.Lerp(root, tip, t) * (0.85f + 0.3f * Mathf.Abs(x - cx) / (half + 0.5f));
                    float a = Mathf.Max(px[k].a, cover);
                    px[k] = Color.Lerp(px[k], c, cover);
                    px[k].a = a;
                }
            }
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(px); tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.alphaIsTransparency = true; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.maxTextureSize = 256;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material GrassCardMat(string name, Color tint, float wind)
    {
        Material m = Mat(name, tint, "Ethics/Grass");
        m.mainTexture = GrassBladeTex();
        m.SetFloat("_Cutoff", 0.45f);
        m.SetFloat("_Wind", wind);
        return m;
    }

    /// Scatter grass tufts (three crossed cards each) where `sample` returns a ground position, merged into a few big meshes (world space).
    static void GrassField(Transform parent, string name, int count, System.Func<System.Random, Vector3?> sample, Vector2 width, Vector2 height, Material mat, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var cols = new List<Color>(); var nrms = new List<Vector3>(); var tris = new List<int>();
        int part = 0;
        void Flush()
        {
            if (verts.Count == 0) return;
            Mesh m = new Mesh { name = name + part };
            m.SetVertices(verts); m.SetUVs(0, uvs); m.SetColors(cols); m.SetNormals(nrms); m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            GameObject g = MeshObject(name + " " + part, parent, SaveMesh(m, MeshDir + "/" + name + part + ".asset"), mat);
            g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            part++;
            verts.Clear(); uvs.Clear(); cols.Clear(); nrms.Clear(); tris.Clear();
        }
        int tries = 0;
        for (int placed = 0; placed < count && tries < count * 6; tries++)
        {
            Vector3? s = sample(rng);
            if (s == null) continue;
            placed++;
            Vector3 p = s.Value;
            float w = Mathf.Lerp(width.x, width.y, R()), h = Mathf.Lerp(height.x, height.y, R()), yaw = R() * 180f;
            Color tint = Color.Lerp(new Color(0.85f, 0.95f, 0.8f), new Color(1.1f, 1.05f, 0.75f), R() * R());
            for (int c = 0; c < 3; c++)
            {
                Quaternion q = Quaternion.Euler(0f, yaw + c * 60f, 0f);
                Vector3 right = q * Vector3.right * w * 0.5f, up = Vector3.up * h, nrm = q * Vector3.forward;
                Vector3 lean = q * Vector3.forward * (R() - 0.5f) * h * 0.3f;
                int o = verts.Count;
                verts.Add(p - right); verts.Add(p + right); verts.Add(p - right + up + lean); verts.Add(p + right + up + lean);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(0, 1)); uvs.Add(new Vector2(1, 1));
                Color root = tint; root.a = 0f; Color top = tint; top.a = 1f;
                cols.Add(root); cols.Add(root); cols.Add(top); cols.Add(top);
                for (int k = 0; k < 4; k++) nrms.Add(nrm);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1); tris.Add(o + 1); tris.Add(o + 2); tris.Add(o + 3);
            }
            if (verts.Count > 60000) Flush();
        }
        Flush();
    }

    static float Noise2(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + 100f, z * scale + 37f);

    // ------------------------------------------------------------------ lake (Fishing 2)

    static float LakeGround2(float x, float z)
    {
        float r = Mathf.Sqrt(x * x + z * z);
        float h = Mathf.Lerp(-1.4f, 0.8f, Mathf.SmoothStep(0f, 1f, (r - 57f) / 15f));   // beach: the water's edge is at about 64 m
        float k = Mathf.Clamp01((r - 72f) / 25f);
        h += (Noise2(x, z, 0.045f) - 0.5f) * 1.6f * k + Mathf.Clamp01((r - 95f) / 70f) * 9f;   // meadow, then rising towards the hills
        Vector2 d = new Vector2(Mathf.Sin(RiverAngle * Mathf.Deg2Rad), Mathf.Cos(RiverAngle * Mathf.Deg2Rad));
        float along = x * d.x + z * d.y, lat = Mathf.Abs(x * d.y - z * d.x);
        if (along > 50f) h = Mathf.Lerp(-1.3f, h, Mathf.SmoothStep(0f, 1f, (lat - 5f) / 3f));   // the river's channel
        return h;
    }

    static void Lake2Environment(Transform env)
    {
        LakeEnvironment(env);
        var rng = new System.Random(44);
        // water: waves, ripples, reflections
        Transform ws = env.Find("WaterSurface");
        ws.localScale = Vector3.one;
        ws.GetComponent<MeshFilter>().sharedMesh = WaterGrid("WaterGrid_Lake", 460f, 150, 2.4f);
        ws.GetComponent<Renderer>().sharedMaterial = WaterMat2("Water2_Lake", new Color(0.05f, 0.3f, 0.36f, 0.45f), 0.045f, 7f, 0f, Vector2.zero, 0f, 0.42f, 0.11f, new Vector4(0, -0.75f, 2.5f, 9f));
        Transform riverWater = env.Find("River/RiverWater");
        if (riverWater)
        {
            Vector2 down = -new Vector2(Mathf.Sin(RiverAngle * Mathf.Deg2Rad), Mathf.Cos(RiverAngle * Mathf.Deg2Rad));   // flows into the lake
            riverWater.GetComponent<Renderer>().sharedMaterial = WaterMat2("Water2_LakeRiver", new Color(0.07f, 0.3f, 0.32f, 0.5f), 0f, 3f, 0f, down, 1.4f, 0.8f, 0.2f, new Vector4(0, 0, 0, 1));
        }
        // the flat green spheres around the shore become a real meadow
        var children = new List<Transform>();
        foreach (Transform c in env) children.Add(c);
        foreach (Transform c in children) if (c.name == "Shore") Object.DestroyImmediate(c.gameObject);
        Material hillGrass = TexMat("Hill2Grass", "Grass005", new Vector2(10f, 5f), new Color(0.7f, 0.85f, 0.68f), 0.03f);
        foreach (Transform c in env)
        {
            if (c.name != "Hill") continue;
            Renderer hr = c.GetComponent<Renderer>();
            if (hr && (hr.sharedMaterial.name.StartsWith("HillA") || hr.sharedMaterial.name.StartsWith("HillB"))) hr.sharedMaterial = hillGrass;
        }
        // polar height field from the shallows out to the hills
        var verts = new List<Vector3>(); var quads = new List<int>();
        var radii = new List<float>();
        for (float r = 55f; r < 240f; r += r < 80f ? 1.2f : r < 120f ? 3f : 7f) radii.Add(r);
        const int seg = 200;
        for (int i = 0; i < radii.Count; i++)
            for (int s = 0; s <= seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                float x = Mathf.Sin(a) * radii[i], z = Mathf.Cos(a) * radii[i];
                verts.Add(new Vector3(x, LakeGround2(x, z), z));
            }
        for (int i = 0; i < radii.Count - 1; i++)
            for (int s = 0; s < seg; s++)
            {
                int a = i * (seg + 1) + s;
                quads.Add(a); quads.Add(a + 1); quads.Add(a + seg + 1); quads.Add(a + seg + 2);
            }
        MeshObject("Ground", env, GroundMesh("LakeGround2", verts, quads, 0.25f, 3.5f), GroundMats("Lake2"));
        // put the plants, rocks and trees around the shore on the new ground
        foreach (Transform c in env)
        {
            if (c.name == "Hut" || c.name == "River" || c.name == "Hill" || c.name == "Mountain" || c.name == "Ground" || c.name == "WaterSurface" || c.name == "LakeBed") continue;
            Vector3 p = c.position;
            float r = new Vector2(p.x, p.z).magnitude;
            if (r > 60f && r < 130f) c.position = new Vector3(p.x, LakeGround2(p.x, p.z) - 0.12f, p.z);
        }
        // reeds in the shallows, tall grass and meadow grass on the shore
        bool NearHut(float x, float z)
        {
            foreach (float a in new[] { 8f, 140f, 215f, 300f })
            {
                Vector3 hp = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, ShoreRadius - 12f);
                if ((new Vector2(x, z) - new Vector2(hp.x, hp.z)).magnitude < 9f) return true;
            }
            return false;
        }
        Vector3? Ring(System.Random g, float r0, float r1, float hMin, float hMax)
        {
            float a = (float)g.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(r0, r1, (float)g.NextDouble());
            float x = Mathf.Sin(a) * r, z = Mathf.Cos(a) * r, h = LakeGround2(x, z);
            if (h < hMin || h > hMax || NearHut(x, z)) return null;
            return new Vector3(x, h - 0.03f, z);
        }
        Transform grass = new GameObject("Grass").transform;
        grass.SetParent(env, false);
        GrassField(grass, "LakeReeds", 1400, g => Ring(g, 60f, 66f, -0.7f, 0.15f), new Vector2(0.6f, 1.0f), new Vector2(1.2f, 2.0f), GrassCardMat("Reeds2", new Color(0.95f, 0.92f, 0.62f), 0.12f), rng);
        GrassField(grass, "LakeGrass", 5200, g => Ring(g, 63f, 98f, 0.05f, 4f), new Vector2(0.7f, 1.3f), new Vector2(0.35f, 0.8f), GrassCardMat("Grass2", Color.white, 0.08f), rng);
    }

    // ------------------------------------------------------------------ sea

    static void SeaEnvironment(Transform env)
    {
        var rng = new System.Random(52);
        float R() => (float)rng.NextDouble();
        GameObject water = MeshObject("WaterSurface", env, WaterGrid("WaterGrid_Sea", 3200f, 170, 2.6f),
            WaterMat2("Water2_Sea", new Color(0.03f, 0.2f, 0.32f, 0.55f), 0.24f, 15f, 0.35f, Vector2.zero, 0f, 0.5f, 0.09f, new Vector4(0, -0.75f, 3f, 26f)));
        water.GetComponent<Renderer>().sharedMaterial.SetFloat("_Reflect", 0.9f);
        water.GetComponent<Renderer>().sharedMaterial.SetFloat("_SunSpec", 0.7f);
        Prim(PrimitiveType.Plane, "SeaBed", env, new Vector3(0, -9f, 0), new Vector3(60, 1, 60), Mat("SeaBed", new Color(0.3f, 0.3f, 0.24f)));
        // a few rocks and kelp on the bottom under you
        for (int i = 0; i < 40; i++)
        {
            Vector3 p = new Vector3((R() - 0.5f) * 50f, -9f, (R() - 0.3f) * 50f);
            if (NatureModel(env, R() < 0.5f ? "Rock_Medium_1" : "Rock_Medium_3", p, R() * 360f, 1f + R() * 2f) == null)
                Prim(PrimitiveType.Sphere, "Stone", env, p, new Vector3(1 + R() * 2, 0.6f + R(), 1 + R() * 2), Mat("Rock", new Color(0.4f, 0.4f, 0.38f)));
        }
        Material kelp = Mat("Kelp", new Color(0.25f, 0.32f, 0.12f));
        for (int i = 0; i < 60; i++)
        {
            Vector3 p = new Vector3((R() - 0.5f) * 46f, -9f, (R() - 0.3f) * 46f);
            if (new Vector2(p.x, p.z).magnitude < 4f) continue;
            float hh = 2f + R() * 4f;
            Prim(PrimitiveType.Cube, "Kelp", env, p + Vector3.up * hh / 2f, new Vector3(0.08f, hh, 0.25f), kelp, rot: Quaternion.Euler(R() * 14f - 7f, R() * 180f, R() * 14f - 7f));
        }
        Island(env, new Vector3(-48f, 0f, 62f), rng);
        Ferry(env);
        // a far coast on the left and some rocks on the horizon, so the sea has a scale
        Material coastRock = Mat("CoastRock", new Color(0.42f, 0.44f, 0.46f)), coastGreen = Mat("CoastForest", new Color(0.26f, 0.36f, 0.26f));
        for (int i = 0; i < 9; i++)
        {
            float a = -125f + i * 11f + R() * 6f, d = 750f + R() * 250f;
            GameObject m = new GameObject("Coast");
            m.transform.SetParent(env, false);
            m.transform.position = Quaternion.Euler(0, a, 0) * new Vector3(0, -4f, d);
            m.transform.rotation = Quaternion.Euler(0, R() * 360f, 0);
            float h = 35f + R() * 60f;
            m.transform.localScale = new Vector3(h * 2.2f, h, h * 2f);
            m.AddComponent<MeshFilter>().sharedMesh = MountainMesh(i % 3);
            m.AddComponent<MeshRenderer>().sharedMaterials = new[] { coastGreen, coastRock, coastRock };
        }
        foreach (float a in new[] { 70f, 150f, 200f })
        {
            Vector3 p = Quaternion.Euler(0, a + R() * 10f, 0) * new Vector3(0, -1f, 160f + R() * 80f);
            GameObject rock = NatureModel(env, "Rock_Medium_2", p, R() * 360f, 6f + R() * 4f);
            if (!rock) Prim(PrimitiveType.Sphere, "SeaRock", env, p, new Vector3(8, 5, 7), coastRock);
        }
    }

    /// A big ferry passing far away (Kenney ocean liner, scaled to about 110 m), back and forth.
    static void Ferry(Transform env)
    {
        string path = WaterKit + "ship-ocean-liner.fbx";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;
        Transform ship = new GameObject("Ferry").transform;
        ship.SetParent(env, false);
        GameObject m = Kit(path, ship, Vector3.zero, Quaternion.identity, 1f);
        Bounds b = WorldBounds(m);
        if (b.size.x > b.size.z) m.transform.localRotation = Quaternion.Euler(0, 90, 0);
        b = WorldBounds(m);
        float sc = 110f / Mathf.Max(b.size.z, 0.01f);
        m.transform.localScale *= sc;
        b = WorldBounds(m);
        m.transform.position += new Vector3(-b.center.x, -b.min.y - b.size.y * 0.12f, -b.center.z);   // a bit of the hull under water
        foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ShipPass pass = ship.gameObject.AddComponent<ShipPass>();
        pass.from = new Vector3(-850f, 0f, 580f); pass.to = new Vector3(850f, 0f, 520f);
        ship.position = Vector3.Lerp(pass.from, pass.to, pass.startAt);
        ship.rotation = Quaternion.LookRotation(pass.to - pass.from);
    }

    /// Small rocky island with a sandy beach, grass, a few trees and seals resting on the near side.
    static void Island(Transform env, Vector3 c, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        Transform isl = new GameObject("Island").transform;
        isl.SetParent(env, false);
        isl.position = c;
        float Height(float x, float z)
        {
            float r = new Vector2(x / 1.25f, z).magnitude;
            float h = Mathf.Lerp(-1.2f, 0.6f, Mathf.SmoothStep(0f, 1f, (16f - r) / 4f));
            h += Mathf.Clamp01((12f - r) / 9f) * (2.4f + (Noise2(x, z, 0.12f) - 0.5f) * 2f);
            return h;
        }
        var verts = new List<Vector3>(); var quads = new List<int>();
        const int n = 48; const float size = 46f;
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = (i / (float)n - 0.5f) * size, z = (j / (float)n - 0.5f) * size;
                verts.Add(new Vector3(x, Height(x, z), z));
            }
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i;
                quads.Add(a); quads.Add(a + 1); quads.Add(a + n + 1); quads.Add(a + n + 2);
            }
        MeshObject("IslandGround", isl, GroundMesh("IslandGround", verts, quads, 0.9f, 3f), GroundMats("Island"));
        Mesh crown = CrownMesh();
        Material trunk = Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f));
        Material leaves = Mat("LeavesC", new Color(0.2f, 0.38f, 0.22f));
        for (int i = 0; i < 6; i++)
        {
            float x = (R() - 0.5f) * 12f, z = (R() - 0.2f) * 10f;
            Tree(isl, new Vector3(x, Height(x, z), z), 0.9f + R() * 0.5f, crown, trunk, leaves);
        }
        for (int i = 0; i < 16; i++)
        {
            float a = R() * Mathf.PI * 2f, r = 13f + R() * 6f;
            float x = Mathf.Sin(a) * r * 1.25f, z = Mathf.Cos(a) * r;
            NatureModel(isl, i % 2 == 0 ? "Rock_Medium_1" : "Rock_Medium_2", new Vector3(x, Height(x, z) - 0.3f, z), R() * 360f, 1.2f + R() * 1.6f);
        }
        GrassField(isl, "IslandGrass", 900, g =>
        {
            float x = ((float)g.NextDouble() - 0.5f) * 36f, z = ((float)g.NextDouble() - 0.5f) * 30f, h = Height(x, z);
            return h > 0.95f ? new Vector3(x, h - 0.03f, z) + c : (Vector3?)null;
        }, new Vector2(0.6f, 1.1f), new Vector2(0.3f, 0.6f), GrassCardMat("IslandGrass2", new Color(1f, 1f, 0.85f), 0.14f), rng);
        // seals on the beach facing you (the sea), two more swimming with their heads out
        Vector3 toYou = (-c).normalized;
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.Atan2(toYou.x, toYou.z) + (R() - 0.5f) * 1.6f;
            float r = 14.5f + R() * 2f;
            float x = Mathf.Sin(a) * r * 1.25f, z = Mathf.Cos(a) * r;
            GameObject s = Seal(isl, i);
            s.transform.localPosition = new Vector3(x, Mathf.Max(0.05f, Height(x, z)) + 0.05f, z);
            s.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(x, z) * Mathf.Rad2Deg + (R() - 0.5f) * 70f, 0);
        }
        for (int i = 0; i < 2; i++)
        {
            GameObject s = Seal(isl, 10 + i);
            s.transform.localPosition = new Vector3(toYou.x * (22f + i * 5f) + i * 6f, -0.32f, toYou.z * (22f + i * 5f));
            s.transform.localRotation = Quaternion.Euler(-25f, R() * 360f, 0);
        }
    }

    /// Animal model: a downloaded one from Assets/Ethics/Animals if it is there (scaled to `length`, nose = +Z), else null.
    static GameObject AnimalModel(string name, Transform parent, float length)
    {
        foreach (string ext in new[] { ".fbx", ".obj", ".FBX" })
        {
            string path = AnimalDir + "/" + name + ext;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
            GameObject holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            GameObject m = Kit(path, holder.transform, Vector3.zero, Quaternion.identity, 1f);
            Bounds b = WorldBounds(m);
            if (b.size.x > b.size.z) m.transform.localRotation = Quaternion.Euler(0, 90, 0);   // longest side along Z
            b = WorldBounds(m);
            float sc = length / Mathf.Max(b.size.z, 0.01f);
            m.transform.localScale *= sc;
            b = WorldBounds(m);
            m.transform.position -= b.center - holder.transform.position;
            foreach (var r in m.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return holder;
        }
        return null;
    }

    static GameObject Orca(Transform parent, int i)
    {
        GameObject model = AnimalModel("Orca", parent, 6.5f);
        if (model) { model.name = "Orca " + (i + 1); return model; }
        GameObject o = new GameObject("Orca " + (i + 1));
        o.transform.SetParent(parent, false);
        Material black = Mat("OrcaBlack", new Color(0.05f, 0.05f, 0.06f)); black.SetFloat("_Glossiness", 0.65f);
        Material white = Mat("OrcaWhite", new Color(0.92f, 0.92f, 0.9f)); white.SetFloat("_Glossiness", 0.5f);
        Transform t = o.transform;
        Prim(PrimitiveType.Sphere, "Body", t, Vector3.zero, new Vector3(1.5f, 1.6f, 6.0f), black);
        Prim(PrimitiveType.Sphere, "Belly", t, new Vector3(0, -0.38f, 0.7f), new Vector3(1.15f, 1.0f, 4.0f), white);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Sphere, "EyePatch", t, new Vector3(s * 0.6f, 0.28f, 1.9f), new Vector3(0.2f, 0.32f, 0.75f), white);
            Prim(PrimitiveType.Sphere, "Flipper", t, new Vector3(s * 0.95f, -0.55f, 1.3f), new Vector3(1.1f, 0.12f, 0.6f), black, rot: Quaternion.Euler(0, s * 25f, s * -20f));
            Prim(PrimitiveType.Sphere, "Fluke", t, new Vector3(s * 0.65f, 0.05f, -3.55f), new Vector3(1.4f, 0.1f, 0.6f), black, rot: Quaternion.Euler(0, s * -30f, 0));
        }
        Prim(PrimitiveType.Sphere, "SaddlePatch", t, new Vector3(0, 0.62f, -0.6f), new Vector3(0.9f, 0.4f, 1.0f), Mat("OrcaGrey", new Color(0.55f, 0.55f, 0.56f)));
        Prim(PrimitiveType.Sphere, "Tail", t, new Vector3(0, 0.05f, -2.7f), new Vector3(0.6f, 0.7f, 2.2f), black);
        Prim(PrimitiveType.Cube, "DorsalFin", t, new Vector3(0, 1.35f, -0.35f), new Vector3(0.1f, 1.5f, 0.55f), black, rot: Quaternion.Euler(-22f, 0, 0));
        Prim(PrimitiveType.Cube, "DorsalFinBase", t, new Vector3(0, 0.85f, -0.1f), new Vector3(0.14f, 0.5f, 1.0f), black, rot: Quaternion.Euler(-10f, 0, 0));
        foreach (var r in o.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return o;
    }

    static GameObject Seal(Transform parent, int i)
    {
        GameObject model = AnimalModel("Seal", parent, 1.6f);
        if (model) { model.name = "Seal " + (i + 1); model.AddComponent<SealIdle>(); return model; }
        GameObject s = new GameObject("Seal " + (i + 1));
        s.transform.SetParent(parent, false);
        Material fur = Mat(i % 3 == 0 ? "SealLight" : "SealGrey", i % 3 == 0 ? new Color(0.62f, 0.58f, 0.52f) : new Color(0.38f, 0.38f, 0.4f));
        fur.SetFloat("_Glossiness", 0.55f);
        Material dark = Mat("SealDark", new Color(0.12f, 0.12f, 0.13f));
        Transform t = s.transform;
        Prim(PrimitiveType.Sphere, "Body", t, new Vector3(0, 0.22f, 0), new Vector3(0.55f, 0.45f, 1.5f), fur);
        Prim(PrimitiveType.Sphere, "Hips", t, new Vector3(0, 0.16f, -0.55f), new Vector3(0.38f, 0.3f, 0.6f), fur);
        foreach (int k in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Sphere, "RearFlipper", t, new Vector3(k * 0.1f, 0.12f, -0.9f), new Vector3(0.18f, 0.06f, 0.32f), fur, rot: Quaternion.Euler(0, k * 20f, 0));
            Prim(PrimitiveType.Sphere, "Flipper", t, new Vector3(k * 0.27f, 0.06f, 0.3f), new Vector3(0.12f, 0.05f, 0.28f), fur, rot: Quaternion.Euler(0, k * 30f, 0));
        }
        Transform head = new GameObject("Head").transform;
        head.SetParent(t, false);
        head.localPosition = new Vector3(0, 0.36f, 0.62f);
        Prim(PrimitiveType.Sphere, "Skull", head, new Vector3(0, 0.02f, 0.12f), new Vector3(0.32f, 0.3f, 0.36f), fur);
        Prim(PrimitiveType.Sphere, "Snout", head, new Vector3(0, -0.02f, 0.3f), new Vector3(0.18f, 0.15f, 0.16f), fur);
        foreach (int k in new[] { -1, 1 }) Prim(PrimitiveType.Sphere, "Eye", head, new Vector3(k * 0.09f, 0.07f, 0.26f), Vector3.one * 0.05f, dark);
        Prim(PrimitiveType.Sphere, "Nose", head, new Vector3(0, 0.01f, 0.38f), Vector3.one * 0.05f, dark);
        foreach (var r in s.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        s.AddComponent<SealIdle>().head = head;
        return s;
    }

    // ------------------------------------------------------------------ river

    const float River2Z = 3f, River2Half = 24f;   // the river flows along +X (from your left to your right)

    static float RiverGround2(float x, float z)
    {
        float dz = Mathf.Abs(z - River2Z - Mathf.Sin(x * 0.012f) * 4f);
        float h;
        if (dz < River2Half - 3f) h = -2.0f - (1f - dz / River2Half) * 0.4f + (Noise2(x, z, 0.2f) - 0.5f) * 0.4f;   // gravel bed
        else h = Mathf.Lerp(-1.9f, 0.7f, Mathf.SmoothStep(0f, 1f, (dz - (River2Half - 3f)) / 6f));                   // banks
        float k = Mathf.Clamp01((dz - River2Half - 4f) / 20f);
        h += (Noise2(x, z, 0.05f) - 0.5f) * 1.8f * k + Mathf.Pow(Mathf.Clamp01((dz - 60f) / 120f), 1.5f) * 30f;     // meadows, then the valley sides
        return h;
    }

    static void RiverEnvironment(Transform env)
    {
        var rng = new System.Random(63);
        float R() => (float)rng.NextDouble();
        // ground: river bed, gravel banks, meadows and the valley
        var verts = new List<Vector3>(); var quads = new List<int>();
        var xs = new List<float>(); var zs = new List<float>();
        for (float x = -360f; x <= 360f; x += Mathf.Abs(x) < 80f ? 2.5f : 6f) xs.Add(x);
        for (float z = -200f; z <= 220f; z += Mathf.Abs(z - River2Z) < 50f ? 1.5f : 5f) zs.Add(z);
        for (int j = 0; j < zs.Count; j++)
            for (int i = 0; i < xs.Count; i++)
                verts.Add(new Vector3(xs[i], RiverGround2(xs[i], zs[j]), zs[j]));
        for (int j = 0; j < zs.Count - 1; j++)
            for (int i = 0; i < xs.Count - 1; i++)
            {
                int a = j * xs.Count + i;
                quads.Add(a); quads.Add(a + 1); quads.Add(a + xs.Count); quads.Add(a + xs.Count + 1);
            }
        MeshObject("Ground", env, GroundMesh("RiverGround2", verts, quads, 0.35f, 3f), GroundMats("River2"));
        // the river: flowing water with ripples
        GameObject water = MeshObject("WaterSurface", env, RectGrid("WaterGrid_River", 760f, 64f, 190, 32),
            WaterMat2("Water2_River", new Color(0.08f, 0.29f, 0.29f, 0.38f), 0.03f, 2.4f, 0f, new Vector2(1f, 0f), 1.2f, 0.45f, 0.14f, new Vector4(0, -0.75f, 2.5f, 8f)));
        water.transform.position = new Vector3(0, 0, River2Z);
        Material wm = water.GetComponent<Renderer>().sharedMaterial;
        wm.SetVector("_WaveDir", new Vector4(1f, 0f, 0.15f, 0f));
        wm.SetFloat("_RippleSpeed", 0.02f);
        wm.SetFloat("_SunSpec", 0.8f);
        // stones in the river, more upstream where it is faster
        for (int i = 0; i < 45; i++)
        {
            float x = -30f - R() * 220f, z = River2Z + (R() - 0.5f) * 40f;
            NatureModel(env, R() < 0.5f ? "Rock_Medium_1" : "Rock_Medium_3", new Vector3(x, RiverGround2(x, z) + 0.6f + R() * 0.8f, z), R() * 360f, 1.2f + R() * 1.8f);
        }
        for (int i = 0; i < 70; i++)
        {
            float x = (R() - 0.5f) * 120f, z = River2Z + (R() - 0.5f) * 44f;
            if (new Vector2(x, z).magnitude < 4f) continue;
            NatureModel(env, R() < 0.5f ? "Pebble_Round_1" : "Pebble_Round_3", new Vector3(x, RiverGround2(x, z), z), R() * 360f, 2f + R() * 3f);
        }
        // small crabs on the river bed around the boat
        Transform crabs = new GameObject("Crabs").transform;
        crabs.SetParent(env, false);
        for (int i = 0; i < 16; i++)
        {
            float a = R() * Mathf.PI * 2f, d = 2.5f + R() * 11f;
            float x = Mathf.Sin(a) * d, z = -0.75f + Mathf.Cos(a) * d;
            if (Mathf.Abs(z - River2Z) > River2Half - 5f) continue;
            Crab(crabs, new Vector3(x, RiverGround2(x, z) + 0.05f, z), R() * 360f, 0.32f + R() * 0.14f, i);
        }
        // foam drifting downstream shows the current
        Transform flow = new GameObject("Current").transform;
        flow.SetParent(env, false);
        flow.position = new Vector3(0, 0, River2Z);
        flow.rotation = Quaternion.Euler(0, -90f, 0);   // RiverFlow moves along local -Z = world +X
        Material foam = Mat("Foam", new Color(1f, 1f, 1f, 0.7f), "Sprites/Default");
        var flecks = new List<Transform>();
        for (int i = 0; i < 90; i++)
        {
            GameObject f = Prim(PrimitiveType.Quad, "Foam", flow, new Vector3((R() - 0.5f) * 40f, 0.04f, (R() - 0.5f) * 240f),
                                new Vector3(0.25f + R() * 0.5f, 0.12f + R() * 0.2f, 1f), foam, rot: Quaternion.Euler(90, 0, 0));
            flecks.Add(f.transform);
        }
        RiverFlow rf = flow.gameObject.AddComponent<RiverFlow>();
        rf.flecks = flecks.ToArray();
        rf.zStart = -120f; rf.zEnd = 120f; rf.halfWidth = 20f; rf.speed = 1.3f;
        // trees, bushes and rocks along both banks
        Mesh crown = CrownMesh();
        Material trunk = Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f));
        Material[] leaves = { Mat("LeavesA", new Color(0.24f, 0.45f, 0.2f)), Mat("LeavesB", new Color(0.32f, 0.52f, 0.22f)), Mat("LeavesC", new Color(0.2f, 0.38f, 0.22f)) };
        string[] bankStuff = { "Bush_Common", "Bush_Common_Flowers", "Rock_Medium_1", "Rock_Medium_2", "Fern_1", "Plant_1_Big" };
        foreach (int side in new[] { -1, 1 })
        {
            for (int i = 0; i < 110; i++)
            {
                float x = (R() - 0.5f) * 520f, z = River2Z + side * (River2Half + 9f + R() * R() * 90f);
                if (side > 0 && Mathf.Abs(x + 18f) < 10f && z < River2Z + 45f) continue;   // keep the hut free
                Tree(env, new Vector3(x, RiverGround2(x, z) - 0.1f, z), 1.2f + R() * 0.7f, crown, trunk, leaves[rng.Next(leaves.Length)]);
            }
            for (int i = 0; i < 90; i++)
            {
                float x = (R() - 0.5f) * 300f, z = River2Z + side * (River2Half + 1.5f + R() * 10f);
                string nm = bankStuff[rng.Next(bankStuff.Length)];
                NatureModel(env, nm, new Vector3(x, RiverGround2(x, z) - 0.1f, z), R() * 360f, nm.StartsWith("Rock") ? 0.8f + R() : nm.StartsWith("Fern") ? 0.4f : 1.3f + R() * 0.8f);
            }
        }
        Mountains(env, rng);
        // a fisherman's hut on the far bank and a wooden bridge downstream
        Hut(env, new Vector3(-18f, RiverGround2(-18f, River2Z + 33f) + 0.1f, River2Z + 33f), 0f, 3.2f, rng);
        Bridge(env, 85f);
        // grass and reeds
        Transform grass = new GameObject("Grass").transform;
        grass.SetParent(env, false);
        Vector3? Bank(System.Random g, float d0, float d1, float hMin, float hMax, float xRange)
        {
            float x = ((float)g.NextDouble() - 0.5f) * xRange, side = g.NextDouble() < 0.5 ? -1f : 1f;
            float z = River2Z + side * Mathf.Lerp(d0, d1, (float)g.NextDouble());
            float h = RiverGround2(x, z);
            if (h < hMin || h > hMax) return null;
            return new Vector3(x, h - 0.03f, z);
        }
        GrassField(grass, "RiverReeds", 1300, g => Bank(g, River2Half - 2f, River2Half + 3f, -0.6f, 0.4f, 260f), new Vector2(0.6f, 1.0f), new Vector2(1.1f, 1.9f), GrassCardMat("Reeds2", new Color(0.95f, 0.92f, 0.62f), 0.12f), rng);
        GrassField(grass, "RiverGrass", 6500, g => Bank(g, River2Half + 1f, River2Half + 40f, 0.2f, 6f, 200f), new Vector2(0.7f, 1.3f), new Vector2(0.35f, 0.8f), GrassCardMat("Grass2", Color.white, 0.08f), rng);
        // river sound from upstream (the rapids)
        AudioSource sound = new GameObject("RiverSound").AddComponent<AudioSource>();
        sound.transform.SetParent(env, false);
        sound.transform.position = new Vector3(-45f, 0, River2Z);
        sound.spatialBlend = 1f; sound.minDistance = 25f; sound.maxDistance = 160f; sound.playOnAwake = false;
        rf.sound = sound;
    }

    /// A small crab (built from simple shapes, about `size` metres wide) that scuttles sideways on the bed.
    static void Crab(Transform parent, Vector3 pos, float yaw, float size, int i)
    {
        Transform c = new GameObject("Crab " + (i + 1)).transform;
        c.SetParent(parent, false);
        c.localPosition = pos;
        c.localRotation = Quaternion.Euler(0, yaw, 0);
        Material shell = Mat(i % 3 == 0 ? "CrabDark" : "CrabRed", i % 3 == 0 ? new Color(0.45f, 0.25f, 0.15f) : new Color(0.75f, 0.28f, 0.14f));
        Material eye = Mat("SealDark", new Color(0.12f, 0.12f, 0.13f));
        float k = size / 0.3f;
        Prim(PrimitiveType.Sphere, "Body", c, new Vector3(0, 0.06f, 0) * k, new Vector3(0.3f, 0.09f, 0.22f) * k, shell);
        var legs = new List<Transform>(); var claws = new List<Transform>();
        foreach (int side in new[] { -1, 1 })
        {
            for (int l = 0; l < 3; l++)
            {
                Transform leg = new GameObject("Leg").transform;
                leg.SetParent(c, false);
                leg.localPosition = new Vector3(side * 0.1f, 0.05f, -0.05f + l * 0.05f) * k;
                leg.localRotation = Quaternion.Euler(0, side * (70f + l * 20f - 20f), side * -30f);
                Prim(PrimitiveType.Cube, "Segment", leg, new Vector3(0, 0, 0.07f) * k, new Vector3(0.018f, 0.018f, 0.14f) * k, shell);
                legs.Add(leg);
            }
            Transform claw = new GameObject("Claw").transform;
            claw.SetParent(c, false);
            claw.localPosition = new Vector3(side * 0.09f, 0.07f, 0.09f) * k;
            claw.localRotation = Quaternion.Euler(0, side * 25f, 0);
            Prim(PrimitiveType.Cube, "Arm", claw, new Vector3(0, 0, 0.04f) * k, new Vector3(0.025f, 0.025f, 0.08f) * k, shell);
            Prim(PrimitiveType.Sphere, "Pincer", claw, new Vector3(0, 0.005f, 0.1f) * k, new Vector3(0.06f, 0.04f, 0.07f) * k, shell);
            claws.Add(claw);
            Prim(PrimitiveType.Sphere, "Eye", c, new Vector3(side * 0.035f, 0.12f, 0.1f) * k, Vector3.one * 0.022f * k, eye);
        }
        foreach (var r in c.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        CrabWalk w = c.gameObject.AddComponent<CrabWalk>();
        w.legs = legs.ToArray();
        w.claws = claws.ToArray();
    }

    static void Bridge(Transform env, float x)
    {
        Transform b = new GameObject("Bridge").transform;
        b.SetParent(env, false);
        b.position = new Vector3(x, 0, River2Z);
        Material wood = Mat("BridgeWood", new Color(0.42f, 0.3f, 0.2f)), dark = Mat("WoodDark", new Color(0.36f, 0.25f, 0.15f));
        const float len = 64f;
        Prim(PrimitiveType.Cube, "Deck", b, new Vector3(0, 2.6f, 0), new Vector3(4f, 0.25f, len), wood);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Cube, "Rail", b, new Vector3(s * 1.9f, 3.6f, 0), new Vector3(0.12f, 0.12f, len), dark);
            for (float z = -len / 2f; z <= len / 2f; z += 4f)
                Prim(PrimitiveType.Cube, "Post", b, new Vector3(s * 1.9f, 3.15f, z), new Vector3(0.12f, 1.0f, 0.12f), dark);
        }
        for (float z = -18f; z <= 18f; z += 9f)
            foreach (int s in new[] { -1, 1 })
                Prim(PrimitiveType.Cylinder, "Pillar", b, new Vector3(s * 1.6f, 0.2f, z), new Vector3(0.45f, 2.4f, 0.45f), dark);
    }
}
