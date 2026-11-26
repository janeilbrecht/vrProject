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

    /// One classroom per game (the two games are built as separate apps); the game is chosen on the chalkboard.
    static void BuildClassroom(string classroom)
    {
        currentClassroom = classroom;
        bool fishing2 = classroom == Fishing2Classroom;
        bool fishing = classroom == FishingClassroom || fishing2;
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
        GameObject floorGo = Prim(PrimitiveType.Cube, "Floor", room, new Vector3(0, -0.05f, cz), new Vector3(w, 0.1f, d), floorMat);
        Walkable(floorGo);
        // you can't teleport right up to a wall (your head would be in it and you would look outside)
        TeleportArea area = floorGo.AddComponent<TeleportArea>();
        area.min = new Vector2(-RoomHalfX + 0.75f, RoomBackZ + 0.75f);
        area.max = new Vector2(RoomHalfX - 0.75f, RoomFrontZ - 1.0f);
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
        Poster(room, new Vector3(RoomHalfX - 0.085f, 1.75f, 3.2f), Quaternion.Euler(0, 90, 0), "Think", "THINK\nbefore you\nACT", new Color(0.85f, 0.55f, 0.1f), 0, -1.5f,
               "Ajattele", "AJATTELE\nennen kuin\nTOIMIT");
        Poster(room, new Vector3(RoomHalfX - 0.085f, 1.75f, -2.4f), Quaternion.Euler(0, 90, 0), "Choices", "Every choice\nhas a\nconsequence", new Color(0.15f, 0.45f, 0.65f), 1, 1.2f,
               "Valinnat", "Jokaisella\nvalinnalla on\nseurauksensa");
        Poster(room, new Vector3(-1.5f, 1.75f, RoomBackZ + 0.085f), Quaternion.Euler(0, 180, 0), "Ethics", "Ethics\n=\nthe science\nof morals", new Color(0.7f, 0.2f, 0.2f), 2, -0.8f,
               "Etiikka", "Etiikka\n=\nmoraalin\ntutkimus");
        Prim(PrimitiveType.Cube, "Door", room, new Vector3(RoomHalfX - 0.09f, 1.05f, RoomBackZ + 1.3f), new Vector3(0.05f, 2.1f, 1.0f), Mat("DoorWood", new Color(0.3f, 0.2f, 0.13f)));
        Prim(PrimitiveType.Sphere, "Knob", room, new Vector3(RoomHalfX - 0.13f, 1.0f, RoomBackZ + 1.7f), Vector3.one * 0.07f, metal);

        // outside the windows: the school playground, enclosed by a brick wall
        Playground(room);

        Chalkboard(room, fishing, fishing2);

        // you start in the aisle in the middle of the class, close enough to read the board
        Transform player = Rig(new Vector3(-1.35f, 0, 1.0f), classroom, "Class\nroom");
        EditorSceneManager.SaveScene(scene, ClassroomPath(classroom));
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

    /// The chalkboard: title, what the game is about and how to move, the start tile(s) and the language switch (top right).
    static void Chalkboard(Transform room, bool fishing, bool fishing2 = false)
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
        TextMeshPro Chalk(string name, Transform parent, Vector3 pos, Vector2 size, string fi, string en, float maxSize)
        {
            TextMeshPro t = LText(name, parent, pos, size, fi, en, ChalkColor, maxSize);
            if (chalk) t.font = chalk; else t.fontStyle = FontStyles.Italic;
            return t;
        }
        Material chalkLine = Mat("ChalkLine", ChalkColor, "Sprites/Default");
        Material faintLine = Mat("ChalkLineFaint", new Color(ChalkColor.r, ChalkColor.g, ChalkColor.b, 0.35f), "Sprites/Default");

        // chalk rectangle (the "tiles" are drawn in chalk, as on the level select)
        Transform Outline(Transform parent, string name, Vector3 pos, float w, float h, Material m)
        {
            Transform o = new GameObject(name).transform;
            o.SetParent(parent, false);
            o.localPosition = pos;
            Prim(PrimitiveType.Cube, "Top", o, new Vector3(0, h / 2f, 0), new Vector3(w, 0.016f, 0.002f), m, rot: Quaternion.Euler(0, 0, -0.8f));
            Prim(PrimitiveType.Cube, "Bottom", o, new Vector3(0, -h / 2f, 0), new Vector3(w + 0.02f, 0.016f, 0.002f), m, rot: Quaternion.Euler(0, 0, 0.6f));
            Prim(PrimitiveType.Cube, "Left", o, new Vector3(-w / 2f, 0, 0), new Vector3(0.016f, h + 0.02f, 0.002f), m, rot: Quaternion.Euler(0, 0, 0.9f));
            Prim(PrimitiveType.Cube, "Right", o, new Vector3(w / 2f, 0, 0), new Vector3(0.016f, h, 0.002f), m, rot: Quaternion.Euler(0, 0, -0.5f));
            return o;
        }

        // title and corner note
        if (fishing2) Chalk("Title", board, new Vector3(0, top - 0.27f, -0.02f), new Vector2(2.6f, 0.4f), "Kalastus", "Kalastus", 3f);
        else if (fishing) Chalk("Title", board, new Vector3(0, top - 0.27f, -0.02f), new Vector2(2.6f, 0.4f), "Kalastuspeli", "The Fishing Game", 3f);
        else Chalk("Title", board, new Vector3(0, top - 0.27f, -0.02f), new Vector2(2.6f, 0.4f), "Raitiovaunuongelma", "The Trolley Problem", 3f);
        Prim(PrimitiveType.Cube, "Underline", board, new Vector3(0, top - 0.5f, -0.018f), new Vector3(2.6f, 0.018f, 0.002f), chalkLine, rot: Quaternion.Euler(0, 0, 0.6f));
        Chalk("Corner", board, new Vector3(-2.5f, top - 0.2f, -0.02f), new Vector2(1.0f, 0.22f), "Etiikkaa VR:ssä", "Ethics in VR", 1.3f).alignment = TextAlignmentOptions.Left;
        // credits: who made it
        Chalk("Credits", board, new Vector3(-2.45f, top - 0.44f, -0.02f), new Vector2(1.1f, 0.24f),
            "tekijät: Maximilian Nemerth\nja Jan Eilbrecht", "by Maximilian Nemerth\nand Jan Eilbrecht", 0.9f).alignment = TextAlignmentOptions.TopLeft;
        // Frugal VR @ Oulu logo, pinned to the board next to the title
        Texture2D logoTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/FrugalVR_Logo.png");
        if (logoTex)
        {
            Material logoMat = Mat("FrugalVRLogo", Color.white, "Unlit/Texture");
            logoMat.mainTexture = logoTex;
            Prim(PrimitiveType.Quad, "FrugalVRLogo", board, new Vector3(-1.62f, top - 0.29f, -0.022f), new Vector3(0.44f, 0.44f, 1f), logoMat);
            Prim(PrimitiveType.Cube, "LogoPin", board, new Vector3(-1.62f, top - 0.1f, -0.03f), new Vector3(0.03f, 0.03f, 0.02f), Mat("LogoPin", new Color(0.8f, 0.15f, 0.12f)));
        }

        // what it is about + how to move
        string how = "\n\n<size=80%>Liikkuminen: katso lattiaan ja kallista päätä oikealle.\nValinta: katso kohdetta ja napauta.</size>";
        string howEn = "\n\n<size=80%>To walk: look at the floor and tilt your head to the right.\nTo choose: look at something and tap.</size>";
        TextMeshPro text = fishing2
            ? Chalk("Explanation", board, new Vector3(-1.05f, 1.83f, -0.02f), new Vector2(3.6f, 1.55f),
                "Istut veneessä ja kalastat. Valitse ensin pelitila ja sitten paikka:\n<b>Eettinen tila:</b> jaat kalat kolmen muun kalastajan kanssa. Kalat voivat loppua – kuinka monta otat?\n<b>Vapaa tila:</b> kalasta rauhassa niin paljon kuin haluat.\n" +
                "<size=85%>Kalastus: katso pyörteeseen ja pidä nappia (pidempään = kauemmas). Kun kala tarttuu, pidä se keskellä kallistamalla päätä vastakkaiseen suuntaan.</size>" + how,
                "You sit in a boat and go fishing. First choose a mode, then a place:\n<b>Ethical mode:</b> you share the fish with three other fishers. The fish can run out – how many will you take?\n<b>Free mode:</b> just fish in peace, as much as you like.\n" +
                "<size=85%>Fishing: look at a swirl and hold the button (longer = further). When a fish bites, keep it in the middle by tilting your head the other way.</size>" + howEn, 1.2f)
            : fishing
            ? Chalk("Explanation", board, new Vector3(-1.05f, 1.83f, -0.02f), new Vector2(3.6f, 1.55f),
                "Istut veneessä järvellä ja kalastat. Valitse pelitila:\n<b>Eettinen tila:</b> jaat järven kolmen muun kalastajan kanssa. Kalat voivat loppua – kuinka monta otat?\n<b>Vapaa tila:</b> kalasta rauhassa niin paljon kuin haluat." + how,
                "You sit in a boat on a lake and go fishing. Choose a mode:\n<b>Ethical mode:</b> you share the lake with three other fishers. The fish can run out – how many will you take?\n<b>Free mode:</b> just fish in peace, as much as you like." + howEn, 1.2f)
            : Chalk("Explanation", board, new Vector3(-1.05f, 1.83f, -0.02f), new Vector2(3.6f, 1.55f),
                "Junan jarrut pettävät, ja se on törmäämässä ihmisiin. Voit kääntää vaihteen – mutta silloin juna osuu johonkin toiseen. Mitä teet?\nNeljässä tasossa olet yhä lähempänä tapahtumia." + how,
                "A train's brakes have failed and it is heading for people. You can switch the track – but then the train hits someone else. What do you do?\nIn four levels you get closer and closer to what happens." + howEn, 1.2f);
        text.alignment = TextAlignmentOptions.TopLeft;

        // start tile(s) on the right
        var colliders = new List<Collider>();
        MenuTile StartTile(string name, Vector3 pos, float w, float h, string fi, string en, string scene, int mode)
        {
            Transform tile = new GameObject(name).transform;
            tile.SetParent(board, false);
            tile.localPosition = pos;
            GameObject face = Prim(PrimitiveType.Cube, "Face", tile, new Vector3(0, 0, 0.004f), new Vector3(w, h, 0.004f), green);
            Outline(tile, "Outline", Vector3.zero, w, h, chalkLine);
            TextMeshPro label = Chalk("Label", tile, new Vector3(0, 0, -0.006f), new Vector2(w * 0.9f, h * 0.85f), fi, en, 1.5f);
            BoxCollider bc = tile.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(w, h, 0.05f);
            colliders.Add(bc);
            MenuTile mt = tile.gameObject.AddComponent<MenuTile>();
            mt.targetScene = scene;
            mt.fishingMode = mode;
            mt.face = face.GetComponent<Renderer>();
            mt.normalColor = green.color;
            mt.hoverColor = boardTex ? new Color(1.6f, 1.75f, 1.6f) : new Color(0.27f, 0.42f, 0.33f);   // the board brightens where you look
            mt.hoverScale = 1.05f;
            mt.interactModeOverride = InteractMode.Press;
            return mt;
        }
        if (fishing2)
        {
            // mode: two small toggles (outlined = chosen), then the three places (each starts the game)
            Chalk("ModeLabel", board, new Vector3(1.95f, 2.72f, -0.02f), new Vector2(2.0f, 0.18f), "1. Pelitila", "1. Mode", 0.9f);
            foreach (bool free in new[] { false, true })
            {
                Transform t = new GameObject(free ? "Mode free" : "Mode ethical").transform;
                t.SetParent(board, false);
                t.localPosition = new Vector3(free ? 2.5f : 1.4f, 2.42f, -0.02f);
                GameObject face = Prim(PrimitiveType.Cube, "Face", t, new Vector3(0, 0, 0.004f), new Vector3(1.0f, 0.34f, 0.004f), green);
                Outline(t, "Faint", Vector3.zero, 1.0f, 0.34f, faintLine);
                GameObject mark = Outline(t, "Selected", Vector3.zero, 1.03f, 0.37f, chalkLine).gameObject;
                Chalk("Label", t, new Vector3(0, 0, -0.006f), new Vector2(0.92f, 0.3f), free ? "Vapaa tila" : "Eettinen tila", free ? "Free mode" : "Ethical mode", 1.2f);
                BoxCollider bc = t.gameObject.AddComponent<BoxCollider>();
                bc.size = new Vector3(1.0f, 0.34f, 0.05f);
                colliders.Add(bc);
                FishingModeSwitch ms = t.gameObject.AddComponent<FishingModeSwitch>();
                ms.free = free;
                ms.face = face.GetComponent<Renderer>();
                ms.selectedMark = mark;
                ms.normalColor = green.color;
                ms.hoverColor = boardTex ? new Color(1.6f, 1.75f, 1.6f) : new Color(0.27f, 0.42f, 0.33f);
                ms.interactModeOverride = InteractMode.Press;
            }
            Chalk("PlaceLabel", board, new Vector3(1.95f, 2.08f, -0.02f), new Vector2(2.0f, 0.18f), "2. Paikka", "2. Place", 0.9f);
            string[] fi = { "Järvi\n<size=55%>tasainen, kalat lisääntyvät kohtalaisesti</size>",
                            "Meri\n<size=55%>isot, vahvat kalat, jotka lisääntyvät hitaasti – orkoja ja hylkeitä</size>",
                            "Joki\n<size=55%>virta vetää kalaa sivulle, mutta kalat lisääntyvät nopeasti</size>" };
            string[] en = { "Lake\n<size=55%>calm, the fish breed at a medium rate</size>",
                            "Sea\n<size=55%>big, strong fish that breed slowly – orcas and seals</size>",
                            "River\n<size=55%>the current pulls the fish sideways, but fish breed fast</size>" };
            for (int i = 0; i < 3; i++)
            {
                MenuTile mt = StartTile(en[i].Substring(0, en[i].IndexOf('\n')), new Vector3(1.22f + i * 0.73f, 1.55f, -0.02f), 0.68f, 0.82f, fi[i], en[i], Fishing2Scenes[i], -1);
                mt.GetComponentInChildren<TextMeshPro>().fontSizeMax = 1.1f;
            }
        }
        else if (fishing)
        {
            StartTile("Ethical mode", new Vector3(1.95f, 2.0f, -0.02f), 1.7f, 0.62f,
                "Eettinen tila\n<size=60%>Jaa järvi muiden kanssa</size>", "Ethical mode\n<size=60%>Share the lake with others</size>", FishingScene, 0);
            StartTile("Free mode", new Vector3(1.95f, 1.2f, -0.02f), 1.7f, 0.62f,
                "Vapaa tila\n<size=60%>Kalasta vapaasti</size>", "Free mode\n<size=60%>Just go fishing</size>", FishingScene, 1);
        }
        else StartTile("Start", new Vector3(1.95f, 1.6f, -0.02f), 1.7f, 0.7f, "Raiteille!", "To the train tracks!", "TrainStation", -1);

        // "come closer" note: under the start tile, or above the two mode tiles in the fishing classroom
        TextMeshPro hint = Chalk("ComeCloser", board, new Vector3(1.95f, fishing2 ? 1.02f : fishing ? 2.5f : 0.98f, -0.02f), new Vector2(1.8f, 0.2f), "Tule lähemmäs valitaksesi", "Come closer to choose", 0.9f);
        Debug.Log("[Ethics] Classroom built: " + (fishing ? "fishing" : "trolley"));
        ProximityColliders prox = board.gameObject.AddComponent<ProximityColliders>();
        prox.colliders = colliders.ToArray();
        prox.farHint = hint.gameObject;

        // language switch in the top right corner: Suomi | English (the chosen one is outlined)
        foreach (bool en in new[] { false, true })
        {
            Transform t = new GameObject(en ? "Lang English" : "Lang Suomi").transform;
            t.SetParent(board, false);
            t.localPosition = new Vector3(en ? 2.6f : 1.92f, top - 0.24f, -0.02f);
            GameObject face = Prim(PrimitiveType.Cube, "Face", t, new Vector3(0, 0, 0.004f), new Vector3(0.6f, 0.28f, 0.004f), green);
            Outline(t, "Faint", Vector3.zero, 0.6f, 0.28f, faintLine);
            GameObject mark = Outline(t, "Selected", Vector3.zero, 0.62f, 0.3f, chalkLine).gameObject;
            TextMeshPro l = Text("Label", t, new Vector3(0, 0, -0.006f), new Vector2(0.55f, 0.24f), en ? "English" : "Suomi", ChalkColor, 1.1f);
            if (chalk) l.font = chalk;
            BoxCollider bc = t.gameObject.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.6f, 0.28f, 0.05f);
            LanguageSwitch ls = t.gameObject.AddComponent<LanguageSwitch>();
            ls.english = en;
            ls.face = face.GetComponent<Renderer>();
            ls.selectedMark = mark;
            ls.normalColor = green.color;
            ls.hoverColor = boardTex ? new Color(1.6f, 1.75f, 1.6f) : new Color(0.27f, 0.42f, 0.33f);
            ls.interactModeOverride = InteractMode.Press;
        }
    }
}
