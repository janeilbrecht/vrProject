using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Outside the classroom windows: a school playground (swings, slide tower, climbing frame, sandpit, seesaw,
/// benches, trees) enclosed by a brick wall, so nothing beyond it is visible. Plus the realistic paper posters.
/// </summary>
public static partial class EthicsSceneBuilder
{
    /// Standard material with a texture from Assets/Ethics/Textures (and its _N normal map if present).
    static Material TexMat(string name, string tex, Vector2 tiling, Color tint, float gloss = 0.1f)
    {
        Material m = Mat(name, tint);
        Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + tex + ".jpg");
        m.mainTexture = t;
        m.mainTextureScale = tiling;
        string np = Root + "/Textures/" + tex + "_N.jpg";
        if (AssetImporter.GetAtPath(np) is TextureImporter ti)
        {
            if (ti.textureType != TextureImporterType.NormalMap || ti.maxTextureSize > 1024)
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(np));
            m.SetFloat("_BumpScale", 0.8f);
            m.EnableKeyword("_NORMALMAP");
        }
        m.SetFloat("_Glossiness", gloss);
        return m;
    }

    static void Bar(Transform p, Vector3 a, Vector3 b, float thick, Material m)
    {
        Vector3 d = b - a;
        Prim(PrimitiveType.Cylinder, "Bar", p, (a + b) / 2f, new Vector3(thick, d.magnitude / 2f, thick), m,
             rot: Quaternion.FromToRotation(Vector3.up, d.normalized));
    }

    static void Playground(Transform room)
    {
        Transform yard = new GameObject("Playground").transform;
        var rng = new System.Random(11);
        float R() => (float)rng.NextDouble();

        // the yard: grass, a paved strip along the school, gravel paths
        const float x0 = -40f, x1 = 10f, z0 = -28f, z1 = 28f;
        float gw = x1 - x0, gd = z1 - z0;
        Prim(PrimitiveType.Plane, "Grass", yard, new Vector3((x0 + x1) / 2f, -0.03f, 0), new Vector3(gw / 10f, 1, gd / 10f),
             TexMat("YardGrass", "Grass005", new Vector2(gw / 2.5f, gd / 2.5f), new Color(0.82f, 0.9f, 0.8f), 0.05f));
        Material paving = Mat("YardPaving", new Color(0.55f, 0.54f, 0.52f));
        Prim(PrimitiveType.Cube, "Paving", yard, new Vector3(-8f, -0.02f, 0), new Vector3(6f, 0.02f, 20f), paving);
        Material paint = Mat("YardPaint", new Color(0.95f, 0.95f, 0.9f));
        // hopscotch on the paving
        for (int i = 0; i < 6; i++)
        {
            bool pair = i == 2 || i == 4;
            for (int k = 0; k < (pair ? 2 : 1); k++)
            {
                float cx = -7.5f + (pair ? (k - 0.5f) * 0.6f : 0f), cz = -6f + i * 0.6f;
                foreach (var s in new[] { new Vector4(0, 0.28f, 0.58f, 0.03f), new Vector4(0, -0.28f, 0.58f, 0.03f), new Vector4(0.28f, 0, 0.03f, 0.58f), new Vector4(-0.28f, 0, 0.03f, 0.58f) })
                    Prim(PrimitiveType.Cube, "Hop", yard, new Vector3(cx + s.x, -0.005f, cz + s.y), new Vector3(s.z, 0.005f, s.w), paint);
            }
        }
        Material gravel = TexMat("YardGravel", "Ground079S", new Vector2(2f, 10f), new Color(0.95f, 0.92f, 0.88f));
        Prim(PrimitiveType.Cube, "Path", yard, new Vector3(-23f, -0.025f, 0), new Vector3(30f, 0.02f, 2.2f), TexMat("YardPath", "Ground079S", new Vector2(14f, 1f), new Color(0.95f, 0.92f, 0.88f)));

        // the brick wall all around, with pillars and a coping
        Material bricks = TexMat("YardBricks", "Bricks104", new Vector2(2.15f, 1.75f), Color.white, 0.05f);
        Material pillarBricks = TexMat("YardBricksPillar", "Bricks104", new Vector2(0.25f, 2f), Color.white, 0.05f);
        Material coping = Mat("WallCoping", new Color(0.62f, 0.6f, 0.57f));
        const float wallH = 2.6f, seg = 6f;
        void WallRun(Vector3 a, Vector3 b)
        {
            Vector3 dir = (b - a).normalized;
            float len = (b - a).magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / seg));
            float step = len / n;
            Quaternion rot = Quaternion.LookRotation(Vector3.Cross(dir, Vector3.up));
            for (int i = 0; i < n; i++)
            {
                Vector3 c = a + dir * (step * (i + 0.5f));
                Prim(PrimitiveType.Cube, "Wall", yard, c + Vector3.up * wallH / 2f, new Vector3(step, wallH, 0.3f), bricks, rot: rot);
                Prim(PrimitiveType.Cube, "Coping", yard, c + Vector3.up * (wallH + 0.04f), new Vector3(step, 0.08f, 0.38f), coping, rot: rot);
            }
            for (int i = 0; i <= n; i++)
            {
                Vector3 c = a + dir * (step * i);
                Prim(PrimitiveType.Cube, "Pillar", yard, c + Vector3.up * (wallH + 0.25f) / 2f, new Vector3(0.5f, wallH + 0.25f, 0.5f), pillarBricks, rot: rot);
                Prim(PrimitiveType.Cube, "PillarCap", yard, c + Vector3.up * (wallH + 0.29f), new Vector3(0.6f, 0.08f, 0.6f), coping, rot: rot);
            }
        }
        float wx0 = x0 + 2f, wz0 = z0 + 2f, wz1 = z1 - 2f;
        WallRun(new Vector3(wx0, 0, wz0), new Vector3(wx0, 0, wz1));
        WallRun(new Vector3(wx0, 0, wz1), new Vector3(x1 - 2f, 0, wz1));
        WallRun(new Vector3(x1 - 2f, 0, wz0), new Vector3(wx0, 0, wz0));
        // a closed metal gate in the far wall
        Material gateMat = Mat("GateMetal", new Color(0.12f, 0.2f, 0.15f));
        for (float gz = -1.5f; gz <= 1.51f; gz += 0.15f)
            Prim(PrimitiveType.Cube, "GateBar", yard, new Vector3(wx0 + 0.05f, 1.05f, gz), new Vector3(0.04f, 2.1f, 0.04f), gateMat);
        foreach (float gy in new[] { 0.2f, 1.9f })
            Prim(PrimitiveType.Cube, "GateRail", yard, new Vector3(wx0 + 0.05f, gy, 0), new Vector3(0.06f, 0.08f, 3.1f), gateMat);
        Prim(PrimitiveType.Cube, "GateGap", yard, new Vector3(wx0 - 0.3f, 1.2f, 0), new Vector3(0.2f, 2.4f, 3.2f), Mat("GateShadow", new Color(0.2f, 0.22f, 0.2f)));

        // painted playground metal
        Material red = Mat("PlayRed", new Color(0.8f, 0.15f, 0.12f));
        Material blue = Mat("PlayBlue", new Color(0.15f, 0.35f, 0.75f));
        Material yellow = Mat("PlayYellow", new Color(0.95f, 0.75f, 0.12f));
        Material green = Mat("PlayGreen", new Color(0.2f, 0.55f, 0.3f));
        Material steel = Mat("PlaySteel", new Color(0.7f, 0.72f, 0.75f)); steel.SetFloat("_Metallic", 0.6f); steel.SetFloat("_Glossiness", 0.6f);
        Material wood = Mat("PlayWood", new Color(0.55f, 0.38f, 0.22f));
        Material rubber = Mat("PlayRubber", new Color(0.12f, 0.12f, 0.12f));

        // swing set (long side towards the classroom windows)
        Transform sw = new GameObject("Swings").transform; sw.SetParent(yard, false); sw.localPosition = new Vector3(-16f, 0, -8f);
        const float sh = 2.4f, sl = 1.9f;
        foreach (int s in new[] { -1, 1 })
        {
            Bar(sw, new Vector3(-0.9f, 0, s * sl), new Vector3(0, sh, s * sl), 0.09f, red);
            Bar(sw, new Vector3(0.9f, 0, s * sl), new Vector3(0, sh, s * sl), 0.09f, red);
        }
        Bar(sw, new Vector3(0, sh, -sl - 0.1f), new Vector3(0, sh, sl + 0.1f), 0.11f, blue);
        foreach (float z in new[] { -0.8f, 0.8f })
        {
            float tilt = z < 0 ? 6f : -3f;
            Transform swing = new GameObject("Swing").transform; swing.SetParent(sw, false);
            swing.localPosition = new Vector3(0, sh, z); swing.localRotation = Quaternion.Euler(0, 0, tilt);
            foreach (float cz in new[] { -0.22f, 0.22f })
                Bar(swing, new Vector3(0, 0, cz), new Vector3(0, -1.95f, cz), 0.015f, steel);
            Prim(PrimitiveType.Cube, "Seat", swing, new Vector3(0, -1.97f, 0), new Vector3(0.22f, 0.04f, 0.5f), rubber);
        }
        Prim(PrimitiveType.Cube, "WoodChips", sw, new Vector3(0, -0.01f, 0), new Vector3(4f, 0.02f, 5f), TexMat("WoodChips", "Ground079S", new Vector2(2f, 2.5f), new Color(0.8f, 0.6f, 0.45f)));

        // slide tower: platform with roof, ladder, slide
        Transform tw = new GameObject("SlideTower").transform; tw.SetParent(yard, false); tw.localPosition = new Vector3(-21f, 0, 5f); tw.localRotation = Quaternion.Euler(0, 20, 0);
        const float ph = 1.5f, pw = 1.3f;
        foreach (int sx in new[] { -1, 1 })
            foreach (int sz in new[] { -1, 1 })
                Prim(PrimitiveType.Cube, "Post", tw, new Vector3(sx * pw / 2f, 1.5f, sz * pw / 2f), new Vector3(0.1f, 3f, 0.1f), wood);
        Prim(PrimitiveType.Cube, "Platform", tw, new Vector3(0, ph, 0), new Vector3(pw + 0.1f, 0.06f, pw + 0.1f), wood);
        Prim(PrimitiveType.Cube, "Rail", tw, new Vector3(0, ph + 0.5f, pw / 2f), new Vector3(pw, 0.06f, 0.05f), green);
        Prim(PrimitiveType.Cube, "Rail", tw, new Vector3(pw / 2f, ph + 0.5f, 0), new Vector3(0.05f, 0.06f, pw), green);
        Prim(PrimitiveType.Cube, "Panel", tw, new Vector3(0, ph + 0.3f, pw / 2f), new Vector3(pw, 0.4f, 0.03f), yellow);
        Transform roof = new GameObject("Roof").transform; roof.SetParent(tw, false); roof.localPosition = new Vector3(0, 3.05f, 0);
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "RoofHalf", roof, new Vector3(s * 0.38f, 0.2f, 0), new Vector3(0.9f, 0.05f, pw + 0.3f), red, rot: Quaternion.Euler(0, 0, -s * 30f));
        // ladder at -x
        for (int i = 0; i < 5; i++)
            Prim(PrimitiveType.Cylinder, "Rung", tw, new Vector3(-pw / 2f - 0.05f - (ph - i * 0.3f) * 0.25f, 0.25f + i * 0.3f, 0), new Vector3(0.04f, 0.3f, 0.04f), steel, rot: Quaternion.Euler(90, 0, 0));
        foreach (int s in new[] { -1, 1 })
            Bar(tw, new Vector3(-pw / 2f - 0.05f - ph * 0.25f - 0.05f, 0, s * 0.3f), new Vector3(-pw / 2f - 0.05f, ph + 0.6f, s * 0.3f), 0.05f, steel);
        // slide at +z
        float slideLen = 3.4f, ang = Mathf.Asin((ph - 0.3f) / slideLen) * Mathf.Rad2Deg;
        Transform slide = new GameObject("Slide").transform; slide.SetParent(tw, false);
        slide.localPosition = new Vector3(0, ph, pw / 2f); slide.localRotation = Quaternion.Euler(ang, 0, 0);
        Prim(PrimitiveType.Cube, "Bed", slide, new Vector3(0, 0, slideLen / 2f), new Vector3(0.55f, 0.03f, slideLen), steel);
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cube, "Side", slide, new Vector3(s * 0.29f, 0.1f, slideLen / 2f), new Vector3(0.04f, 0.22f, slideLen), yellow);
        Prim(PrimitiveType.Cube, "RunOut", tw, new Vector3(0, 0.3f, pw / 2f + Mathf.Cos(ang * Mathf.Deg2Rad) * slideLen + 0.3f), new Vector3(0.55f, 0.03f, 0.6f), steel);
        Prim(PrimitiveType.Cylinder, "RunOutLeg", tw, new Vector3(0, 0.15f, pw / 2f + Mathf.Cos(ang * Mathf.Deg2Rad) * slideLen + 0.5f), new Vector3(0.06f, 0.15f, 0.06f), steel);

        // climbing frame
        Transform cf = new GameObject("ClimbingFrame").transform; cf.SetParent(yard, false); cf.localPosition = new Vector3(-28f, 0, -4f); cf.localRotation = Quaternion.Euler(0, -15, 0);
        const int nx = 4, ny = 4, nz = 3; const float cs = 0.7f;
        for (int iy = 0; iy < ny; iy++)
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    Vector3 p = new Vector3(ix * cs, iy * cs, iz * cs);
                    Material m = iy == ny - 1 ? blue : (iy % 2 == 0 ? yellow : red);
                    if (ix < nx - 1 && (iy > 0)) Bar(cf, p, p + Vector3.right * cs, 0.035f, m);
                    if (iz < nz - 1 && (iy > 0)) Bar(cf, p, p + Vector3.forward * cs, 0.035f, m);
                    if (iy < ny - 1) Bar(cf, p, p + Vector3.up * cs, 0.045f, steel);
                }

        // sandpit with toys
        Transform sp = new GameObject("Sandpit").transform; sp.SetParent(yard, false); sp.localPosition = new Vector3(-13f, 0, 6.5f);
        Prim(PrimitiveType.Cube, "Sand", sp, new Vector3(0, 0.05f, 0), new Vector3(3.6f, 0.1f, 2.8f), TexMat("Sand", "Ground079S", new Vector2(2f, 1.5f), new Color(1.15f, 1.05f, 0.85f)));
        foreach (var e in new[] { new Vector4(0, 1.45f, 3.8f, 0.12f), new Vector4(0, -1.45f, 3.8f, 0.12f), new Vector4(1.85f, 0, 0.12f, 2.8f), new Vector4(-1.85f, 0, 0.12f, 2.8f) })
            Prim(PrimitiveType.Cube, "Border", sp, new Vector3(e.x, 0.13f, e.y), new Vector3(e.z, 0.26f, e.w), wood);
        Prim(PrimitiveType.Cylinder, "Bucket", sp, new Vector3(0.6f, 0.2f, 0.3f), new Vector3(0.2f, 0.1f, 0.2f), red);
        Prim(PrimitiveType.Cube, "Spade", sp, new Vector3(0.2f, 0.12f, -0.4f), new Vector3(0.05f, 0.02f, 0.35f), blue, rot: Quaternion.Euler(0, 35, 10));
        Prim(PrimitiveType.Sphere, "SandCastle", sp, new Vector3(-0.8f, 0.1f, -0.2f), new Vector3(0.4f, 0.25f, 0.4f), Mat("WetSand", new Color(0.65f, 0.55f, 0.38f)));

        // seesaw
        Transform ss = new GameObject("Seesaw").transform; ss.SetParent(yard, false); ss.localPosition = new Vector3(-13f, 0, -2.5f); ss.localRotation = Quaternion.Euler(0, 80, 0);
        Prim(PrimitiveType.Cube, "Pivot", ss, new Vector3(0, 0.25f, 0), new Vector3(0.25f, 0.5f, 0.3f), red);
        Prim(PrimitiveType.Cube, "Plank", ss, new Vector3(0, 0.5f, 0), new Vector3(3.2f, 0.06f, 0.25f), yellow, rot: Quaternion.Euler(0, 0, 9f));
        foreach (int s in new[] { -1, 1 })
            Prim(PrimitiveType.Cylinder, "Handle", ss, new Vector3(s * 1.3f, 0.5f - s * 0.21f + 0.15f, 0), new Vector3(0.04f, 0.15f, 0.04f), steel);

        // a football goal and a basketball hoop at the far end
        Material white = Mat("GoalWhite", new Color(0.95f, 0.95f, 0.95f));
        Transform goal = new GameObject("Goal").transform; goal.SetParent(yard, false); goal.localPosition = new Vector3(-36f, 0, -14f); goal.localRotation = Quaternion.Euler(0, 90, 0);
        foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cylinder, "GoalPost", goal, new Vector3(s * 1.5f, 1f, 0), new Vector3(0.08f, 1f, 0.08f), white);
        Prim(PrimitiveType.Cylinder, "Crossbar", goal, new Vector3(0, 2f, 0), new Vector3(0.08f, 1.5f, 0.08f), white, rot: Quaternion.Euler(0, 0, 90));
        Prim(PrimitiveType.Sphere, "Ball", yard, new Vector3(-31f, 0.11f, -12f), Vector3.one * 0.22f, white);
        Transform hoop = new GameObject("Hoop").transform; hoop.SetParent(yard, false); hoop.localPosition = new Vector3(-37.2f, 0, 12f);
        Prim(PrimitiveType.Cylinder, "Pole", hoop, new Vector3(0, 1.5f, 0), new Vector3(0.12f, 1.5f, 0.12f), steel);
        Prim(PrimitiveType.Cube, "Backboard", hoop, new Vector3(0.5f, 3.0f, 0), new Vector3(0.04f, 0.9f, 1.4f), white);
        Prim(PrimitiveType.Cylinder, "Ring", hoop, new Vector3(0.75f, 2.75f, 0), new Vector3(0.45f, 0.01f, 0.45f), Mat("HoopOrange", new Color(0.95f, 0.45f, 0.1f)));

        // benches along the paving, a bin
        Material benchWood = Mat("BenchWood", new Color(0.5f, 0.33f, 0.2f));
        foreach (float bz in new[] { -9f, 9f })
        {
            Transform b = new GameObject("Bench").transform; b.SetParent(yard, false); b.localPosition = new Vector3(-10.5f, 0, bz); b.localRotation = Quaternion.Euler(0, -90, 0);
            for (int i = 0; i < 3; i++) Prim(PrimitiveType.Cube, "Slat", b, new Vector3(0, 0.45f, -0.15f + i * 0.13f), new Vector3(1.6f, 0.04f, 0.1f), benchWood);
            for (int i = 0; i < 2; i++) Prim(PrimitiveType.Cube, "Back", b, new Vector3(0, 0.65f + i * 0.15f, -0.24f), new Vector3(1.6f, 0.1f, 0.03f), benchWood, rot: Quaternion.Euler(-10, 0, 0));
            foreach (int s in new[] { -1, 1 }) Prim(PrimitiveType.Cube, "Leg", b, new Vector3(s * 0.7f, 0.22f, 0), new Vector3(0.05f, 0.45f, 0.4f), rubber);
        }
        Prim(PrimitiveType.Cylinder, "Bin", yard, new Vector3(-10.5f, 0.4f, -7.5f), new Vector3(0.45f, 0.4f, 0.45f), green);

        // trees and bushes along the wall, so the wall doesn't look bare
        Mesh crown = CrownMesh();
        Material trunk = Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f)), leaves = Mat("LeavesA", new Color(0.24f, 0.45f, 0.2f));
        for (int i = 0; i < 7; i++)
            Tree(yard, new Vector3(wx0 + 3f + R() * 2f, 0, wz0 + 4f + i * 7.3f + R() * 2f), 0.8f + R() * 0.35f, crown, trunk, leaves);
        for (int i = 0; i < 5; i++)
        {
            Tree(yard, new Vector3(-30f + i * 6.5f + R() * 2f, 0, wz1 - 3f - R() * 1.5f), 0.75f + R() * 0.3f, crown, trunk, leaves);
            Tree(yard, new Vector3(-30f + i * 6.5f + R() * 2f, 0, wz0 + 3f + R() * 1.5f), 0.75f + R() * 0.3f, crown, trunk, leaves);
        }
        for (int i = 0; i < 14; i++)
        {
            float t = R();
            Vector3 p = i % 2 == 0 ? new Vector3(wx0 + 1f, 0, Mathf.Lerp(wz0 + 2f, wz1 - 2f, t)) : new Vector3(Mathf.Lerp(wx0 + 2f, -9f, t), 0, i % 4 == 1 ? wz1 - 1f : wz0 + 1f);
            NatureModel(yard, i % 3 == 0 ? "Bush_Common_Flowers" : "Bush_Common", p, R() * 360f, 0.8f + R() * 0.5f);
        }
        GameObjectUtility.SetStaticEditorFlags(yard.gameObject, StaticEditorFlags.BatchingStatic);
        foreach (Transform t in yard.GetComponentsInChildren<Transform>()) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    /// A printed poster on paper (texture), pinned or taped to the wall: coloured header band, headline, sentence, footer.
    static void Poster(Transform room, Vector3 pos, Quaternion rot, string headline, string body, Color accent, int fixing, float tilt, string headlineFi = null, string bodyFi = null)
    {
        Transform poster = new GameObject("Poster").transform;
        poster.SetParent(room, false);
        poster.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, tilt));
        const float w = 0.62f, h = 0.88f;
        Material paper = TexMat("PosterPaper", "Paper003", Vector2.one, new Color(1f, 0.99f, 0.96f), 0.15f);
        Prim(PrimitiveType.Cube, "Paper", poster, Vector3.zero, new Vector3(w, h, 0.003f), paper);
        Prim(PrimitiveType.Cube, "Shadow", poster, new Vector3(0.008f, -0.01f, 0.003f), new Vector3(w, h, 0.002f), Mat("PosterShadow", new Color(0.35f, 0.33f, 0.3f)));
        Material band = Mat("PosterBand_" + headline.Replace(" ", ""), accent);
        band.SetFloat("_Glossiness", 0.2f);
        Prim(PrimitiveType.Cube, "Band", poster, new Vector3(0, h / 2f - 0.13f, -0.002f), new Vector3(w - 0.06f, 0.2f, 0.001f), band);
        TextMeshPro head = Text("Headline", poster, new Vector3(0, h / 2f - 0.13f, -0.004f), new Vector2(w - 0.1f, 0.17f), headline, Color.white, 1.2f);
        if (headlineFi != null) Localize(head, headlineFi, headline);
        head.fontStyle = FontStyles.Bold | FontStyles.UpperCase;
        head.characterSpacing = 4f;
        Prim(PrimitiveType.Cylinder, "Icon", poster, new Vector3(0, 0.07f, -0.002f), new Vector3(0.16f, 0.0005f, 0.16f), band, rot: Quaternion.Euler(90, 0, 0));
        TextMeshPro icon = Text("IconMark", poster, new Vector3(0, 0.07f, -0.004f), new Vector2(0.14f, 0.14f), fixing == 1 ? "!" : "?", Color.white, 1.0f);
        icon.fontStyle = FontStyles.Bold;
        TextMeshPro t = Text("Body", poster, new Vector3(0, -0.19f, -0.003f), new Vector2(w - 0.1f, 0.32f), body, new Color(0.13f, 0.13f, 0.16f), 0.75f);
        if (bodyFi != null) Localize(t, bodyFi, body);
        t.fontStyle = FontStyles.Bold;
        Prim(PrimitiveType.Cube, "Rule", poster, new Vector3(0, -0.37f, -0.002f), new Vector3(w - 0.16f, 0.004f, 0.001f), band);
        LText("Footer", poster, new Vector3(0, -0.405f, -0.003f), new Vector2(w - 0.1f, 0.04f), "Etiikan tunti", "Ethics class", new Color(0.4f, 0.4f, 0.42f), 0.22f);
        if (fixing == 1)
        {
            Material tape = TransparentMat("Tape", new Color(0.95f, 0.92f, 0.8f, 0.6f));
            foreach (int s in new[] { -1, 1 })
                Prim(PrimitiveType.Cube, "Tape", poster, new Vector3(s * (w / 2f - 0.02f), h / 2f - 0.02f, -0.004f), new Vector3(0.13f, 0.04f, 0.001f), tape, rot: Quaternion.Euler(0, 0, -s * 40f));
        }
        else
        {
            Material pin = Mat(fixing == 0 ? "PinRed" : "PinBlue", fixing == 0 ? new Color(0.85f, 0.1f, 0.1f) : new Color(0.15f, 0.3f, 0.85f));
            pin.SetFloat("_Glossiness", 0.8f);
            foreach (int s in new[] { -1, 1 })
                Prim(PrimitiveType.Sphere, "Pin", poster, new Vector3(s * (w / 2f - 0.035f), h / 2f - 0.035f, -0.01f), Vector3.one * 0.022f, pin);
        }
    }
}
