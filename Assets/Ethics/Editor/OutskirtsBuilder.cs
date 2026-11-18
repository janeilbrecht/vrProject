using UnityEditor;
using UnityEngine;

/// <summary>
/// The town around the railway line in front of and behind the station: trees along the tracks,
/// overhead-line masts, apartment blocks near the station and small houses with gardens further out.
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string MeshDir = Root + "/Meshes";

    static void BuildOutskirts(Transform env)
    {
        Transform root = new GameObject("Outskirts").transform;
        root.SetParent(env, false);
        var rng = new System.Random(11);
        float R() => (float)rng.NextDouble();

        Mesh crown = CrownMesh(), roof = RoofMesh();
        Material trunk = Mat("TreeTrunk", new Color(0.36f, 0.25f, 0.16f));
        Material[] leaves = { Mat("LeavesA", new Color(0.24f, 0.45f, 0.2f)), Mat("LeavesB", new Color(0.32f, 0.52f, 0.22f)), Mat("LeavesC", new Color(0.2f, 0.38f, 0.22f)) };
        Material grass = Mat("Grass", new Color(0.35f, 0.5f, 0.3f));
        Material asphalt = Mat("Asphalt", new Color(0.2f, 0.2f, 0.21f));
        Material fence = Mat("Fence", new Color(0.5f, 0.5f, 0.48f));
        Material[] walls = { Mat("HouseWhite", new Color(0.9f, 0.88f, 0.82f)), Mat("HouseYellow", new Color(0.88f, 0.78f, 0.55f)),
                             Mat("HouseRose", new Color(0.82f, 0.62f, 0.58f)), Mat("HouseGrey", new Color(0.7f, 0.7f, 0.68f)) };
        Material[] roofs = { Mat("RoofRed", new Color(0.55f, 0.2f, 0.15f)), Mat("RoofDark", new Color(0.25f, 0.24f, 0.26f)), Mat("RoofBrown", new Color(0.42f, 0.27f, 0.18f)) };
        Material windowMat = Mat("HouseWindow", new Color(0.2f, 0.26f, 0.32f));

        foreach (int end in new[] { 1, -1 })
        {
            float zMid = end * 420f;
            // gardens and grass beyond the apartment blocks, a road on each side
            foreach (int side in new[] { -1, 1 })
            {
                Prim(PrimitiveType.Plane, "Grass", root, new Vector3(side * 75f, 0.01f, zMid), new Vector3(10.4f, 1, 55f), grass);
                Prim(PrimitiveType.Cube, "Road", root, new Vector3(side * 26.5f, 0.02f, end * 380f), new Vector3(6f, 0.04f, 630f), asphalt);
                Prim(PrimitiveType.Cube, "TrackFence", root, new Vector3(side * 22.3f, 0.6f, end * 380f), new Vector3(0.08f, 1.2f, 628f), fence);

                // trees along the railway
                for (float z = 70f; z < WorldHalfLength - 10f; z += 12f + R() * 8f)
                    Tree(root, new Vector3(side * (23.5f + R() * 1.5f), 0, end * z), 0.8f + R() * 0.5f, crown, trunk, leaves[rng.Next(leaves.Length)]);

                // small houses with a tree in the garden
                for (float z = 165f; z < WorldHalfLength - 10f; z += 21f)
                    for (int col = 0; col < (z < 320f ? 4 : 2); col++)
                    {
                        float x = side * (38f + col * 19f + R() * 3f);
                        float zz = end * (z + R() * 4f);
                        House(root, new Vector3(x, 0, zz), side, 7f + R() * 3f, 5f + R() * 3f, 3f + R() * 3f, walls[rng.Next(walls.Length)], roofs[rng.Next(roofs.Length)], windowMat, roof);
                        if (R() < 0.5f) Tree(root, new Vector3(x + side * 7f, 0, zz + (R() - 0.5f) * 8f), 0.9f + R() * 0.6f, crown, trunk, leaves[rng.Next(leaves.Length)]);
                    }
            }

            // overhead-line portals across the tracks
            for (float z = 75f; z < WorldHalfLength - 10f; z += 45f)
            {
                foreach (int side in new[] { -1, 1 })
                    Prim(PrimitiveType.Cube, "Mast", root, new Vector3(side * 12.5f, 3.8f, end * z), new Vector3(0.3f, 7.6f, 0.3f), steel);
                Prim(PrimitiveType.Cube, "Crossbeam", root, new Vector3(0, 7.5f, end * z), new Vector3(25.3f, 0.3f, 0.3f), steel);
            }
        }
    }

    const string NatureKit = "Assets/Nature/MegaKit/Models/";
    static readonly string[] KitTrees = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };

    /// A nature-kit model (Quaternius Stylized Nature MegaKit), without shadows (the phone draws lots of these). Null if missing.
    static GameObject NatureModel(Transform parent, string name, Vector3 pos, float yaw, float scale)
    {
        string path = NatureKit + name + ".fbx";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return null;
        GameObject g = Kit(path, parent, pos, Quaternion.Euler(0, yaw, 0), scale);
        foreach (var r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    static void Tree(Transform parent, Vector3 pos, float size, Mesh crown, Material trunk, Material leaves)
    {
        // realistic-ish tree from the nature kit if it is there (chosen from the position, so rebuilds look the same)
        int h = Mathf.Abs(Mathf.RoundToInt(pos.x * 7.3f + pos.z * 13.1f));
        if (NatureModel(parent, KitTrees[h % KitTrees.Length], pos - Vector3.up * 0.2f, h * 37f % 360f, size * 1.25f) != null) return;

        Prim(PrimitiveType.Cylinder, "Trunk", parent, pos + Vector3.up * 1.5f * size, new Vector3(0.35f, 1.5f, 0.35f) * size, trunk);
        GameObject c = new GameObject("Crown");
        c.transform.SetParent(parent, false);
        c.transform.localPosition = pos + Vector3.up * 4.2f * size;
        c.transform.localRotation = Quaternion.Euler(0, pos.z * 37f, 0);
        c.transform.localScale = new Vector3(3.4f, 3.8f, 3.4f) * size;
        c.AddComponent<MeshFilter>().sharedMesh = crown;
        c.AddComponent<MeshRenderer>().sharedMaterial = leaves;
    }

    static void House(Transform parent, Vector3 pos, int side, float w, float d, float h, Material wall, Material roofMat, Material window, Mesh roof)
    {
        Transform t = new GameObject("House").transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        Prim(PrimitiveType.Cube, "Walls", t, new Vector3(0, h / 2, 0), new Vector3(d, h, w), wall);
        GameObject r = new GameObject("Roof");
        r.transform.SetParent(t, false);
        r.transform.localPosition = new Vector3(0, h, 0);
        r.transform.localScale = new Vector3(d + 0.6f, 2.6f, w + 0.6f);
        r.AddComponent<MeshFilter>().sharedMesh = roof;
        r.AddComponent<MeshRenderer>().sharedMaterial = roofMat;
        // windows and a door on the side facing the railway
        float fx = -side * (d / 2 + 0.02f);
        for (int i = -1; i <= 1; i += 2)
            Prim(PrimitiveType.Cube, "Window", t, new Vector3(fx, h * 0.62f, i * w * 0.27f), new Vector3(0.05f, 1.1f, 1.2f), window);
        Prim(PrimitiveType.Cube, "Door", t, new Vector3(fx, 1.0f, 0), new Vector3(0.05f, 2.0f, 1.0f), window);
    }

    /// Low-poly tree crown (flat-shaded icosahedron, unit size).
    static Mesh CrownMesh()
    {
        string path = MeshDir + "/TreeCrown.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(MeshDir);
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] v = {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1) };
        int[] f = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                    3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
        m = FlatMesh(v, f, 0.5f / v[0].magnitude, "TreeCrown");
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    /// Gable roof: unit footprint (x and z from -0.5 to 0.5), ridge along z at height 1.
    static Mesh RoofMesh()
    {
        string path = MeshDir + "/Roof.asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (m != null) return m;
        EnsureFolder(MeshDir);
        Vector3[] v = { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0, 1, -0.5f),
                        new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0, 1, 0.5f) };
        int[] f = { 0,2,1, 3,4,5, 0,3,5, 0,5,2, 1,2,5, 1,5,4 };
        m = FlatMesh(v, f, 1f, "Roof");
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static Mesh FlatMesh(Vector3[] v, int[] f, float scale, string name)
    {
        var verts = new Vector3[f.Length];
        var tris = new int[f.Length];
        Vector3 center = Vector3.zero;
        foreach (Vector3 p in v) center += p;
        center /= v.Length;
        for (int i = 0; i < f.Length; i += 3)
        {
            Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), (a + b + c) / 3f - center) < 0f;   // make every face point outwards
            verts[i] = a * scale; verts[i + 1] = (flip ? c : b) * scale; verts[i + 2] = (flip ? b : c) * scale;
            tris[i] = i; tris[i + 1] = i + 1; tris[i + 2] = i + 2;
        }
        Mesh m = new Mesh { name = name, vertices = verts, triangles = tris };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
