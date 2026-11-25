using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game 2: the fishing lake (common-pool dilemma).
/// You sit in a rowing boat with three other fishers around you; all fish in the lake swim visibly below you
/// and gather at three swirls. You fish by tilting your head (see FishingCaster).
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string FishingScene = "Fishing_Lake";
    const string WaterKit = "Assets/kenney_watercraft/Models/FBX format/";
    const string TownKit = "Assets/kenney_fantasy-town/Models/FBX format/";
    // wooden rowing boat (procedural lapstrake hull, bow towards +Z, waterline at y = 0)
    const float BoatFloorY = -0.1f;
    const float BoatSeatY = 0.22f;       // top of the thwarts
    const float RearSeatZ = -0.75f;
    const float MidSeatZ = 0.35f;

    static void BuildFishing() => BuildFishing(-1);

    /// place: -1 = the original fishing game (Fishing_Lake), 0/1/2 = Fishing 2 at the lake / at sea / on the river
    /// (better water and grass, new fishing: tap to cast, keep the fish in the middle while it is reeled in).
    static void BuildFishing(int place)
    {
        bool v2 = place >= 0;
        Scene scene = NewScene(place == 1 ? new Color(0.66f, 0.7f, 0.76f) : new Color(0.62f, 0.66f, 0.7f));
        Sun(new Vector3(40, -60, 0), place == 1 ? 1.25f : 1.15f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = place == 1 ? new Color(0.74f, 0.82f, 0.9f) : new Color(0.72f, 0.8f, 0.86f);
        RenderSettings.fogStartDistance = place == 1 ? 250f : 150f;
        RenderSettings.fogEndDistance = place == 1 ? 1400f : 700f;   // the mountains stay visible; at sea the horizon fades out

        Transform env = new GameObject(place == 1 ? "Sea" : place == 2 ? "River" : "Lake").transform;
        if (!v2) LakeEnvironment(env);
        else if (place == 0) Lake2Environment(env);
        else if (place == 1) SeaEnvironment(env);
        else RiverEnvironment(env);

        Vector3 head = new Vector3(0, BoatSeatY + 0.85f, RearSeatZ);
        Material lineMat = Mat("FishingLine", new Color(1f, 1f, 1f, 0.8f), "Sprites/Default");
        Material bobberMat = Mat("Bobber", new Color(0.95f, 0.15f, 0.1f));

        // ---- your boat
        Transform myBoat = KenneyBoat(env, "Boat (you)", Vector3.zero, Quaternion.identity, false, out Transform myCrate);

        // ---- the three swirls in front of you
        var spots = new List<FishingSpot>();
        float[] spotYaw = { -55f, -28f, -6f, 9f, 30f, 52f }, spotDist = { 5f, 9.5f, 4f, 13f, 7f, 11.5f };
        Material ringMat = Mat("SwirlRing", Color.white, "Sprites/Default");
        Material bubbleMat = Mat("SwirlBubble", new Color(0.9f, 0.97f, 1f));
        for (int i = 0; i < spotYaw.Length; i++)
        {
            Vector3 p = head + Quaternion.Euler(0, spotYaw[i], 0) * new Vector3(0, 0, spotDist[i]);
            spots.Add(Swirl(new Vector3(p.x, 0, p.z), ringMat, bubbleMat));
        }

        // ---- the other fishers, boats lying in different directions, away from your swirls
        // spread around you (left, right, far ahead-left) and facing different ways; their casts land away from your swirls
        Vector3[] spotsNpc = { new Vector3(-10f, 0, 0.1f), new Vector3(15f, 0, 4.7f), new Vector3(-11f, 0, place == 2 ? 18f : 22.8f) };
        float[] yaws = { 200f, -20f, 110f };
        string[] names = { "Anna", "Ben", "Carl" };
        var crates = new List<Transform> { myCrate };
        var scores = new List<TMP_Text>();
        var fishers = new List<FisherNPC>();
        var models = FindPeopleModels().FindAll(m => !m.name.StartsWith("Construction"));
        RuntimeAnimatorController ctrl = FisherController();
        var rng = new System.Random(5);
        for (int i = 0; i < 3; i++)
        {
            Transform boat = KenneyBoat(env, "Boat (" + names[i] + ")", spotsNpc[i], Quaternion.Euler(0, yaws[i], 0), true, out Transform crate);
            crates.Add(crate);
            FisherNPC npc = Fisher(boat, models.Count > 0 ? models[(i + 1) % models.Count] : null, ctrl, names[i], lineMat, bobberMat, rng);
            fishers.Add(npc);

            Transform label = new GameObject("Score " + names[i]).transform;
            label.SetParent(env, false);
            label.position = spotsNpc[i] + Vector3.up * 2.6f;
            label.rotation = Quaternion.LookRotation(label.position - head);
            scores.Add(Text("Score", label, Vector3.zero, new Vector2(1.6f, 0.3f), names[i] + ": 0", Color.white, 1.6f));
        }
        TextMeshPro myScore = Text("Score (you)", myCrate, new Vector3(0, 0.32f, 0.1f), new Vector2(0.7f, 0.12f), "You: 0", Color.white, 0.6f);
        myScore.transform.rotation = Quaternion.LookRotation(myScore.transform.position - head);
        scores.Insert(0, myScore);

        // ---- the fish
        FishSchool school = new GameObject("Fish").AddComponent<FishSchool>();
        school.center = new Vector3(head.x, 0, head.z);   // fish roam all around you, some out at the maximum throwing distance
        school.minRadius = 3f; school.maxRadius = 14f;
        if (place == 1) { school.minDepth = 1.0f; school.maxDepth = 4.5f; }
        if (place == 2) { school.minDepth = 0.5f; school.maxDepth = 1.7f; }
        school.hotspots = spots.ConvertAll(x => x.transform).ToArray();
        // six kinds of lake fish from the three Quaternius models, recoloured; procedural fish as a fallback
        var kinds = v2 && place > 0 ? FishKinds2(place) : new (string model, string name, float length, Vector3 stretch, (string mat, Color col)[] colours)[]
        {
            ("Fish1", "Trout", 0.55f, Vector3.one, new[] { ("Bottom", new Color(0.86f, 0.86f, 0.8f)), ("Top", new Color(0.42f, 0.42f, 0.3f)), ("Fins", new Color(0.75f, 0.55f, 0.5f)) }),
            ("Fish1", "Char", 0.5f, Vector3.one, new[] { ("Bottom", new Color(0.9f, 0.45f, 0.2f)), ("Top", new Color(0.3f, 0.36f, 0.34f)), ("Fins", new Color(0.92f, 0.5f, 0.3f)) }),
            ("Fish1", "Pike", 0.8f, new Vector3(0.75f, 0.75f, 1f), new[] { ("Bottom", new Color(0.85f, 0.85f, 0.6f)), ("Top", new Color(0.25f, 0.38f, 0.18f)), ("Fins", new Color(0.55f, 0.45f, 0.25f)) }),
            ("Fish2", "Carp", 0.6f, Vector3.one, new[] { ("Body", new Color(0.72f, 0.55f, 0.25f)), ("Fins", new Color(0.6f, 0.35f, 0.2f)), ("Front", new Color(0.6f, 0.48f, 0.25f)) }),
            ("Fish2", "Bream", 0.45f, Vector3.one, new[] { ("Body", new Color(0.7f, 0.72f, 0.72f)), ("Fins", new Color(0.45f, 0.45f, 0.48f)), ("Front", new Color(0.62f, 0.64f, 0.66f)) }),
            ("Fish3", "Perch", 0.35f, Vector3.one, new[] { ("Body", new Color(0.62f, 0.68f, 0.3f)), ("Stripes", new Color(0.18f, 0.25f, 0.12f)), ("Outline", new Color(0.85f, 0.4f, 0.15f)) }),
        };
        Mesh fishMesh = FishMesh();
        Material[] fishMats = { Mat("FishSilver", new Color(0.75f, 0.8f, 0.85f)), Mat("FishDark", new Color(0.3f, 0.35f, 0.42f)) };
        for (int i = 0; i < 50; i++)   // 26 at the start, the rest is for young fish and a recovering lake
        {
            GameObject f = new GameObject("Fish " + (i + 1));
            f.transform.SetParent(school.transform, false);
            var kind = kinds[i % kinds.Length];
            string path = "Assets/Ethics/FishModels/" + kind.model + ".obj";
            float len = kind.length * (0.85f + (float)rng.NextDouble() * 0.3f);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                GameObject m = Kit(path, f.transform, Vector3.zero, Quaternion.identity, 1f);
                m.name = kind.name;
                Bounds bb = WorldBounds(m);
                float sc = len / bb.size.z;
                m.transform.localScale = Vector3.Scale(Vector3.one * sc, kind.stretch);
                m.transform.localPosition = -Vector3.Scale(bb.center * sc, kind.stretch);
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var mats = r.sharedMaterials;
                    for (int k = 0; k < mats.Length; k++)
                        foreach (var (mat, col) in kind.colours)
                            if (mats[k] != null && mats[k].name.StartsWith(mat)) mats[k] = Mat("Fish_" + kind.name + "_" + mat, col);
                    r.sharedMaterials = mats;
                }
            }
            else
            {
                f.transform.localScale = Vector3.one * len / 0.52f;
                f.AddComponent<MeshFilter>().sharedMesh = fishMesh;
                MeshRenderer r = f.AddComponent<MeshRenderer>();
                r.sharedMaterial = fishMats[i % fishMats.Length];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ---- info board (high, so the swirls below stay free) and the "Done" button (up to the left)
        // a wooden notice board standing in the lake on two posts
        Transform board = new GameObject("InfoBoard").transform;
        board.position = new Vector3(0.6f, 2.9f, 8f);   // close enough to read easily
        Vector3 bd = board.position - head; bd.y = 0f;
        board.rotation = Quaternion.LookRotation(bd);
        Material plank = Mat("WoodDark", new Color(0.36f, 0.25f, 0.15f));
        Prim(PrimitiveType.Cube, "Frame", board, new Vector3(0, 0, 0.06f), new Vector3(4.2f, 1.75f, 0.1f), plank);
        Prim(PrimitiveType.Cube, "Bg", board, new Vector3(0, 0, 0.0f), new Vector3(3.95f, 1.52f, 0.04f), Mat("ChalkBoard", new Color(0.13f, 0.2f, 0.17f)));
        Prim(PrimitiveType.Cube, "Roof", board, new Vector3(0, 1.05f, 0.05f), new Vector3(4.6f, 0.1f, 0.55f), plank, rot: Quaternion.Euler(-12, 0, 0));
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cylinder, "Post", board, new Vector3(s * 1.85f, -2.1f, 0.12f), new Vector3(0.14f, 2.3f, 0.14f), plank);
        TextMeshPro info = Text("Info", board, new Vector3(0, 0, -0.03f), new Vector2(3.8f, 1.4f), "", new Color(0.97f, 0.96f, 0.9f), 2.0f);
        MakeBirds(env, 7, new Vector3(0, 0, 10f), 12f, 26f, true);

        Transform donePanel = new GameObject("DonePanel").transform;
        donePanel.position = head + new Vector3(-1.15f, 0.35f, 1.05f);
        donePanel.rotation = Quaternion.LookRotation(donePanel.position - head);
        MenuButton done = MakeMenuButton(donePanel, "Done", Vector3.zero, "Done\nfishing", Mat("DoneButton", new Color(0.55f, 0.3f, 0.12f)), MenuButton.Action.Custom, null, 0.34f);
        LocalizeLabel(done, "Valmis", "Done\nfishing");
        done.normalColor = new Color(0.55f, 0.3f, 0.12f);
        done.hoverColor = new Color(0.9f, 0.55f, 0.2f);

        // ---- prize (shown only if you win)
        Transform trophy = new GameObject("Trophy").transform;
        trophy.SetParent(myBoat, false);
        trophy.localPosition = new Vector3(0.42f, BoatFloorY, -0.2f);
        Material gold = GlowMat("Gold", new Color(1f, 0.78f, 0.2f));
        gold.SetFloat("_Metallic", 0.8f); gold.SetFloat("_Glossiness", 0.8f);
        Prim(PrimitiveType.Cylinder, "Base", trophy, new Vector3(0, 0.03f, 0), new Vector3(0.18f, 0.03f, 0.18f), gold);
        Prim(PrimitiveType.Cylinder, "Stem", trophy, new Vector3(0, 0.13f, 0), new Vector3(0.04f, 0.08f, 0.04f), gold);
        Prim(PrimitiveType.Sphere, "Cup", trophy, new Vector3(0, 0.3f, 0), new Vector3(0.22f, 0.2f, 0.22f), gold);
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Handle", trophy, new Vector3(s * 0.13f, 0.31f, 0), new Vector3(0.03f, 0.1f, 0.03f), gold);
        TextMeshPro prize = Text("Prize", trophy, new Vector3(0, 0.6f, 0), new Vector2(0.6f, 0.15f), "PRIZE!", new Color(1f, 0.85f, 0.3f), 1.2f);
        Localize(prize, "PALKINTO!", "PRIZE!");
        prize.transform.rotation = Quaternion.LookRotation(prize.transform.position - head);

        // ---- sound
        AudioSource splash = new GameObject("Splash").AddComponent<AudioSource>();
        splash.spatialBlend = 1f; splash.minDistance = 3f; splash.maxDistance = 40f; splash.playOnAwake = false;
        AudioSource amb = new GameObject("WaterAmbience").AddComponent<AudioSource>();
        amb.spatialBlend = 0f; amb.volume = 0.35f; amb.playOnAwake = false;

        foreach (Transform t in env.GetComponentsInChildren<Transform>())
            if (t.GetComponentInParent<BoatBob>() == null && t.GetComponentInParent<Animator>() == null && t.GetComponent<TMP_Text>() == null
                && t.GetComponentInParent<RiverFlow>() == null && t.GetComponentInParent<Spinner>() == null && t.GetComponentInParent<ShipPass>() == null
                && t.GetComponentInParent<CrabWalk>() == null && t.GetComponentInParent<SealIdle>() == null)   // things that move must not be batched
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);

        // ---- you, sitting on the rear bench, with a rod
        string sceneName = v2 ? Fishing2Scenes[place] : FishingScene;
        Transform player = Rig(Vector3.zero, sceneName, "Restart\ngame");
        player.position = head;
        player.GetComponentInChildren<Camera>().farClipPlane = place == 1 ? 1500f : 900f;
        Transform cam = player.GetComponentInChildren<Camera>().transform;
        FishingCaster caster = PlayerRod(player, cam, lineMat, bobberMat, v2);
        caster.spots = spots.ToArray();

        FishingGame game = new GameObject("FishingGame").AddComponent<FishingGame>();
        game.school = school;
        game.caster = caster;
        game.fishers = fishers.ToArray();
        game.info = info;
        game.doneButton = done;
        game.crates = crates.ToArray();
        game.scores = scores.ToArray();
        game.trophy = trophy.gameObject;
        game.splash = splash;
        game.ambience = amb;
        AudioSource forest = new GameObject("ForestBirds").AddComponent<AudioSource>();
        forest.clip = null; forest.spatialBlend = 0f; forest.volume = 0.35f; forest.loop = true; forest.playOnAwake = false;
        game.forestAmbience = forest;
        game.birds = new GameObject("AmbientBirds").AddComponent<AmbientBirds>();
        Transform waterSurface = env.Find("WaterSurface");
        if (v2) Fishing2Setup(place, game, caster, env, school, rng);
        if (waterSurface) game.water = waterSurface.GetComponent<Renderer>();
        // extra fish for the end of the game: jumping out of a living lake, or floating dead on an empty one
        Transform extras = new GameObject("EndOfGameFish").transform;
        var jump = new List<Transform>();
        var dead = new List<Transform>();
        Vector3[] deadSpots = { new Vector3(-1.4f, 0.03f, 3.2f), new Vector3(1.9f, 0.03f, 5.6f), new Vector3(-3.6f, 0.03f, 7.5f) };
        for (int i = 0; i < 3; i++)
        {
            GameObject j = Object.Instantiate(school.transform.GetChild(i * 2).gameObject, extras);
            j.name = "JumpFish " + (i + 1);
            jump.Add(j.transform);
            GameObject d = Object.Instantiate(school.transform.GetChild(i * 2 + 1).gameObject, extras);
            d.name = "DeadFish " + (i + 1);
            d.transform.SetPositionAndRotation(deadSpots[i], Quaternion.Euler(0, i * 70f, 180f));
            dead.Add(d.transform);
        }
        game.jumpFish = jump.ToArray();
        game.deadFish = dead.ToArray();
        MakeBirds(env, 5, new Vector3(30f, 0, 40f), 8f, 16f, true);   // a second, lower flock near the shore
        game.returnScene = currentClassroom;
        game.lakeDead = InstructionScreen(player, "LakeDead", "Järvi on kuollut", "The lake is dead",
            "Järvessä ei ole enää yhtään kalaa.\n\nIlman kaloja järvi ei voi toipua – tänne ei enää koskaan synny uusia kalanpoikasia. " +
            "Kukaan ei voi enää kalastaa täällä: et sinä, eikä Anna, Ben tai Carl.",
            "There are no fish left in the lake.\n\nWithout fish, the lake cannot recover – no young fish will ever be born here again. " +
            "Nobody can fish here any more: not you, not Anna, not Ben, not Carl.", null, false);
        caster.game = game;
        if (place <= 0) game.oldFisher = OldFisherVisit(env, lineMat);   // (his recorded lines talk about the lake)
        if (v2)
        {
            Fishing2Texts(place, game, player);
            EditorSceneManager.SaveScene(scene, LevelPath(sceneName));
            return;
        }

        game.instructions = InstructionScreen(player, "Fishing", "Järvi", "The Lake",
            "Onko reilua ottaa niin paljon kuin voi – jos kaikki muutkin tekevät niin?\n\n" +
            "Jaat tämän järven kolmen muun kalastajan kanssa. Jokainen pyydetty kala on yksi kala vähemmän kaikille, " +
            "ja järvi voi toipua vain, jos siihen jää tarpeeksi kaloja. Pyydä <b>10 kalaa 5 kierroksessa</b>, niin voitat palkinnon. " +
            "Joka kierroksella päätät, montako kalaa otat: 0, 1 vai 2.\n\n" +
            "<size=85%>Näin kalastat: katso pyörteeseen ja kallista päätä OIKEALLE – mitä kauemmin pidät, sitä pidemmälle heität. " +
            "Suorista pää heittääksesi.</size>\n<b>Sinä päätät!</b>",
            "Is it fair to take as much as you can – if everybody else does it too?\n\n" +
            "You share this lake with three other fishers. Every fish someone catches is one fish less for everybody, " +
            "and the lake can only recover if enough fish stay in it. Catch <b>10 fish in 5 rounds</b> and you win a prize. " +
            "Each round you decide how many fish you take: 0, 1 or 2.\n\n" +
            "<size=85%>How to fish: look at a swirl on the water and tilt your head to the RIGHT – the longer you hold it, the further you throw. " +
            "Straighten your head to cast.</size>\n<b>You decide!</b>", null, true);
        game.freeInstructions = InstructionScreen(player, "FishingFree", "Vapaa kalastus", "Free fishing",
            "Kalasta niin paljon kuin haluat – järvessä riittää kaloja.\n\n" +
            "<size=85%>Näin kalastat: katso pyörteeseen ja kallista päätä OIKEALLE – mitä kauemmin pidät, sitä pidemmälle heität. Suorista pää heittääksesi.\n" +
            "Valikosta pääset takaisin luokkahuoneeseen.</size>",
            "Fish as much as you like – there are plenty of fish in the lake.\n\n" +
            "<size=85%>How to fish: look at a swirl on the water and tilt your head to the RIGHT – the longer you hold it, the further you throw. Straighten your head to cast.\n" +
            "The menu takes you back to the classroom.</size>", null, false);

        EditorSceneManager.SaveScene(scene, LevelPath(FishingScene));
    }

    static GameObject Kit(string path, Transform parent, Vector3 pos, Quaternion rot, float scale)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { Debug.LogWarning("[Ethics] Missing " + path); return null; }
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = Vector3.one * scale;
        return go;
    }

    /// Kenney rowing boat (with oars), a crate for the catch and a box to sit on.
    static Transform KenneyBoat(Transform parent, string name, Vector3 pos, Quaternion rot, bool bob, out Transform crate)
    {
        Transform b = new GameObject(name).transform;
        b.SetParent(parent, false);
        b.SetPositionAndRotation(pos, rot);
        if (bob) b.gameObject.AddComponent<BoatBob>().roll = 1.5f;
        Rowboat(b);
        // invisible "lid" just above the waterline (and above the bobbing): no lake water shows inside the boat
        GameObject mask = new GameObject("WaterMask");
        mask.transform.SetParent(b, false);
        mask.transform.localPosition = new Vector3(0, 0.07f, 0);
        mask.AddComponent<MeshFilter>().sharedMesh = BoatMaskMesh();
        MeshRenderer mr = mask.AddComponent<MeshRenderer>();
        mr.sharedMaterial = DepthMaskMat();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        Material wood = Mat("Wood", new Color(0.5f, 0.36f, 0.22f));
        Transform c = new GameObject("Crate").transform;
        c.SetParent(b, false);
        c.localPosition = new Vector3(-0.22f, BoatFloorY, -0.2f);
        // big enough for 10+ fish of up to 0.7 m (they are scaled to 3/4 in the crate)
        Prim(PrimitiveType.Cube, "CrateBottom", c, new Vector3(0, 0.01f, 0), new Vector3(0.8f, 0.02f, 0.5f), wood);
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Cube, "CrateSide", c, new Vector3(s * 0.4f, 0.13f, 0), new Vector3(0.025f, 0.26f, 0.5f), wood);
            Prim(PrimitiveType.Cube, "CrateEnd", c, new Vector3(0, 0.13f, s * 0.25f), new Vector3(0.8f, 0.26f, 0.025f), wood);
        }
        crate = c;
        return b;
    }

    /// Wooden rowing boat: a lofted lapstrake hull (alternating plank colours), floorboards, two thwarts and oars in the water.
    static void Rowboat(Transform b)
    {
        Mesh hull = HullMesh();
        GameObject h = new GameObject("Hull");
        h.transform.SetParent(b, false);
        h.AddComponent<MeshFilter>().sharedMesh = hull;
        h.AddComponent<MeshRenderer>().sharedMaterials = new[]
        {
            Mat("PlankLight", new Color(0.62f, 0.44f, 0.27f)), Mat("PlankDark", new Color(0.52f, 0.36f, 0.22f)),
            Mat("HullInside", new Color(0.56f, 0.42f, 0.28f)), Mat("WoodDark", new Color(0.36f, 0.25f, 0.15f)),
        };
        Material seat = Mat("Thwart", new Color(0.6f, 0.45f, 0.3f));
        Material dark = Mat("WoodDark", new Color(0.36f, 0.25f, 0.15f));
        Prim(PrimitiveType.Cube, "Floorboards", b, new Vector3(0, BoatFloorY - 0.015f, -0.1f), new Vector3(0.7f, 0.03f, 2.5f), seat);
        foreach (float z in new[] { RearSeatZ, MidSeatZ })
            Prim(PrimitiveType.Cube, "Thwart", b, new Vector3(0, BoatSeatY - 0.025f, z), new Vector3(2f * HullHalfWidth(z) - 0.04f, 0.05f, 0.3f), seat);
        Prim(PrimitiveType.Cube, "BowSeat", b, new Vector3(0, BoatSeatY + 0.06f, 1.35f), new Vector3(2f * HullHalfWidth(1.35f) - 0.04f, 0.05f, 0.35f), seat);
        foreach (int s in new[] { -1, 1 })
        {
            float w = HullHalfWidth(MidSeatZ);
            Vector3 oarlock = new Vector3(s * w, HullSheer(MidSeatZ) + 0.04f, MidSeatZ);
            Vector3 blade = new Vector3(s * (w + 1.25f), 0.02f, MidSeatZ - 0.9f);
            Vector3 handle = oarlock + (oarlock - blade).normalized * 0.7f;
            Vector3 mid = (handle + blade) / 2f;
            Prim(PrimitiveType.Cylinder, "Oar", b, mid, new Vector3(0.045f, Vector3.Distance(handle, blade) / 2f, 0.045f), seat,
                 rot: Quaternion.FromToRotation(Vector3.up, blade - handle));
            Prim(PrimitiveType.Cube, "Blade", b, blade, new Vector3(0.16f, 0.02f, 0.5f), seat, rot: Quaternion.LookRotation(blade - handle));
            Prim(PrimitiveType.Cylinder, "Oarlock", b, oarlock - Vector3.up * 0.03f, new Vector3(0.05f, 0.05f, 0.05f), dark);
        }
    }

    const float HullStern = -1.65f, HullBow = 1.85f, HullMaxHalfWidth = 0.74f;

    static Material DepthMaskMat()
    {
        string path = MatDir + "/BoatWaterMask.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader sh = Shader.Find("Ethics/DepthMask");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        m.shader = sh;
        m.renderQueue = 2010;
        return m;
    }

    /// Flat outline of the hull (a bit inside the planks), facing up.
    static Mesh BoatMaskMesh()
    {
        string path = MeshDir + "/BoatWaterMask.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(MeshDir);
        const int n = 24;
        var v = new List<Vector3>();
        var t = new List<int>();
        for (int i = 0; i <= n; i++)
        {
            float z = Mathf.Lerp(HullStern + 0.03f, HullBow - 0.05f, i / (float)n);
            // the hull is narrower at the waterline than at the gunwale
            float w = HullHalfWidth(z) * 0.9f;
            v.Add(new Vector3(-w, 0, z));
            v.Add(new Vector3(w, 0, z));
            if (i > 0)
            {
                int a = (i - 1) * 2;
                t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
            }
        }
        m = new Mesh { name = "BoatWaterMask" };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static float HullHalfWidth(float z)
    {
        float u = Mathf.InverseLerp(HullStern, HullBow, z);
        if (u <= 0.45f) return HullMaxHalfWidth * (0.72f + 0.28f * Mathf.Sin(u / 0.45f * Mathf.PI / 2f));
        float v = (u - 0.45f) / 0.55f;
        return HullMaxHalfWidth * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v));
    }

    static float HullKeel(float z)
    {
        float u = Mathf.InverseLerp(HullStern, HullBow, z);
        float bow = Mathf.Max(0f, (u - 0.7f) / 0.3f);
        return -0.28f + 0.3f * bow * bow;
    }

    static float HullSheer(float z)
    {
        float u = Mathf.InverseLerp(HullStern, HullBow, z);
        float bow = Mathf.Max(0f, (u - 0.6f) / 0.4f), stern = Mathf.Max(0f, (0.25f - u) / 0.25f);
        return 0.4f + 0.24f * bow * bow + 0.06f * stern;
    }

    /// Lofted hull: stations along Z, 6 planks (strakes) per side from keel to gunwale, an inner skin, the gunwale rim and a transom.
    static Mesh HullMesh()
    {
        string path = MeshDir + "/RowboatHull.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = m == null;
        if (isNew) m = new Mesh { name = "RowboatHull" }; else m.Clear();
        EnsureFolder(MeshDir);

        const int stations = 18, strakes = 6;
        const float thick = 0.035f;
        Vector3 P(int i, int k, int side, bool inner)
        {
            float z = Mathf.Lerp(HullStern, HullBow, i / (float)stations);
            float w = HullHalfWidth(z), yk = HullKeel(z), ys = HullSheer(z);
            float a = k / (float)strakes * Mathf.PI / 2f;
            float x = w * Mathf.Pow(Mathf.Sin(a), 0.8f);
            float y = yk + (ys - yk) * (1f - Mathf.Cos(a));
            if (inner) { x = Mathf.Max(0f, x - thick); y = Mathf.Min(ys, y + thick); }
            return new Vector3(side * x, y, z);
        }

        var verts = new List<Vector3>();
        var subs = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
        void Quad(Vector3 a, Vector3 b2, Vector3 c, Vector3 d, int sub, Vector3 outward)
        {
            Vector3 n = Vector3.Cross(b2 - a, c - a);
            if (Vector3.Dot(n, outward) < 0f) { Vector3 t = b2; b2 = d; d = t; }
            int o = verts.Count;
            verts.Add(a); verts.Add(b2); verts.Add(c); verts.Add(d);
            subs[sub].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
        }

        foreach (int side in new[] { -1, 1 })
            for (int i = 0; i < stations; i++)
                for (int k = 0; k < strakes; k++)
                {
                    Vector3 a = P(i, k, side, false), b2 = P(i + 1, k, side, false), c = P(i + 1, k + 1, side, false), d = P(i, k + 1, side, false);
                    Vector3 mid = (a + c) / 2f;
                    Vector3 axis = new Vector3(0f, Mathf.Lerp(HullKeel(mid.z), HullSheer(mid.z), 0.7f), mid.z);
                    Quad(a, b2, c, d, k % 2, mid - axis);                       // outside planks
                    Vector3 ai = P(i, k, side, true), bi = P(i + 1, k, side, true), ci = P(i + 1, k + 1, side, true), di = P(i, k + 1, side, true);
                    Quad(ai, bi, ci, di, 2, axis - (ai + ci) / 2f);           // inside
                    if (k == strakes - 1)                                     // gunwale rim
                        Quad(d, c, ci, di, 3, Vector3.up);
                }
        // transom (flat stern board), outside and inside
        for (int k = 0; k < strakes; k++)
        {
            Vector3 l0 = P(0, k, -1, false), l1 = P(0, k + 1, -1, false), r0 = P(0, k, 1, false), r1 = P(0, k + 1, 1, false);
            Quad(l0, r0, r1, l1, 3, Vector3.back);
            Quad(l0 + Vector3.forward * thick, r0 + Vector3.forward * thick, r1 + Vector3.forward * thick, l1 + Vector3.forward * thick, 2, Vector3.forward);
        }
        m.SetVertices(verts);
        m.subMeshCount = 4;
        for (int s = 0; s < 4; s++) m.SetTriangles(subs[s], s);
        m.RecalculateNormals();
        m.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    /// One of the other fishers: sits on a tackle box on the rear bench, stands up to fish.
    static FisherNPC Fisher(Transform boat, GameObject model, RuntimeAnimatorController ctrl, string name, Material lineMat, Material bobberMat, System.Random rng)
    {
        Material box = Mat("TackleBox", new Color(0.2f, 0.45f, 0.35f));
        float boxTop = BoatSeatY + 0.16f;
        Prim(PrimitiveType.Cube, "TackleBox", boat, new Vector3(0, BoatSeatY + 0.08f, RearSeatZ), new Vector3(0.5f, 0.16f, 0.3f), box);

        GameObject person = model != null && ctrl != null ? new GameObject(name) : PlaceholderPerson(rng);
        person.name = name;
        person.transform.SetParent(boat, false);
        FisherNPC npc = person.AddComponent<FisherNPC>();
        Transform rodTip = null;
        if (model != null && ctrl != null)
        {
            GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(model);
            m.transform.SetParent(person.transform, false);
            Animator a = m.GetComponent<Animator>();
            a.runtimeAnimatorController = ctrl;
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            // sit: hips right above the tackle box
            ClipAt(AnimDir + "NPC_Sitting.fbx").SampleAnimation(m, 0f);
            Vector3 hips = boat.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Hips).position);
            m.transform.localPosition = new Vector3(-hips.x, boxTop + 0.09f - hips.y, RearSeatZ - hips.z + 0.05f);

            // rod in the right hand, pointing forward-up during the cast
            AnimationClip cast = ClipAt(AnimDir + "NPC_FishingCast.fbx");
            cast.SampleAnimation(m, cast.length * 0.55f);
            Transform hand = a.GetBoneTransform(HumanBodyBones.RightHand);
            Vector3 want = (boat.forward * 0.75f + Vector3.up * 0.65f).normalized;
            Transform rod = new GameObject("Rod").transform;
            rod.SetParent(hand, false);
            rod.localPosition = Vector3.zero;
            rod.localRotation = Quaternion.FromToRotation(Vector3.up, hand.InverseTransformDirection(want));
            rod.localScale = Vector3.one / hand.lossyScale.x;
            Material rodMat = Mat("Rod", new Color(0.15f, 0.12f, 0.1f));
            Prim(PrimitiveType.Cylinder, "Pole", rod, new Vector3(0, 1.0f, 0), new Vector3(0.025f, 1.15f, 0.025f), rodMat);
            rodTip = new GameObject("RodTip").transform;
            rodTip.SetParent(rod, false);
            rodTip.localPosition = new Vector3(0, 2.15f, 0);
            ClipAt(AnimDir + "NPC_Sitting.fbx").SampleAnimation(m, 0f);
            a.Rebind();
            npc.animator = a;
            AnimationClip up = ClipAt(AnimDir + "NPC_StandUp.fbx");
            if (up) npc.standUpTime = up.length;
        }
        else
        {
            person.transform.localPosition = new Vector3(0, BoatFloorY, RearSeatZ);
            rodTip = new GameObject("RodTip").transform;
            rodTip.SetParent(person.transform, false);
            rodTip.localPosition = new Vector3(0.3f, 2.2f, 1.5f);
        }

        npc.rodTip = rodTip;
        npc.castPoint = boat.position + boat.forward * 5.5f;
        npc.castPoint.y = 0f;
        LineRenderer lr = person.AddComponent<LineRenderer>();
        lr.positionCount = 2; lr.widthMultiplier = 0.008f; lr.sharedMaterial = lineMat; lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        npc.line = lr;
        GameObject bob = Prim(PrimitiveType.Sphere, "Bobber " + name, null, npc.castPoint, Vector3.one * 0.09f, bobberMat);
        npc.bobber = bob.transform;
        return npc;
    }

    /// Sit (loop) -> StandUp -> Fish (cast, loop) -> SitDown (stand up played backwards) -> Sit, driven by bool "Fishing".
    static RuntimeAnimatorController FisherController()
    {
        AnimationClip sit = ClipAt(AnimDir + "NPC_Sitting.fbx"), up = ClipAt(AnimDir + "NPC_StandUp.fbx"), fish = ClipAt(AnimDir + "NPC_FishingCast.fbx");
        if (sit == null || up == null || fish == null) { Debug.LogWarning("[Ethics] Fisher animations missing in " + AnimDir); return null; }
        AnimationClip down = ReversedClip(up, AnimDir + "NPC_SitDown.anim");

        string path = AnimDir + "Fisher.controller";
        AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Fishing", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sSit = sm.AddState("Sit"); sSit.motion = sit;
        var sUp = sm.AddState("StandUp"); sUp.motion = up;
        var sFish = sm.AddState("Fish"); sFish.motion = fish;
        var sDown = sm.AddState("SitDown"); sDown.motion = down;
        sm.defaultState = sSit;
        var t1 = sSit.AddTransition(sUp); t1.hasExitTime = false; t1.duration = 0.25f; t1.AddCondition(AnimatorConditionMode.If, 0, "Fishing");
        var t2 = sUp.AddTransition(sFish); t2.hasExitTime = true; t2.exitTime = 0.95f; t2.duration = 0.3f;
        var t3 = sFish.AddTransition(sDown); t3.hasExitTime = false; t3.duration = 0.4f; t3.AddCondition(AnimatorConditionMode.IfNot, 0, "Fishing");
        var t3b = sUp.AddTransition(sDown); t3b.hasExitTime = true; t3b.exitTime = 0.95f; t3b.duration = 0.3f; t3b.AddCondition(AnimatorConditionMode.IfNot, 0, "Fishing");
        var t4 = sDown.AddTransition(sSit); t4.hasExitTime = true; t4.exitTime = 0.95f; t4.duration = 0.3f;
        return ctrl;
    }

    /// Copy of a (humanoid) clip with time reversed, e.g. "sit down" from "stand up".
    static AnimationClip ReversedClip(AnimationClip src, string path)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        bool isNew = clip == null;
        if (isNew) clip = new AnimationClip { name = System.IO.Path.GetFileNameWithoutExtension(path) };
        else clip.ClearCurves();
        float len = src.length;
        foreach (var binding in AnimationUtility.GetCurveBindings(src))
        {
            AnimationCurve c = AnimationUtility.GetEditorCurve(src, binding);
            var keys = c.keys;
            var rev = new Keyframe[keys.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                Keyframe k = keys[keys.Length - 1 - i];
                rev[i] = new Keyframe(len - k.time, k.value, -k.outTangent, -k.inTangent);
            }
            AnimationUtility.SetEditorCurve(clip, binding, new AnimationCurve(rev));
        }
        var settings = AnimationUtility.GetAnimationClipSettings(src);
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        if (isNew) AssetDatabase.CreateAsset(clip, path); else EditorUtility.SetDirty(clip);
        return clip;
    }

    static FishingSpot Swirl(Vector3 pos, Material ringMat, Material bubbleMat)
    {
        GameObject go = new GameObject("Swirl");
        go.transform.position = pos;
        FishingSpot s = go.AddComponent<FishingSpot>();
        var rings = new List<LineRenderer>();
        for (int i = 0; i < 3; i++)
        {
            LineRenderer lr = new GameObject("Ring").AddComponent<LineRenderer>();
            lr.transform.SetParent(go.transform, false);
            lr.useWorldSpace = false; lr.loop = true; lr.positionCount = 28; lr.widthMultiplier = 0.045f;
            lr.sharedMaterial = ringMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rings.Add(lr);
        }
        var bubbles = new List<Transform>();
        for (int i = 0; i < 6; i++)
            bubbles.Add(Prim(PrimitiveType.Sphere, "Bubble", go.transform, Vector3.zero, Vector3.one * 0.05f, bubbleMat).transform);
        s.rings = rings.ToArray();
        s.bubbles = bubbles.ToArray();
        return s;
    }

    /// Your rod, the bait, the aiming ring on the water and the throw-power bar in your view.
    static FishingCaster PlayerRod(Transform player, Transform cam, Material lineMat, Material bobberMat, bool v2 = false)
    {
        FishingCaster c = player.gameObject.AddComponent<FishingCaster>();
        c.head = cam;
        Transform rod = new GameObject("PlayerRod").transform;
        rod.SetParent(player, false);
        Material rodMat = Mat("Rod", new Color(0.15f, 0.12f, 0.1f));
        Prim(PrimitiveType.Cylinder, "Handle", rod, new Vector3(0, 0, 0.1f), new Vector3(0.04f, 0.15f, 0.04f), Mat("RodHandle", new Color(0.35f, 0.22f, 0.12f)), rot: Quaternion.Euler(90, 0, 0));
        Prim(PrimitiveType.Cylinder, "Pole", rod, new Vector3(0, 0, 1.2f), new Vector3(0.02f, 1.0f, 0.02f), rodMat, rot: Quaternion.Euler(90, 0, 0));
        Prim(PrimitiveType.Cylinder, "Reel", rod, new Vector3(0, -0.035f, 0.3f), new Vector3(0.045f, 0.012f, 0.045f), Mat("Reel", new Color(0.6f, 0.6f, 0.62f)), rot: Quaternion.Euler(0, 0, 90));
        c.rodRoot = rod;
        c.rodTip = new GameObject("RodTip").transform;
        c.rodTip.SetParent(rod, false);
        c.rodTip.localPosition = new Vector3(0, 0, 2.2f);

        LineRenderer lr = rod.gameObject.AddComponent<LineRenderer>();
        lr.positionCount = 2; lr.widthMultiplier = 0.006f; lr.sharedMaterial = lineMat; lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        c.line = lr;
        c.bobber = Prim(PrimitiveType.Sphere, "Bobber (you)", null, Vector3.zero, Vector3.one * 0.1f, bobberMat).transform;

        // aiming ring
        GameObject aim = new GameObject("AimMarker");
        LineRenderer ring = aim.AddComponent<LineRenderer>();
        ring.useWorldSpace = false; ring.loop = true; ring.positionCount = 24; ring.widthMultiplier = 0.05f;
        ring.sharedMaterial = Mat("AimRing", new Color(1f, 0.85f, 0.2f, 0.9f), "Sprites/Default");
        for (int i = 0; i < 24; i++) { float a = i / 24f * Mathf.PI * 2f; ring.SetPosition(i, new Vector3(Mathf.Cos(a) * 0.45f, 0f, Mathf.Sin(a) * 0.45f)); }
        c.aimMarker = aim.transform;

        // power bar + hint, fixed in your view
        Transform hud = new GameObject("FishingHUD").transform;
        hud.SetParent(cam, false);
        hud.localPosition = new Vector3(0, -0.16f, 1.0f);
        GameObject bar = new GameObject("PowerBar");
        bar.transform.SetParent(hud, false);
        bar.transform.localScale = new Vector3(0.3f, 0.025f, 1f);
        Prim(PrimitiveType.Quad, "Bg", bar.transform, Vector3.zero, Vector3.one, Mat("PowerBg", new Color(0, 0, 0, 0.6f), "Sprites/Default"));
        Transform fill = Prim(PrimitiveType.Quad, "Fill", bar.transform, new Vector3(-0.25f, 0, -0.001f), new Vector3(0.5f, 1f, 1f), Mat("PowerFill", new Color(0.3f, 0.9f, 0.4f), "Sprites/Default")).transform;
        c.powerBar = bar;
        c.powerFill = fill;
        TextMeshPro hint = Text("Hint", hud, new Vector3(0, -0.05f, 0), new Vector2(0.6f, 0.06f), "", new Color(1f, 0.95f, 0.75f), 0.35f);
        c.hint = hint;
        if (v2) FightHud(c, hud);
        return c;
    }

    /// A small wooden fisherman's hut from the Kenney fantasy-town kit (modules of 1 m, scaled).
    static void Hut(Transform parent, Vector3 pos, float yaw, float scale, System.Random rng)
    {
        Transform h = new GameObject("Hut").transform;
        h.SetParent(parent, false);
        h.position = pos;
        h.rotation = Quaternion.Euler(0, yaw, 0);
        h.localScale = Vector3.one * scale;
        // two cells along z; wall pieces sit on the cell's -x edge, rotated to the other edges
        Kit(TownKit + "wall-wood-window-shutters.fbx", h, new Vector3(0, 0, 0), Quaternion.Euler(0, 0, 0), 1f);
        Kit(TownKit + "wall-wood.fbx", h, new Vector3(0, 0, 1), Quaternion.Euler(0, 0, 0), 1f);
        Kit(TownKit + "wall-wood.fbx", h, new Vector3(0, 0, 0), Quaternion.Euler(0, 180, 0), 1f);
        Kit(TownKit + "wall-wood-window-shutters.fbx", h, new Vector3(0, 0, 1), Quaternion.Euler(0, 180, 0), 1f);
        Kit(TownKit + "wall-wood-door.fbx", h, new Vector3(0, 0, 0), Quaternion.Euler(0, -90, 0), 1f);
        Kit(TownKit + "wall-wood.fbx", h, new Vector3(0, 0, 1), Quaternion.Euler(0, 90, 0), 1f);
        Kit(TownKit + "roof-gable.fbx", h, new Vector3(0, 1, 0), Quaternion.Euler(0, 90, 0), 1f);
        Kit(TownKit + "roof-gable.fbx", h, new Vector3(0, 1, 1), Quaternion.Euler(0, 90, 0), 1f);
        Kit(TownKit + "chimney.fbx", h, new Vector3(0.2f, 1.1f, 1.2f), Quaternion.identity, 1f);
        Kit(TownKit + "lantern.fbx", h, new Vector3(0.6f, 0, -0.9f), Quaternion.identity, 0.8f);
        Kit(TownKit + "stall-bench.fbx", h, new Vector3(-0.9f, 0, 0.3f), Quaternion.Euler(0, 90, 0), 1f);
        for (int i = 0; i < 4; i++)
            Kit(TownKit + "fence.fbx", h, new Vector3(1.6f, 0, -1f + i), Quaternion.Euler(0, 180, 0), 1f);
        Kit(TownKit + "tree.fbx", h, new Vector3(-1.8f, 0, 2.2f), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), 1.6f);
        Kit(TownKit + "tree-high.fbx", h, new Vector3(1.5f, 0, 2.8f), Quaternion.Euler(0, (float)rng.NextDouble() * 360f, 0), 1.5f);
        Kit(TownKit + "rock-large.fbx", h, new Vector3(-1.4f, 0, -1.6f), Quaternion.identity, 1f);
        // jetty out into the lake
        Material wood = Mat("Wood", new Color(0.5f, 0.36f, 0.22f));
        Prim(PrimitiveType.Cube, "Jetty", h, new Vector3(0, 0.12f, -3.2f), new Vector3(0.6f, 0.06f, 3.2f), wood);
        foreach (float z in new[] { -2f, -3.2f, -4.4f })
            foreach (int s in new[] { -1, 1 })
                Prim(PrimitiveType.Cylinder, "Post", h, new Vector3(s * 0.28f, 0f, z), new Vector3(0.06f, 0.25f, 0.06f), wood);
    }

    const float RiverAngle = 40f;      // the river flows into the lake from this direction (degrees around Y)
    const float ShoreRadius = 80f;

    static bool NearRiver(float angle, float halfWidthDeg = 9f) => Mathf.Abs(Mathf.DeltaAngle(angle, RiverAngle)) < halfWidthDeg;

    static void LakeEnvironment(Transform env)
    {
        Material water = TransparentMat("Water", new Color(0.05f, 0.3f, 0.36f, 0.45f));
        Prim(PrimitiveType.Plane, "WaterSurface", env, Vector3.zero, new Vector3(45, 1, 45), water);
        Prim(PrimitiveType.Plane, "LakeBed", env, new Vector3(0, -4.2f, 0), new Vector3(45, 1, 45), Mat("LakeBed", new Color(0.42f, 0.38f, 0.28f)));

        var rng = new System.Random(21);
        float R() => (float)rng.NextDouble();
        LakeBottom(env, rng);

        Material[] hillMats = { Mat("HillA", new Color(0.3f, 0.45f, 0.26f)), Mat("HillB", new Color(0.36f, 0.5f, 0.3f)), Mat("HillRock", new Color(0.5f, 0.5f, 0.48f)) };
        // wooded hills behind the forest, a gap where the river comes through
        for (float a = 0f; a < 360f; a += 12f)
        {
            if (NearRiver(a, 14f)) continue;
            float r = 125f + R() * 25f;
            Vector3 p = Quaternion.Euler(0, a, 0) * new Vector3(0, 0, r);
            float h = 22f + R() * 30f;
            Prim(PrimitiveType.Sphere, "Hill", env, p + Vector3.down * h * 0.25f, new Vector3(50f + R() * 20f, h, 50f + R() * 20f), hillMats[rng.Next(2)]);
        }
        Mountains(env, rng);

        Mesh crown = CrownMesh(), roof = RoofMesh();
        Material trunk = Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f));
        Material[] leaves = { Mat("LeavesA", new Color(0.24f, 0.45f, 0.2f)), Mat("LeavesB", new Color(0.32f, 0.52f, 0.22f)), Mat("LeavesC", new Color(0.2f, 0.38f, 0.22f)) };
        Material shore = Mat("Shore", new Color(0.55f, 0.52f, 0.4f));
        // forest around the shore: two loose rows of trees, bushes, rocks and tall grass at the water's edge
        for (float a = 0f; a < 360f; a += 6f)
        {
            if (NearRiver(a)) continue;
            Vector3 p = Quaternion.Euler(0, a + R() * 4f, 0) * new Vector3(0, 0, ShoreRadius - 6f + R() * 8f);
            Tree(env, p + Vector3.up * 0.7f, 1.3f + R() * 0.6f, crown, trunk, leaves[rng.Next(leaves.Length)]);
        }
        for (float a = 3f; a < 360f; a += 9f)
        {
            if (NearRiver(a)) continue;
            Vector3 p = Quaternion.Euler(0, a + R() * 4f, 0) * new Vector3(0, 0, ShoreRadius + 9f + R() * 8f);
            Tree(env, p + Vector3.up * 0.5f, 1.6f + R() * 0.6f, crown, trunk, leaves[rng.Next(leaves.Length)]);
        }
        string[] shoreStuff = { "Bush_Common", "Bush_Common_Flowers", "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Grass_Common_Tall", "Grass_Wispy_Tall", "Fern_1", "Plant_1_Big" };
        for (float a = 1f; a < 360f; a += 4f)
        {
            if (NearRiver(a, 6f)) continue;
            Vector3 p = Quaternion.Euler(0, a + R() * 3f, 0) * new Vector3(0, 0, ShoreRadius - 15f + R() * 6f);
            string n = shoreStuff[rng.Next(shoreStuff.Length)];
            NatureModel(env, n, p + Vector3.up * 0.4f, R() * 360f, n.StartsWith("Rock") ? 0.8f + R() * 0.8f : n.StartsWith("Fern") ? 0.4f : 1.4f + R() * 0.8f);
        }
        for (float a = 0f; a < 360f; a += 8f)   // beach and meadow around the lake
        {
            if (NearRiver(a, 12f)) continue;
            Prim(PrimitiveType.Sphere, "Shore", env, Quaternion.Euler(0, a, 0) * new Vector3(0, -0.5f, ShoreRadius), new Vector3(34f, 3f, 34f), a % 16f == 0f ? shore : hillMats[0]);
        }
        // fishermen's huts with jetties at the shore, one of them right in front of you
        foreach (float a in new[] { 8f, 140f, 215f, 300f })
        {
            Vector3 p = Quaternion.Euler(0, a, 0) * new Vector3(0, 0.5f, ShoreRadius - 12f);
            Hut(env, p, a, 3.2f, rng);   // door and jetty face the lake
        }
        River(env, water, hillMats[0], rng);
    }

    /// Stones, sunken logs, water plants and an old sunken boat on the lake bed.
    static void LakeBottom(Transform env, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        Material rock = Mat("Rock", new Color(0.4f, 0.4f, 0.38f));
        Material weed = Mat("Weed", new Color(0.2f, 0.4f, 0.18f));
        string[] rocks = { "Rock_Medium_1", "Rock_Medium_2", "Rock_Medium_3", "Pebble_Round_1", "Pebble_Round_3" };
        string[] plants = { "Grass_Wispy_Tall", "Grass_Common_Tall", "Fern_1" };   // small enough to stay well under water
        for (int i = 0; i < 70; i++)
        {
            Vector3 p = new Vector3((R() - 0.5f) * 44f, -4.2f, (R() - 0.35f) * 44f);
            string n = rocks[rng.Next(rocks.Length)];
            if (NatureModel(env, n, p - Vector3.up * 0.2f, R() * 360f, n.StartsWith("Pebble") ? 2f + R() * 3f : 0.4f + R() * 0.9f) == null)
                Prim(PrimitiveType.Sphere, "Stone", env, p, new Vector3(0.6f + R() * 1.5f, 0.4f + R() * 0.8f, 0.6f + R() * 1.5f), rock);
        }
        for (int i = 0; i < 90; i++)
        {
            Vector3 p = new Vector3((R() - 0.5f) * 44f, -4.2f, (R() - 0.35f) * 44f);
            if (new Vector2(p.x, p.z).magnitude < 3f) continue;   // nothing right under your boat
            string n = plants[rng.Next(plants.Length)];
            if (NatureModel(env, n, p, R() * 360f, n.StartsWith("Fern") ? 0.2f : 0.8f + R() * 0.6f) == null)
                Prim(PrimitiveType.Cube, "Weed", env, p + Vector3.up * 0.6f, new Vector3(0.05f, 1.2f + R() * 1.2f, 0.12f), weed, rot: Quaternion.Euler(R() * 20f - 10f, R() * 180f, R() * 20f - 10f));
        }
        // sunken logs
        for (int i = 0; i < 5; i++)
        {
            Vector3 p = new Vector3((R() - 0.5f) * 36f, -4.0f, (R() - 0.3f) * 36f);
            GameObject log = NatureModel(env, "DeadTree_2", p, 0f, 0.55f + R() * 0.3f);
            if (log) log.transform.rotation = Quaternion.Euler(0, R() * 360f, 0) * Quaternion.Euler(86f, 0, 0);
        }
        // an old boat on the bottom
        Transform wreck = new GameObject("SunkenBoat").transform;
        wreck.SetParent(env, false);
        wreck.position = new Vector3(-6.5f, -3.75f, 11f);
        wreck.rotation = Quaternion.Euler(0, 35f, 168f);
        Rowboat(wreck);
        foreach (var r in wreck.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// Snowy mountains far behind the hills.
    static void Mountains(Transform env, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        Material rockMat = Mat("MountainRock", new Color(0.46f, 0.5f, 0.56f));
        Material snow = Mat("Snow", new Color(0.95f, 0.96f, 0.98f));
        Material forest = Mat("MountainForest", new Color(0.24f, 0.36f, 0.24f));
        int i = 0;
        for (float a = 10f; a < 360f; a += 32f + R() * 18f, i++)
        {
            float dist = 400f + R() * 140f;
            Vector3 p = Quaternion.Euler(0, a, 0) * new Vector3(0, -5f, dist);
            GameObject m = new GameObject("Mountain");
            m.transform.SetParent(env, false);
            m.transform.position = p;
            m.transform.rotation = Quaternion.Euler(0, R() * 360f, 0);
            float h = 110f + R() * 120f;
            m.transform.localScale = new Vector3(h * (0.6f + R() * 0.3f), h, h * (0.6f + R() * 0.3f));
            m.AddComponent<MeshFilter>().sharedMesh = MountainMesh(i % 3);
            m.AddComponent<MeshRenderer>().sharedMaterials = new[] { forest, rockMat, snow };
        }
    }

    /// Jagged cone, unit height, base radius ~1: forest at the foot, rock, snow on top.
    static Mesh MountainMesh(int variant)
    {
        string path = MeshDir + "/Mountain" + variant + ".asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(MeshDir);
        var rng = new System.Random(100 + variant);
        float R() => (float)rng.NextDouble();
        const int seg = 14, rings = 5;
        var ring = new Vector3[rings + 1, seg];
        for (int r = 0; r <= rings; r++)
        {
            float k = r / (float)rings;                       // 0 = base, 1 = near the top
            float y = k * (0.85f + R() * 0.1f);
            for (int s = 0; s < seg; s++)
            {
                float a = s / (float)seg * Mathf.PI * 2f;
                float rad = (1f - k) * (0.75f + R() * 0.45f) + 0.02f;
                ring[r, s] = new Vector3(Mathf.Cos(a) * rad, y + (r > 0 ? (R() - 0.5f) * 0.06f : 0f), Mathf.Sin(a) * rad);
            }
        }
        Vector3 top = new Vector3((R() - 0.5f) * 0.1f, 1f, (R() - 0.5f) * 0.1f);
        var verts = new List<Vector3>();
        var subs = new[] { new List<int>(), new List<int>(), new List<int>() };
        void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 center = new Vector3(0f, (a.y + b.y + c.y) / 3f, 0f);
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - center) < 0f) { Vector3 x = b; b = c; c = x; }
            float hy = (a.y + b.y + c.y) / 3f;
            int sub = hy < 0.22f ? 0 : hy < 0.62f ? 1 : 2;
            int o = verts.Count; verts.Add(a); verts.Add(b); verts.Add(c);
            subs[sub].Add(o); subs[sub].Add(o + 1); subs[sub].Add(o + 2);
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < seg; s++)
            {
                int s2 = (s + 1) % seg;
                Tri(ring[r, s], ring[r, s2], ring[r + 1, s2]);
                Tri(ring[r, s], ring[r + 1, s2], ring[r + 1, s]);
            }
        for (int s = 0; s < seg; s++) Tri(ring[rings, s], ring[rings, (s + 1) % seg], top);
        m = new Mesh { name = "Mountain" };
        m.SetVertices(verts);
        m.subMeshCount = 3;
        for (int i = 0; i < 3; i++) m.SetTriangles(subs[i], i);
        m.RecalculateNormals(); m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// A river flowing into the lake through the forest, with foam drifting downstream and a watermill at its mouth.
    static void River(Transform env, Material water, Material bank, System.Random rng)
    {
        float R() => (float)rng.NextDouble();
        Quaternion dir = Quaternion.Euler(0, RiverAngle, 0);
        Transform river = new GameObject("River").transform;
        river.SetParent(env, false);
        river.rotation = dir;
        const float width = 9f, start = 58f, end = 330f;
        float len = end - start, mid = (start + end) / 2f;
        Prim(PrimitiveType.Cube, "RiverWater", river, new Vector3(0, -0.02f, mid), new Vector3(width, 0.04f, len), water);
        Prim(PrimitiveType.Cube, "RiverBed", river, new Vector3(0, -1.2f, mid), new Vector3(width + 2f, 0.1f, len), Mat("LakeBed", new Color(0.42f, 0.38f, 0.28f)));
        foreach (int s in new[] { -1, 1 })
        {
            Prim(PrimitiveType.Cube, "Bank", river, new Vector3(s * (width / 2f + 9f), 0.3f, mid + 6f), new Vector3(18f, 1.2f, len + 12f), bank);
            Prim(PrimitiveType.Cube, "BankEdge", river, new Vector3(s * (width / 2f + 0.6f), -0.1f, mid), new Vector3(1.4f, 0.6f, len), Mat("Shore", new Color(0.55f, 0.52f, 0.4f)), rot: Quaternion.Euler(0, 0, s * 20f));
            for (float z = start + 4f; z < 200f; z += 9f + R() * 8f)
            {
                Mesh crown = CrownMesh();
                Tree(river, new Vector3(s * (width / 2f + 5f + R() * 8f), 0.9f, z), 1.3f + R() * 0.5f, crown,
                     Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f)), Mat("LeavesA", new Color(0.24f, 0.45f, 0.2f)));
                if (R() < 0.6f) NatureModel(river, R() < 0.5f ? "Rock_Medium_2" : "Bush_Common", new Vector3(s * (width / 2f + 1.2f), 0.2f, z + 3f), R() * 360f, 0.7f + R() * 0.6f);
            }
        }
        // drifting foam shows the current
        Material foam = Mat("Foam", new Color(1f, 1f, 1f, 0.7f), "Sprites/Default");
        var flecks = new List<Transform>();
        for (int i = 0; i < 40; i++)
        {
            GameObject f = Prim(PrimitiveType.Quad, "Foam", river, new Vector3((R() - 0.5f) * (width - 1.5f), 0.03f, start + R() * 150f),
                                new Vector3(0.25f + R() * 0.5f, 0.12f + R() * 0.2f, 1f), foam, rot: Quaternion.Euler(90, 0, 0));
            flecks.Add(f.transform);
        }
        RiverFlow flow = river.gameObject.AddComponent<RiverFlow>();
        flow.flecks = flecks.ToArray();
        flow.zStart = start - 6f; flow.zEnd = start + 150f; flow.halfWidth = width / 2f - 0.8f;
        AudioSource sound = new GameObject("RiverSound").AddComponent<AudioSource>();
        sound.transform.SetParent(river, false);
        sound.transform.localPosition = new Vector3(0, 0, start + 8f);
        sound.spatialBlend = 1f; sound.minDistance = 12f; sound.maxDistance = 90f; sound.playOnAwake = false;
        flow.sound = sound;

        // watermill on the left bank, wheel turning in the water
        Transform mill = new GameObject("Watermill").transform;
        mill.SetParent(river, false);
        mill.localPosition = new Vector3(-(width / 2f + 1.4f), 0f, start + 14f);
        mill.localRotation = Quaternion.identity;
        GameObject wheel = Kit(TownKit + "watermill.fbx", mill, new Vector3(1.0f, 0.2f, 0f), Quaternion.identity, 3.6f);
        if (wheel)
        {
            Spinner sp = wheel.AddComponent<Spinner>();
            sp.axis = Vector3.right;
            sp.degreesPerSecond = -25f;
        }
        Hut(mill, Vector3.zero, -90f, 3.4f, rng);
        Transform hut = mill.Find("Hut");
        hut.localPosition = new Vector3(-3.6f, 0.3f, 0f);
        hut.localRotation = Quaternion.Euler(0, -90f, 0);   // door towards the river
    }


    static Mesh FishMesh()
    {
        string path = MeshDir + "/FishV2.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(MeshDir);
        Vector3 nose = new Vector3(0, 0, 0.26f), top = new Vector3(0, 0.11f, 0.04f), bottom = new Vector3(0, -0.09f, 0.04f),
                left = new Vector3(-0.08f, 0, 0.04f), right = new Vector3(0.08f, 0, 0.04f), root = new Vector3(0, 0, -0.15f),
                tailTop = new Vector3(0, 0.09f, -0.26f), tailBottom = new Vector3(0, -0.09f, -0.26f), fin = new Vector3(0, 0.15f, -0.02f);
        var body = new List<Vector3[]>
        {
            new[] { nose, top, right }, new[] { nose, right, bottom }, new[] { nose, bottom, left }, new[] { nose, left, top },
            new[] { root, right, top }, new[] { root, bottom, right }, new[] { root, left, bottom }, new[] { root, top, left },
        };
        var verts = new List<Vector3>();
        Vector3 center = new Vector3(0, 0, 0.04f);
        foreach (var t in body)
        {
            Vector3 a = t[0], b = t[1], c = t[2];
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - center) < 0f) { Vector3 x = b; b = c; c = x; }
            verts.Add(a); verts.Add(b); verts.Add(c);
        }
        // tail and back fin, visible from both sides
        foreach (var t in new[] { new[] { root, tailTop, tailBottom }, new[] { top, fin, root } })
        {
            verts.Add(t[0]); verts.Add(t[1]); verts.Add(t[2]);
            verts.Add(t[0]); verts.Add(t[2]); verts.Add(t[1]);
        }
        var tris = new int[verts.Count];
        for (int i = 0; i < tris.Length; i++) tris[i] = i;
        m = new Mesh { name = "Fish", vertices = verts.ToArray(), triangles = tris };
        m.RecalculateNormals();
        m.RecalculateBounds();
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Material TransparentMat(string name, Color c)
    {
        Material m = Mat(name, c);
        m.SetFloat("_Mode", 2f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.DisableKeyword("_ALPHATEST_ON");
        m.EnableKeyword("_ALPHABLEND_ON");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        m.renderQueue = 3000;
        m.SetFloat("_Glossiness", 0.6f);
        return m;
    }
}
