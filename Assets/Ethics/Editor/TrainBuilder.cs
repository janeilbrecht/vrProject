using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// A modern regional electric train (multiple unit), built from code so it fits the scale of the station:
/// lofted car bodies with a sloped cab nose at both ends, window band, livery stripe, doors, bogies, pantograph and lights.
/// Pivot = front of the train at rail height, the train extends towards -Z.
/// </summary>
public static partial class EthicsSceneBuilder
{
    const float CarLength = 18f, CarGap = 0.7f, NoseLength = 3.4f;
    const float BodyHalfWidth = 1.45f, BodyBottom = 1.0f, BodyTop = 3.95f;

    // right half of the car's cross-section, from the bottom centre round to the top centre
    static readonly Vector2[] Section =
    {
        new Vector2(0f, BodyBottom), new Vector2(BodyHalfWidth - 0.12f, BodyBottom), new Vector2(BodyHalfWidth, BodyBottom + 0.12f),
        new Vector2(BodyHalfWidth, 1.5f), new Vector2(BodyHalfWidth, 1.75f), new Vector2(BodyHalfWidth, 1.95f), new Vector2(BodyHalfWidth, 2.75f),
        new Vector2(BodyHalfWidth, 3.25f), new Vector2(BodyHalfWidth - 0.12f, 3.6f), new Vector2(BodyHalfWidth - 0.45f, 3.85f),
        new Vector2(BodyHalfWidth * 0.5f - 0.2f, BodyTop), new Vector2(0f, BodyTop),
    };
    // material of each band between two section points: 0 body, 1 stripe, 2 glass, 3 dark, 4 roof
    static readonly int[] SectionBand = { 3, 3, 0, 1, 0, 2, 0, 0, 4, 4, 4 };

    /// Liveries: 0 regional (white/red), 1 intercity (white/blue), 2 commuter (silver/yellow).
    static GameObject MakeModernTrain(string name, int cars, int livery)
    {
        Color[] bodies = { new Color(0.93f, 0.93f, 0.92f), new Color(0.95f, 0.95f, 0.96f), new Color(0.72f, 0.74f, 0.76f) };
        Color[] accents = { new Color(0.78f, 0.08f, 0.1f), new Color(0.1f, 0.25f, 0.6f), new Color(0.95f, 0.75f, 0.1f) };
        Material body = Mat("TrainBody" + livery, bodies[livery]);
        body.SetFloat("_Glossiness", 0.55f);
        Material accent = Mat("TrainAccent" + livery, accents[livery]);
        accent.SetFloat("_Glossiness", 0.55f);
        Material glass = Mat("TrainGlass", new Color(0.08f, 0.1f, 0.13f));
        glass.SetFloat("_Glossiness", 0.9f);
        Material dark = Mat("TrainDark", new Color(0.16f, 0.16f, 0.17f));
        Material roof = Mat("TrainRoof", new Color(0.55f, 0.56f, 0.58f));
        Material metal = Mat("TrainMetal", new Color(0.35f, 0.35f, 0.36f));
        Material head = Mat("TrainHeadlight", new Color(1f, 0.97f, 0.85f));
        head.EnableKeyword("_EMISSION"); head.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.8f) * 1.5f);
        Material tail = Mat("TrainTaillight", new Color(0.9f, 0.05f, 0.05f));
        tail.EnableKeyword("_EMISSION"); tail.SetColor("_EmissionColor", new Color(1f, 0.05f, 0.05f) * 1.2f);
        var mats = new[] { body, accent, glass, dark, roof };

        GameObject root = new GameObject(name);
        cars = Mathf.Max(2, cars);
        for (int c = 0; c < cars; c++)
        {
            bool front = c == 0, back = c == cars - 1;
            Transform car = new GameObject("Car " + (c + 1)).transform;
            car.SetParent(root.transform, false);
            car.localPosition = new Vector3(0, 0, -c * (CarLength + CarGap));

            GameObject shell = new GameObject("Body");
            shell.transform.SetParent(car, false);
            shell.AddComponent<MeshFilter>().sharedMesh = CarMesh(front, back);
            shell.AddComponent<MeshRenderer>().sharedMaterials = mats;

            // windscreens and lights on the cab ends
            foreach (bool isFront in new[] { true, false })
            {
                if (isFront ? !front : !back) continue;
                float z = isFront ? 0.02f : -CarLength - 0.02f;
                Quaternion r = isFront ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                float tipTop = NoseTop(1f);
                Prim(PrimitiveType.Cube, "Windscreen", car, new Vector3(0, (2.0f + tipTop - 0.12f) / 2f, z), new Vector3(BodyHalfWidth * 1.15f, tipTop - 0.12f - 2.0f, 0.04f), glass, rot: r);
                foreach (int s in new[] { -1, 1 })
                    Prim(PrimitiveType.Cube, "Light", car, new Vector3(s * 0.62f, 1.38f, z), new Vector3(0.28f, 0.12f, 0.05f), isFront ? head : tail, rot: r);
                Prim(PrimitiveType.Cube, "Coupler", car, new Vector3(0, 1.05f, isFront ? 0.15f : -CarLength - 0.15f), new Vector3(0.4f, 0.3f, 0.4f), dark);
            }
            // gangway to the next car
            if (!back) Prim(PrimitiveType.Cube, "Gangway", car, new Vector3(0, 2.3f, -CarLength - CarGap / 2f), new Vector3(1.5f, 2.5f, CarGap + 0.1f), dark);

            // doors (with windows) on both sides
            foreach (float dz in new[] { -5.2f, -12.8f })
                foreach (int s in new[] { -1, 1 })
                {
                    Prim(PrimitiveType.Cube, "Door", car, new Vector3(s * (BodyHalfWidth + 0.012f), 2.05f, dz), new Vector3(0.02f, 2.0f, 1.35f), accent);
                    Prim(PrimitiveType.Cube, "DoorWindow", car, new Vector3(s * (BodyHalfWidth + 0.025f), 2.4f, dz), new Vector3(0.02f, 0.85f, 1.0f), glass);
                }

            // underfloor equipment and two bogies
            Prim(PrimitiveType.Cube, "Underfloor", car, new Vector3(0, 0.78f, -CarLength / 2f), new Vector3(2.3f, 0.45f, CarLength - 7.5f), dark);
            foreach (float bz in new[] { -2.6f, -CarLength + 2.6f })
            {
                Prim(PrimitiveType.Cube, "BogieFrame", car, new Vector3(0, 0.62f, bz), new Vector3(2.1f, 0.35f, 2.9f), metal);
                foreach (int s in new[] { -1, 1 })
                    foreach (float wz in new[] { -1.05f, 1.05f })
                        Prim(PrimitiveType.Cylinder, "Wheel", car, new Vector3(s * 0.76f, 0.43f, bz + wz), new Vector3(0.86f, 0.06f, 0.86f), dark, rot: Quaternion.Euler(0, 0, 90));
            }
            // roof equipment, pantograph on the first car
            Prim(PrimitiveType.Cube, "RoofBox", car, new Vector3(0, BodyTop + 0.12f, -CarLength * 0.6f), new Vector3(1.4f, 0.25f, 3.5f), roof);
            if (front)
            {
                float pz = -NoseLength - 2.5f;
                Prim(PrimitiveType.Cube, "PantoBase", car, new Vector3(0, BodyTop + 0.1f, pz), new Vector3(1.2f, 0.16f, 1.6f), metal);
                Prim(PrimitiveType.Cube, "PantoArmLow", car, new Vector3(0, BodyTop + 0.55f, pz - 0.35f), new Vector3(0.08f, 0.06f, 1.3f), metal, rot: Quaternion.Euler(-35, 0, 0));
                Prim(PrimitiveType.Cube, "PantoArmHigh", car, new Vector3(0, BodyTop + 1.05f, pz - 0.2f), new Vector3(0.08f, 0.06f, 1.1f), metal, rot: Quaternion.Euler(40, 0, 0));
                Prim(PrimitiveType.Cube, "PantoHead", car, new Vector3(0, BodyTop + 1.38f, pz), new Vector3(1.6f, 0.06f, 0.25f), metal);
            }
            foreach (var rr in car.GetComponentsInChildren<Renderer>())
                if (rr.name == "Wheel" || rr.name.StartsWith("Panto") || rr.name == "Light") rr.shadowCastingMode = ShadowCastingMode.Off;
        }
        return root;
    }

    static float NoseTop(float t) => BodyTop - 1.55f * Mathf.Pow(t, 1.5f);   // roof line coming down towards the tip
    static float NoseWidth(float t) => 1f - 0.3f * t * t;

    /// Car body: the cross-section lofted along the car; at a cab end it narrows and the upper part slopes down to the tip.
    static Mesh CarMesh(bool noseFront, bool noseRear)
    {
        string path = MeshDir + "/TrainCar_" + (noseFront ? "F" : "x") + (noseRear ? "R" : "x") + ".asset";
        Mesh m = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        bool isNew = m == null;
        if (isNew) m = new Mesh { name = "TrainCar" }; else m.Clear();
        EnsureFolder(MeshDir);

        // stations along the car: (z, nose t) – t = 0 normal section, 1 = tip of the nose
        var st = new List<Vector2>();
        const int noseSteps = 9;
        if (noseFront) for (int i = 0; i <= noseSteps; i++) { float t = 1f - i / (float)noseSteps; st.Add(new Vector2(-NoseLength * (1f - t), t)); }
        else st.Add(new Vector2(0f, 0f));
        if (noseRear) for (int i = 0; i <= noseSteps; i++) { float t = i / (float)noseSteps; st.Add(new Vector2(-CarLength + NoseLength * (1f - t), t)); }
        else st.Add(new Vector2(-CarLength, 0f));

        Vector3 Pt(int k, int side, Vector2 station)
        {
            Vector2 p = Section[k];
            float t = station.y;
            float x = p.x * NoseWidth(t);
            float y = p.y;
            if (y > 1.75f) y = 1.75f + (y - 1.75f) * (NoseTop(t) - 1.75f) / (BodyTop - 1.75f);
            return new Vector3(side * x, y, station.x);
        }
        Vector3 Nrm(int k, int side)
        {
            // 2D normal of the section at point k (average of the two neighbouring segments)
            Vector2 a = k > 0 ? Section[k] - Section[k - 1] : Section[1] - Section[0];
            Vector2 b = k < Section.Length - 1 ? Section[k + 1] - Section[k] : a;
            Vector2 n1 = new Vector2(a.y, -a.x).normalized, n2 = new Vector2(b.y, -b.x).normalized;
            Vector2 n = (n1 + n2).normalized;
            return new Vector3(side * n.x, n.y, 0f);
        }

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var subs = new List<int>[5];
        for (int s = 0; s < 5; s++) subs[s] = new List<int>();
        for (int i = 0; i < st.Count - 1; i++)
            for (int k = 0; k < Section.Length - 1; k++)
                foreach (int side in new[] { -1, 1 })
                {
                    int o = verts.Count;
                    verts.Add(Pt(k, side, st[i])); verts.Add(Pt(k, side, st[i + 1])); verts.Add(Pt(k + 1, side, st[i + 1])); verts.Add(Pt(k + 1, side, st[i]));
                    norms.Add(Nrm(k, side)); norms.Add(Nrm(k, side)); norms.Add(Nrm(k + 1, side)); norms.Add(Nrm(k + 1, side));
                    // outward winding: check against the section normal
                    Vector3 n = Vector3.Cross(verts[o + 1] - verts[o], verts[o + 2] - verts[o]);
                    bool flip = Vector3.Dot(n, Nrm(k, side) + Nrm(k + 1, side)) < 0f;
                    subs[SectionBand[k]].AddRange(flip ? new[] { o, o + 2, o + 1, o, o + 3, o + 2 } : new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
                }
        // end caps (front and back face)
        foreach (int end in new[] { 0, st.Count - 1 })
        {
            Vector3 outDir = end == 0 ? Vector3.forward : Vector3.back;
            Vector3 c = new Vector3(0f, (BodyBottom + NoseTop(st[end].y)) / 2f, st[end].x);
            foreach (int side in new[] { -1, 1 })
                for (int k = 0; k < Section.Length - 1; k++)
                {
                    int o = verts.Count;
                    verts.Add(c); verts.Add(Pt(k, side, st[end])); verts.Add(Pt(k + 1, side, st[end]));
                    norms.Add(outDir); norms.Add(outDir); norms.Add(outDir);
                    Vector3 n = Vector3.Cross(verts[o + 1] - verts[o], verts[o + 2] - verts[o]);
                    bool flip = Vector3.Dot(n, outDir) < 0f;
                    int band = SectionBand[k] == 1 ? 1 : 0;   // end faces: body colour (with the stripe), no dark wedges
                    subs[band].AddRange(flip ? new[] { o, o + 2, o + 1 } : new[] { o, o + 1, o + 2 });
                }
        }
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.subMeshCount = 5;
        for (int s = 0; s < 5; s++) m.SetTriangles(subs[s], s);
        m.RecalculateBounds();
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }
}
