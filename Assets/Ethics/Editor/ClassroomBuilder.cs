using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// The start scene: an empty classroom. The games are chosen on the chalkboard at the front,
/// so you first walk up to it (look at the floor and tilt your head).
/// </summary>
public static partial class EthicsSceneBuilder
{
    const float RoomHalfX = 5f, RoomBackZ = -7f, RoomFrontZ = 7f, RoomHeight = 3.4f;
    static readonly Color ChalkColor = new Color(0.96f, 0.96f, 0.9f, 0.92f);
    const string ChalkFontPath = Root + "/Fonts/Chalk SDF.asset";
    const string FurnitureKit = "Assets/kenney_furniture/Models/FBX format/";
    const float FurnitureScale = 0.2f;   // the Kenney furniture is modelled at 5 units per metre

    /// Kenney furniture model standing with its footprint centred on pos (the kit's pivots sit in a corner). Null if missing.
    static GameObject Furniture(string name, Transform parent, Vector3 pos, float yaw, float scale = FurnitureScale)
    {
        GameObject g = Kit(FurnitureKit + name + ".fbx", parent, Vector3.zero, Quaternion.identity, scale);
        if (g == null) return null;
        Bounds b = WorldBounds(g);
        Vector3 offset = new Vector3(b.center.x, b.min.y, b.center.z) - g.transform.position;
        Transform holder = new GameObject(name).transform;
        holder.SetParent(parent, false);
        holder.localPosition = pos;
        holder.localRotation = Quaternion.Euler(0, yaw, 0);
        g.transform.SetParent(holder, false);
        g.transform.localPosition = -offset;
        return holder.gameObject;
    }

    /// TextMeshPro font asset from the Cabin Sketch font (chalk handwriting), created once.
    static TMP_FontAsset ChalkFont()
    {
        var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ChalkFontPath);
        if (fa != null) return fa;
        Font font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Fonts/CabinSketch-Bold.ttf");
        if (font == null) return null;
        fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        fa.name = "Chalk SDF";
        AssetDatabase.CreateAsset(fa, ChalkFontPath);
        fa.atlasTextures[0].name = "Chalk Atlas";
        AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
        fa.material.name = "Chalk Material";
        AssetDatabase.AddObjectToAsset(fa.material, fa);
        fa.TryAddCharacters(" !\"#%&'()*+,-./0123456789:;?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzäöüÄÖÜß–");
        EditorUtility.SetDirty(fa);
        AssetDatabase.SaveAssets();
        return fa;
    }

    static void BuildSelection()
    {
        Scene scene = NewScene(new Color(0.62f, 0.6f, 0.56f));
        Sun(new Vector3(32, 115, 0), 1.0f);   // sunlight falling in through the windows on the left
        RenderSettings.fog = false;
        StationMaterials();

        Material wall = Mat("ClassWall", new Color(0.9f, 0.86f, 0.76f));
        Material wainscot = Mat("ClassWainscot", new Color(0.42f, 0.52f, 0.47f));
        Material floorMat = Mat("ClassFloor", new Color(0.55f, 0.38f, 0.22f));
        Material ceiling = Mat("ClassCeiling", new Color(0.95f, 0.95f, 0.93f));
        Material frame = Mat("WindowFrame", new Color(0.95f, 0.95f, 0.95f));
        Material glassMat = TransparentMat("ClassWindowGlass", new Color(0.75f, 0.88f, 0.95f, 0.15f));
        Material woodDesk = Mat("DeskWood", new Color(0.72f, 0.55f, 0.36f));
        Material metal = Mat("DeskMetal", new Color(0.25f, 0.27f, 0.3f));

        Transform room = new GameObject("Classroom").transform;
        float w = RoomHalfX * 2f, d = RoomFrontZ - RoomBackZ, cz = (RoomFrontZ + RoomBackZ) / 2f;
        Walkable(Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, cz), new Vector3(w, 0.1f, d), floorMat));
        for (float x = -RoomHalfX + 0.25f; x < RoomHalfX; x += 0.5f)   // floorboard lines
            Prim(PrimitiveType.Cube, "Board", room, new Vector3(x, 0.001f, cz), new Vector3(0.01f, 0.002f, d), Mat("FloorGap", new Color(0.4f, 0.27f, 0.15f)));
        Prim(PrimitiveType.Cube, "Ceiling", room, new Vector3(0, RoomHeight, cz), new Vector3(w, 0.1f, d), ceiling);

        // walls: front, back, right solid; left wall with three windows
        Prim(PrimitiveType.Cube, "WallFront", room, new Vector3(0, RoomHeight / 2, RoomFrontZ), new Vector3(w, RoomHeight, 0.15f), wall);
        Prim(PrimitiveType.Cube, "WallBack", room, new Vector3(0, RoomHeight / 2, RoomBackZ), new Vector3(w, RoomHeight, 0.15f), wall);
        Prim(PrimitiveType.Cube, "WallRight", room, new Vector3(RoomHalfX, RoomHeight / 2, cz), new Vector3(0.15f, RoomHeight, d), wall);
        float sill = 0.95f, lintel = 2.75f;
        Prim(PrimitiveType.Cube, "WallLeftLow", room, new Vector3(-RoomHalfX, sill / 2, cz), new Vector3(0.15f, sill, d), wall);
        Prim(PrimitiveType.Cube, "WallLeftHigh", room, new Vector3(-RoomHalfX, (lintel + RoomHeight) / 2, cz), new Vector3(0.15f, RoomHeight - lintel, d), wall);
        float[] windows = { -4.2f, 0f, 4.2f };
        const float winW = 2.4f;
        float prev = RoomBackZ;
        foreach (float wz in windows)
        {
            float a = prev, b = wz - winW / 2;
            Prim(PrimitiveType.Cube, "Pier", room, new Vector3(-RoomHalfX, (sill + lintel) / 2, (a + b) / 2), new Vector3(0.15f, lintel - sill, b - a), wall);
            prev = wz + winW / 2;
            Prim(PrimitiveType.Cube, "Glass", room, new Vector3(-RoomHalfX, (sill + lintel) / 2, wz), new Vector3(0.02f, lintel - sill, winW), glassMat);
            Prim(PrimitiveType.Cube, "FrameMid", room, new Vector3(-RoomHalfX, (sill + lintel) / 2, wz), new Vector3(0.08f, lintel - sill, 0.06f), frame);
            Prim(PrimitiveType.Cube, "FrameBar", room, new Vector3(-RoomHalfX, 2.05f, wz), new Vector3(0.08f, 0.06f, winW), frame);
            Prim(PrimitiveType.Cube, "Sill", room, new Vector3(-RoomHalfX + 0.12f, sill, wz), new Vector3(0.3f, 0.05f, winW + 0.1f), frame);
        }
        Prim(PrimitiveType.Cube, "Pier", room, new Vector3(-RoomHalfX, (sill + lintel) / 2, (prev + RoomFrontZ) / 2), new Vector3(0.15f, lintel - sill, RoomFrontZ - prev), wall);
        // painted lower wall band
        Prim(PrimitiveType.Cube, "WainscotBack", room, new Vector3(0, 0.5f, RoomBackZ + 0.08f), new Vector3(w, 1f, 0.02f), wainscot);
        Prim(PrimitiveType.Cube, "WainscotRight", room, new Vector3(RoomHalfX - 0.08f, 0.5f, cz), new Vector3(0.02f, 1f, d), wainscot);
        Prim(PrimitiveType.Cube, "WainscotFront", room, new Vector3(0, 0.5f, RoomFrontZ - 0.08f), new Vector3(w, 1f, 0.02f), wainscot);

        // ceiling lights
        Material lamp = Mat("CeilingLamp", new Color(1f, 1f, 0.95f));
        lamp.EnableKeyword("_EMISSION"); lamp.SetColor("_EmissionColor", new Color(1f, 0.97f, 0.9f) * 1.2f);
        foreach (float lz in new[] { -3.5f, 0.5f, 4.5f })
            foreach (float lx in new[] { -2.2f, 2.2f })
                Prim(PrimitiveType.Cube, "Lamp", room, new Vector3(lx, RoomHeight - 0.08f, lz), new Vector3(1.4f, 0.05f, 0.35f), lamp);
        foreach (float lz in new[] { -3f, 3f })
        {
            Light l = new GameObject("RoomLight").AddComponent<Light>();
            l.type = LightType.Point; l.range = 9f; l.intensity = 0.9f; l.color = new Color(1f, 0.96f, 0.88f);
            l.transform.position = new Vector3(0, RoomHeight - 0.4f, lz);
        }

        // student desks with chairs, the teacher's desk at the front
        foreach (float row in new[] { -4.3f, -2.1f, 0.1f, 2.3f })
            foreach (float col in new[] { -2.7f, 0f, 2.7f })
                Desk(room, new Vector3(col, 0, row), woodDesk, metal);
        Transform teacher = new GameObject("TeacherDesk").transform;
        teacher.SetParent(room, false);
        teacher.localPosition = new Vector3(2.6f, 0, 5.3f);
        bool kit = Furniture("desk", teacher, Vector3.zero, 180f) != null;
        if (kit)
        {
            Furniture("computerScreen", teacher, new Vector3(0.45f, 0.77f, 0.15f), 180f);
            Furniture("chairDesk", room, new Vector3(2.6f, 0, 5.95f), 180f);
            Furniture("trashcan", room, new Vector3(3.75f, 0, 5.6f), 0f, 0.11f);
            Furniture("bookcaseOpen", room, new Vector3(-RoomHalfX + 0.35f, 0, -6.4f), 90f);
            Furniture("bookcaseOpen", room, new Vector3(-RoomHalfX + 0.35f, 0, -5.55f), 90f);
            Furniture("coatRackStanding", room, new Vector3(RoomHalfX - 0.5f, 0, RoomBackZ + 2.6f), 0f);
            Furniture("pottedPlant", room, new Vector3(RoomHalfX - 0.5f, 0, RoomFrontZ - 0.6f), 30f);
            Furniture("books", teacher, new Vector3(-0.2f, 0.77f, 0.1f), 15f);
            foreach (float lz in new[] { -3.5f, 0.5f, 4.5f })
                foreach (float lx in new[] { -2.2f, 2.2f })
                    Furniture("lampSquareCeiling", room, new Vector3(lx, RoomHeight - 0.46f, lz), 0f);
        }
        else
        {
            Prim(PrimitiveType.Cube, "Top", teacher, new Vector3(0, 0.76f, 0), new Vector3(1.8f, 0.05f, 0.8f), woodDesk);
            Prim(PrimitiveType.Cube, "Body", teacher, new Vector3(0, 0.38f, 0.05f), new Vector3(1.7f, 0.74f, 0.65f), Mat("TeacherDeskBody", new Color(0.55f, 0.4f, 0.26f)));
        }
        Prim(PrimitiveType.Sphere, "Globe", teacher, new Vector3(-0.55f, 1.0f, 0.1f), Vector3.one * 0.3f, Mat("Globe", new Color(0.2f, 0.45f, 0.75f)));
        Prim(PrimitiveType.Cylinder, "GlobeFoot", teacher, new Vector3(-0.55f, 0.82f, 0.1f), new Vector3(0.12f, 0.03f, 0.12f), metal);
        Prim(PrimitiveType.Sphere, "Apple", teacher, new Vector3(0.5f, 0.83f, -0.15f), Vector3.one * 0.08f, Mat("Apple", new Color(0.8f, 0.1f, 0.08f)));
        Color[] bookCols = { new Color(0.6f, 0.15f, 0.12f), new Color(0.15f, 0.3f, 0.55f), new Color(0.2f, 0.45f, 0.25f), new Color(0.75f, 0.6f, 0.2f) };
        for (int i = 0; i < 4; i++)
            Prim(PrimitiveType.Cube, "Book", teacher, new Vector3(0.1f, 0.81f + i * 0.04f, 0.15f), new Vector3(0.3f, 0.04f, 0.22f), Mat("Book" + i, bookCols[i]), rot: Quaternion.Euler(0, i * 9f, 0));
        if (!kit) Desk(room, new Vector3(2.6f, 0, 4.6f), woodDesk, metal, chairOnly: true);

        // bookshelf, plant, posters, clock, door
        Transform shelf = new GameObject("Bookshelf").transform;
        shelf.SetParent(room, false);
        shelf.localPosition = new Vector3(RoomHalfX - 0.3f, 0, -4.5f);
        Prim(PrimitiveType.Cube, "Case", shelf, new Vector3(0, 1f, 0), new Vector3(0.4f, 2f, 1.6f), Mat("ShelfWood", new Color(0.5f, 0.36f, 0.22f)));
        var rng = new System.Random(4);
        for (int s = 0; s < 4; s++)
            for (float z = -0.7f; z < 0.7f; z += 0.09f + (float)rng.NextDouble() * 0.05f)
                Prim(PrimitiveType.Cube, "Book", shelf, new Vector3(-0.08f, 0.3f + s * 0.45f, z), new Vector3(0.25f, 0.28f + (float)rng.NextDouble() * 0.08f, 0.06f), Mat("Book" + rng.Next(4), bookCols[rng.Next(4)]));
        NatureModel(room, "Plant_1_Big", new Vector3(-RoomHalfX + 0.6f, 0.45f, RoomFrontZ - 0.7f), 30f, 0.6f);
        Prim(PrimitiveType.Cylinder, "Pot", room, new Vector3(-RoomHalfX + 0.6f, 0.22f, RoomFrontZ - 0.7f), new Vector3(0.45f, 0.22f, 0.45f), Mat("Pot", new Color(0.7f, 0.35f, 0.2f)));
        BuildClock(room, new Vector3(RoomHalfX - 0.09f, 2.6f, 1.5f), 0.45f, Quaternion.Euler(0, 90, 0));
        // realistic printed posters (paper texture, pinned or taped)
        Poster(room, new Vector3(RoomHalfX - 0.085f, 1.75f, 3.2f), Quaternion.Euler(0, 90, 0), "Think", "THINK\nbefore you\nACT", new Color(0.85f, 0.55f, 0.1f), 0, -1.5f);
        Poster(room, new Vector3(RoomHalfX - 0.085f, 1.75f, -2.4f), Quaternion.Euler(0, 90, 0), "Choices", "Every choice\nhas a\nconsequence", new Color(0.15f, 0.45f, 0.65f), 1, 1.2f);
        Poster(room, new Vector3(-1.5f, 1.75f, RoomBackZ + 0.085f), Quaternion.Euler(0, 180, 0), "Ethics", "Ethics\n=\nthe science\nof morals", new Color(0.7f, 0.2f, 0.2f), 2, -0.8f);
        Prim(PrimitiveType.Cube, "Door", room, new Vector3(RoomHalfX - 0.09f, 1.05f, RoomBackZ + 1.3f), new Vector3(0.05f, 2.1f, 1.0f), Mat("DoorWood", new Color(0.3f, 0.2f, 0.13f)));
        Prim(PrimitiveType.Sphere, "Knob", room, new Vector3(RoomHalfX - 0.13f, 1.0f, RoomBackZ + 1.7f), Vector3.one * 0.07f, metal);

        // outside the windows: the school playground, enclosed by a brick wall
        Playground(room);

        Chalkboard(room);

        // you start in the aisle in the middle of the class, close enough to read the board
        Transform player = Rig(new Vector3(-1.35f, 0, 1.0f), "Selection", "Class\nroom");
        EditorSceneManager.SaveScene(scene, SelectionPath);
    }

    static void Desk(Transform room, Vector3 pos, Material wood, Material metal, bool chairOnly = false)
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(FurnitureKit + "desk.fbx") != null)
        {
            if (!chairOnly) Furniture("desk", room, pos, 0f);
            foreach (float cx in chairOnly ? new[] { 0f } : new[] { -0.36f, 0.36f })
                Furniture("chair", room, pos + new Vector3(cx, 0, chairOnly ? 0f : -0.6f), chairOnly ? 0f : 180f);
            return;
        }
        Transform d = new GameObject(chairOnly ? "Chair" : "Desk").transform;
        d.SetParent(room, false);
        d.localPosition = pos;
        if (!chairOnly)
        {
            Prim(PrimitiveType.Cube, "Top", d, new Vector3(0, 0.74f, 0), new Vector3(1.3f, 0.04f, 0.6f), wood);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Prim(PrimitiveType.Cube, "Leg", d, new Vector3(sx * 0.6f, 0.36f, sz * 0.26f), new Vector3(0.04f, 0.72f, 0.04f), metal);
        }
        // two chairs behind the desk (one for the teacher)
        foreach (float cx in chairOnly ? new[] { 0f } : new[] { -0.33f, 0.33f })
        {
            Vector3 c = new Vector3(cx, 0, chairOnly ? 0f : -0.55f);
            Prim(PrimitiveType.Cube, "Seat", d, c + new Vector3(0, 0.45f, 0), new Vector3(0.42f, 0.04f, 0.4f), wood);
            Prim(PrimitiveType.Cube, "Back", d, c + new Vector3(0, 0.72f, chairOnly ? 0.2f : -0.2f), new Vector3(0.42f, 0.3f, 0.03f), wood);
            foreach (int sx in new[] { -1, 1 })
                foreach (int sz in new[] { -1, 1 })
                    Prim(PrimitiveType.Cube, "ChairLeg", d, c + new Vector3(sx * 0.18f, 0.22f, sz * 0.17f), new Vector3(0.03f, 0.45f, 0.03f), metal);
        }
    }

    /// The chalkboard with the game selection written on it in chalk.
    static void Chalkboard(Transform room)
    {
        Transform board = new GameObject("Chalkboard").transform;
        board.SetParent(room, false);
        board.localPosition = new Vector3(0, 0, RoomFrontZ - 0.09f);
        board.localRotation = Quaternion.identity;   // text faces -Z, towards the class
        Texture2D boardTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Chalkboard.jpg");
        Material green = Mat("ChalkboardGreen", boardTex ? new Color(1.05f, 1.1f, 1.05f) : new Color(0.16f, 0.27f, 0.21f));
        green.mainTexture = boardTex;
        green.SetFloat("_Glossiness", 0.08f);
        Material woodFrame = Mat("ChalkboardFrame", new Color(0.45f, 0.3f, 0.18f));
        const float bw = 6.2f, bottom = 0.82f, top = 3.22f, bcy = (bottom + top) / 2f;
        Prim(PrimitiveType.Cube, "Frame", board, new Vector3(0, bcy, 0.02f), new Vector3(bw + 0.16f, top - bottom + 0.16f, 0.04f), woodFrame);
        Prim(PrimitiveType.Cube, "Board", board, new Vector3(0, bcy, -0.005f), new Vector3(bw, top - bottom, 0.02f), green, true);
        Prim(PrimitiveType.Cube, "Tray", board, new Vector3(0, bottom - 0.06f, -0.06f), new Vector3(bw, 0.03f, 0.12f), woodFrame);
        Material chalkStick = Mat("ChalkStick", new Color(0.97f, 0.97f, 0.95f));
        Prim(PrimitiveType.Cube, "Chalk", board, new Vector3(1.6f, bottom - 0.03f, -0.07f), new Vector3(0.09f, 0.018f, 0.018f), chalkStick, rot: Quaternion.Euler(0, 20, 0));
        Prim(PrimitiveType.Cube, "Chalk", board, new Vector3(1.75f, bottom - 0.03f, -0.05f), new Vector3(0.06f, 0.018f, 0.018f), chalkStick, rot: Quaternion.Euler(0, -10, 0));
        Prim(PrimitiveType.Cube, "Sponge", board, new Vector3(-2.2f, bottom - 0.02f, -0.07f), new Vector3(0.18f, 0.05f, 0.07f), Mat("Sponge", new Color(0.85f, 0.75f, 0.3f)));

        TMP_FontAsset chalk = ChalkFont();
        TextMeshPro Chalk(string name, Vector3 pos, Vector2 size, string text, float maxSize)
        {
            TextMeshPro t = Text(name, board, pos, size, text, ChalkColor, maxSize);
            if (chalk) t.font = chalk; else t.fontStyle = FontStyles.Italic;
            return t;
        }
        Chalk("Title", new Vector3(0, top - 0.25f, -0.02f), new Vector2(4.5f, 0.38f), "Choose an experiment", 3f);
        Chalk("Date", new Vector3(-2.45f, top - 0.22f, -0.02f), new Vector2(1.2f, 0.25f), "Ethics in VR", 1.4f).alignment = TextAlignmentOptions.Left;
        Material chalkLine = Mat("ChalkLine", ChalkColor, "Sprites/Default");
        Prim(PrimitiveType.Cube, "Underline", board, new Vector3(0, top - 0.45f, -0.018f), new Vector3(3.2f, 0.018f, 0.002f), chalkLine, rot: Quaternion.Euler(0, 0, 0.6f));

        string[] titles = { "Trolley\nProblem", "Fishing\nLake", "Hospital", "coming\nsoon", "coming\nsoon", "coming\nsoon", "coming\nsoon", "coming\nsoon", "coming\nsoon" };
        string[] scenes = { "TrainStation", "Fishing_Lake", HospitalScene, null, null, null, null, null, null };
        var colliders = new List<Collider>();
        const float size = 0.56f, spacing = 0.64f, gy = 1.7f;
        for (int i = 0; i < 9; i++)
        {
            int r = i / 3, c = i % 3;
            Vector3 pos = new Vector3((c - 1) * spacing * 1.35f, gy + (1 - r) * spacing, -0.02f);
            bool open = scenes[i] != null;
            Transform tile = new GameObject("Tile " + (i + 1)).transform;
            tile.SetParent(board, false);
            tile.localPosition = pos;
            // the tile is just a chalk rectangle on the board; it lights up a little when you look at it
            GameObject face = Prim(PrimitiveType.Cube, "Face", tile, new Vector3(0, 0, 0.004f), new Vector3(size * 1.35f, size, 0.004f), green);
            Color line = open ? ChalkColor : new Color(ChalkColor.r, ChalkColor.g, ChalkColor.b, 0.4f);
            Material lm = open ? chalkLine : Mat("ChalkLineFaint", line, "Sprites/Default");
            float hw = size * 1.35f / 2f, hh = size / 2f;
            Prim(PrimitiveType.Cube, "Top", tile, new Vector3(0, hh, 0), new Vector3(hw * 2f, 0.016f, 0.002f), lm, rot: Quaternion.Euler(0, 0, -0.8f));
            Prim(PrimitiveType.Cube, "Bottom", tile, new Vector3(0, -hh, 0), new Vector3(hw * 2f + 0.02f, 0.016f, 0.002f), lm, rot: Quaternion.Euler(0, 0, 0.6f));
            Prim(PrimitiveType.Cube, "Left", tile, new Vector3(-hw, 0, 0), new Vector3(0.016f, hh * 2f + 0.02f, 0.002f), lm, rot: Quaternion.Euler(0, 0, 0.9f));
            Prim(PrimitiveType.Cube, "Right", tile, new Vector3(hw, 0, 0), new Vector3(0.016f, hh * 2f, 0.002f), lm, rot: Quaternion.Euler(0, 0, -0.5f));
            TextMeshPro label = Chalk("Label", pos + new Vector3(0, 0, -0.006f), new Vector2(size * 1.25f, size * 0.85f), titles[i], 1.6f);
            label.transform.SetParent(tile, true);
            if (!open) { label.color = line; continue; }
            BoxCollider bc = tile.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(size * 1.35f, size, 0.05f);
            colliders.Add(bc);
            MenuTile mt = tile.gameObject.AddComponent<MenuTile>();
            mt.targetScene = scenes[i];
            mt.face = face.GetComponent<Renderer>();
            mt.normalColor = green.color;
            mt.hoverColor = boardTex ? new Color(1.6f, 1.75f, 1.6f) : new Color(0.27f, 0.42f, 0.33f);   // the board brightens where you look
            mt.hoverScale = 1.05f;
            mt.interactModeOverride = InteractMode.Press;
        }
        TextMeshPro hint = Chalk("ComeCloser", new Vector3(-2.25f, 1.75f, -0.02f), new Vector2(1.5f, 1.0f),
            "Come to the front!\n\n<size=80%>Look at the floor and tilt your head to the right to walk.</size>", 1.6f);
        ProximityColliders prox = board.gameObject.AddComponent<ProximityColliders>();
        prox.colliders = colliders.ToArray();
        prox.farHint = hint.gameObject;
    }
}
