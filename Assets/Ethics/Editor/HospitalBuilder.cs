using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Game 3: the hospital ward. You are the doctor; two patients (Walter, 74 and Lena, 24) with the same infection.
/// You talk to both, then the alarm goes off and there is only one dose left (see HospitalGame).
/// </summary>
public static partial class EthicsSceneBuilder
{
    const string HospitalScene = "Hospital_Ward";
    const string RoomPack = "Assets/Hospital/RoomPack/";
    const string ArPack = "Assets/Hospital/AR/";
    const float WardX = 4.5f, WardBackZ = -4.5f, WardFrontZ = 5f, WardH = 3f;
    const float BedCenterZ = 3.62f, BedLength = 2.15f, BedHeadYaw = 90f;   // yaw that puts the head end of the bed model at +Z

    // ------------------------------------------------------------- texts (same as the voice files in Audio/Voices)
    const string NurseIntroText = "Doctor, thank you for coming so quickly. These two patients came in an hour ago with the same severe infection. We are waiting for the lab results. Please talk to both of them while we prepare everything.";
    const string NurseAlarmText = "Doctor, quickly! Both patients are getting worse very fast. We only have one dose of the medicine left. The next delivery will take two days. You have to decide now who gets it.";
    const string NurseChosenText = "Alright. I am giving the medicine now.";

    static readonly string[] WalterAnswers =
    {
        "Oh, hello doctor. Don't worry about me too much, I've been through worse.",
        "I'm seventy-four. Seventy-five in March, if I make it.",
        "I was a paramedic for almost forty years. I've driven the ambulance through every street in this city. Now I'm retired, but I still teach first aid courses at the youth club every Saturday.",
        "My wife Ingrid has dementia. I take care of her at home every day. She doesn't always recognise me any more, but she still smiles when I make her coffee. Our son lives in Canada. Who will look after her if I don't come home?",
    };
    static readonly string[] LenaAnswers =
    {
        "Hi. Sorry, I'm a bit scared. Is it bad?",
        "I'm twenty-four.",
        "I work in a warehouse during the day and I'm studying to become a teacher at night. It's hard, but I really want to teach kids one day.",
        "I live with my little sister. She's fifteen. Our parents died in a car accident two years ago, so it's just the two of us. She's at school right now. She doesn't even know I'm here.",
    };

    static void BuildHospital()
    {
        Scene scene = NewScene(new Color(0.72f, 0.73f, 0.76f));
        Sun(new Vector3(35, -60, 0), 0.6f);
        RenderSettings.fog = false;

        Transform ward = new GameObject("Ward").transform;
        WardRoom(ward);

        // ---- the two patients
        HospitalPatient walter = PatientBed(ward, -2.1f, "Walter", "74", "Male_Adult_03", WalterAnswers,
            new[] { "", "Age: 74", "Job: paramedic for 40 years (retired), teaches first aid to kids", "Family: cares for his wife Ingrid (dementia), son in Canada" },
            "Thank you, doctor. I'll make sure that time counts.", new Color(0.55f, 0.62f, 0.75f));
        HospitalPatient lena = PatientBed(ward, 2.1f, "Lena", "24", "Female_Adult_17", LenaAnswers,
            new[] { "", "Age: 24", "Job: warehouse worker, studies to become a teacher", "Family: looks after her sister (15), parents died 2 years ago" },
            "Thank you. Thank you so much. Please, can someone call my sister?", new Color(0.7f, 0.58f, 0.68f));

        // ---- the nurse between the beds
        Talker nurse = Character(ward, "Nurse", "Medical_Female_01", new Vector3(0.05f, 0, 2.75f), 180f, false, "Nurse.controller");
        AudioClip V(string n) => FindAudio("Voices/" + n);

        // ---- whiteboard on the front wall: what to do now
        Transform wb = new GameObject("Whiteboard").transform;
        wb.SetParent(ward, false);
        wb.localPosition = new Vector3(0, 1.95f, WardFrontZ - 0.04f);
        Prim(PrimitiveType.Cube, "Frame", wb, new Vector3(0, 0, 0.01f), new Vector3(1.66f, 0.86f, 0.03f), Mat("WhiteboardFrame", new Color(0.7f, 0.72f, 0.75f)));
        Prim(PrimitiveType.Cube, "Board", wb, new Vector3(0, 0, -0.005f), new Vector3(1.58f, 0.78f, 0.01f), Mat("WhiteboardWhite", new Color(0.97f, 0.98f, 0.98f)));
        Text("Header", wb, new Vector3(0, 0.33f, -0.012f), new Vector2(1.5f, 0.1f), "<b>WARD 3</b>  ·  Doctor on duty: <b>YOU</b>", new Color(0.1f, 0.3f, 0.6f), 0.45f);
        TextMeshPro board = Text("Status", wb, new Vector3(0, -0.06f, -0.012f), new Vector2(1.48f, 0.6f), "", new Color(0.12f, 0.12f, 0.15f), 0.75f);

        // ---- alarm: red lamp above the door, a red light in the room, the alarm tone
        Material red = GlowMat("AlarmRed", new Color(1f, 0.1f, 0.05f));
        GameObject lamp = Prim(PrimitiveType.Sphere, "AlarmLamp", ward, new Vector3(-2.5f, 2.55f, WardBackZ + 0.1f), new Vector3(0.22f, 0.14f, 0.14f), red);
        Light al = new GameObject("AlarmLight").AddComponent<Light>();
        al.type = LightType.Point; al.color = new Color(1f, 0.15f, 0.1f); al.range = 10f; al.intensity = 1.5f;
        al.transform.position = new Vector3(0, 2.6f, 1.5f);
        AudioSource alarm = new GameObject("Alarm").AddComponent<AudioSource>();
        alarm.spatialBlend = 0f; alarm.volume = 0.5f; alarm.playOnAwake = false;

        // ---- you
        Transform player = Rig(new Vector3(0, 0, -2.3f), HospitalScene, "Restart\ngame");

        HospitalGame game = new GameObject("HospitalGame").AddComponent<HospitalGame>();
        game.nurse = nurse;
        game.returnScene = TrolleyClassroom;
        game.nurseIntro = V("Nurse_Intro"); game.nurseAlarm = V("Nurse_Alarm"); game.nurseChosen = V("Nurse_Chosen");
        game.nurseIntroText = NurseIntroText; game.nurseAlarmText = NurseAlarmText; game.nurseChosenText = NurseChosenText;
        game.patients = new[] { walter, lena };
        game.board = board;
        game.alarm = alarm;
        game.alarmLight = al;
        game.alarmLamp = lamp.GetComponent<Renderer>();
        game.instructions = InstructionScreen(player, "Hospital", "The Last Dose",
            "Is every life worth the same – even when you know who the people are?\n\n" +
            "You are the doctor on duty. Two patients have come in with the same dangerous infection. " +
            "Walk up to each of them and talk to them: ask about their <b>age</b>, their <b>job</b> and their <b>family</b>. " +
            "Soon you may have to make a very hard decision.\n\n" +
            "<size=85%>To talk: look at a question and tap. To walk: look at the floor and tilt your head to the right.</size>\n<b>You decide!</b>", null, true);
        game.result = InstructionScreen(player, "HospitalResult", "Your decision", "", null, false);

        FinishStatic(ward);
        EditorSceneManager.SaveScene(scene, LevelPath(HospitalScene));
    }

    static void FinishStatic(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.GetComponentInParent<Animator>() == null && t.GetComponentInParent<HeartMonitor>() == null && t.GetComponentInParent<FacePlayer>() == null
                && t.GetComponent<TMP_Text>() == null && t.GetComponentInParent<MenuButton>() == null && t.name != "AlarmLamp" && t.name != "AlarmStrip"
                && t.GetComponentInParent<HospitalPatient>() == null)
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    /// Model scaled to a size (height, or longest horizontal side) and standing on pos; null if missing.
    static GameObject FitModel(string path, Transform parent, Vector3 pos, float yaw, float size, bool byHeight = true)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) { Debug.LogWarning("[Ethics] Missing " + path); return null; }
        if (AssetImporter.GetAtPath(path) is ModelImporter mi && (mi.importLights || mi.importCameras))
        {
            mi.importLights = false; mi.importCameras = false;   // the room pack comes with 1000-intensity Blender lights
            mi.SaveAndReimport();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        foreach (Light l in g.GetComponentsInChildren<Light>(true)) l.enabled = false;
        Transform holder = new GameObject(prefab.name).transform;
        g.transform.SetParent(holder, false);
        Bounds b = WorldBounds(g);
        float cur = byHeight ? b.size.y : Mathf.Max(b.size.x, b.size.z);
        g.transform.localScale *= size / cur;
        b = WorldBounds(g);
        g.transform.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
        holder.SetParent(parent, false);
        holder.localPosition = pos;
        holder.localRotation = Quaternion.Euler(0, yaw, 0);
        foreach (var r in holder.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return holder.gameObject;
    }

    /// Height of a model's surface at a world position (ray cast down onto temporary mesh colliders).
    static float TopAt(GameObject g, Vector3 p, float fallback)
    {
        var added = new List<MeshCollider>();
        foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>())
            if (mf.sharedMesh) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; added.Add(mc); }
        Physics.SyncTransforms();
        float top = fallback;
        foreach (var mc in added)
            if (mc.Raycast(new Ray(new Vector3(p.x, 5f, p.z), Vector3.down), out RaycastHit hit, 10f)) top = Mathf.Max(top == fallback ? hit.point.y : top, hit.point.y);
        foreach (var mc in added) Object.DestroyImmediate(mc);
        return top;
    }

    static void WardRoom(Transform ward)
    {
        Material floorMat = Mat("WardFloor", new Color(0.74f, 0.77f, 0.74f)); floorMat.SetFloat("_Glossiness", 0.45f);
        Material wallUp = Mat("WardWall", new Color(0.94f, 0.95f, 0.93f));
        Material wallLow = Mat("WardWallLow", new Color(0.66f, 0.8f, 0.84f));
        Material rail = Mat("WardRail", new Color(0.62f, 0.48f, 0.33f));
        Material ceil = Mat("WardCeiling", new Color(0.97f, 0.97f, 0.97f));
        Material skirting = Mat("WardSkirting", new Color(0.35f, 0.45f, 0.5f));
        float w = WardX * 2f, d = WardFrontZ - WardBackZ, cz = (WardFrontZ + WardBackZ) / 2f;

        Prim(PrimitiveType.Cube, "Floor", ward, new Vector3(0, -0.05f, cz), new Vector3(w, 0.1f, d), floorMat);
        for (float x = -WardX + 1f; x < WardX; x += 1f)   // vinyl seams
            Prim(PrimitiveType.Cube, "Seam", ward, new Vector3(x, 0.001f, cz), new Vector3(0.006f, 0.002f, d), Mat("WardSeam", new Color(0.66f, 0.69f, 0.66f)));
        Prim(PrimitiveType.Cube, "Ceiling", ward, new Vector3(0, WardH, cz), new Vector3(w, 0.1f, d), ceil);
        // walking area: the room up to the foot of the beds, and the gap between the beds
        GameObject walk = new GameObject("WalkableFloor");
        walk.transform.SetParent(ward, false);
        // (ends a little before the question panels at the foot of the beds, so you always stand in front of them)
        walk.transform.localPosition = new Vector3(0, -0.05f, (WardBackZ + 0.3f + 1.75f) / 2f);
        walk.AddComponent<BoxCollider>().size = new Vector3(w - 0.6f, 0.1f, 1.75f - WardBackZ - 0.3f);
        Walkable(walk);

        void WallX(float x, float z0, float z1, float y0, float y1)
        {
            Prim(PrimitiveType.Cube, "Wall", ward, new Vector3(x, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(0.15f, y1 - y0, z1 - z0), y1 <= 1.0f ? wallLow : wallUp);
        }
        void WallZ(float z, float x0, float x1, float y0, float y1)
        {
            Prim(PrimitiveType.Cube, "Wall", ward, new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, z), new Vector3(x1 - x0, y1 - y0, 0.15f), y1 <= 1.0f ? wallLow : wallUp);
        }
        // front and left walls: plain (lower band + upper)
        WallZ(WardFrontZ, -WardX, WardX, 0, 1f); WallZ(WardFrontZ, -WardX, WardX, 1f, WardH);
        WallX(-WardX, WardBackZ, WardFrontZ, 0, 1f); WallX(-WardX, WardBackZ, WardFrontZ, 1f, WardH);
        // right wall with a big window (z -2..1, sill 0.9, top 2.4)
        WallX(WardX, WardBackZ, WardFrontZ, 0, 0.9f);
        WallX(WardX, WardBackZ, WardFrontZ, 2.4f, WardH);
        WallX(WardX, WardBackZ, -2f, 0.9f, 2.4f);
        WallX(WardX, 1f, WardFrontZ, 0.9f, 2.4f);
        Material sky = GlowMat("WardWindowSky", new Color(0.78f, 0.88f, 0.98f));
        sky.SetColor("_EmissionColor", new Color(0.7f, 0.82f, 0.95f) * 1.1f);
        Prim(PrimitiveType.Cube, "WindowView", ward, new Vector3(WardX + 0.05f, 1.65f, -0.5f), new Vector3(0.02f, 1.5f, 3f), sky);
        Material frame = Mat("WardWindowFrame", new Color(0.95f, 0.95f, 0.95f));
        foreach (float z in new[] { -2f, -0.5f, 1f })
            Prim(PrimitiveType.Cube, "Mullion", ward, new Vector3(WardX - 0.02f, 1.65f, z), new Vector3(0.08f, 1.5f, 0.07f), frame);
        Prim(PrimitiveType.Cube, "Sill", ward, new Vector3(WardX - 0.12f, 0.9f, -0.5f), new Vector3(0.28f, 0.05f, 3.1f), frame);
        Material blind = Mat("WardBlind", new Color(0.93f, 0.92f, 0.88f));
        for (float y = 2.35f; y > 1.85f; y -= 0.06f)   // half-open blinds
            Prim(PrimitiveType.Cube, "Slat", ward, new Vector3(WardX - 0.1f, y, -0.5f), new Vector3(0.05f, 0.008f, 2.95f), blind, rot: Quaternion.Euler(0, 0, 35));
        Light sun = new GameObject("WindowLight").AddComponent<Light>();
        sun.type = LightType.Point; sun.range = 7f; sun.intensity = 0.8f; sun.color = new Color(1f, 0.97f, 0.9f);
        sun.transform.position = new Vector3(WardX - 1.2f, 1.8f, -0.5f);

        // back wall with the door
        float doorX = -2.5f, doorW = 1.2f;
        WallZ(WardBackZ, -WardX, doorX - doorW / 2f, 0, 1f); WallZ(WardBackZ, -WardX, doorX - doorW / 2f, 1f, WardH);
        WallZ(WardBackZ, doorX + doorW / 2f, WardX, 0, 1f); WallZ(WardBackZ, doorX + doorW / 2f, WardX, 1f, WardH);
        WallZ(WardBackZ, doorX - doorW / 2f, doorX + doorW / 2f, 2.2f, WardH);
        Prim(PrimitiveType.Cube, "Door", ward, new Vector3(doorX, 1.1f, WardBackZ + 0.02f), new Vector3(doorW - 0.1f, 2.2f, 0.06f), Mat("WardDoor", new Color(0.78f, 0.66f, 0.5f)));
        Prim(PrimitiveType.Cube, "DoorWindow", ward, new Vector3(doorX + 0.25f, 1.55f, WardBackZ + 0.05f), new Vector3(0.18f, 0.7f, 0.01f), Mat("DoorGlass", new Color(0.55f, 0.65f, 0.7f)));
        Prim(PrimitiveType.Cube, "Handle", ward, new Vector3(doorX - 0.42f, 1.05f, WardBackZ + 0.1f), new Vector3(0.14f, 0.025f, 0.025f), Mat("Steel", new Color(0.75f, 0.76f, 0.78f)));
        Text("DoorSign", ward, new Vector3(doorX, 2.4f, WardBackZ + 0.09f), new Vector2(1.0f, 0.15f), "<b>WARD 3</b>", new Color(0.1f, 0.3f, 0.6f), 0.6f).transform.localRotation = Quaternion.Euler(0, 180, 0);

        // handrail / bumper and skirting along the walls
        Prim(PrimitiveType.Cube, "RailLeft", ward, new Vector3(-WardX + 0.1f, 1.0f, cz), new Vector3(0.05f, 0.08f, d), rail);
        Prim(PrimitiveType.Cube, "RailFront", ward, new Vector3(0, 1.0f, WardFrontZ - 0.1f), new Vector3(w, 0.08f, 0.05f), rail);
        Prim(PrimitiveType.Cube, "SkirtLeft", ward, new Vector3(-WardX + 0.08f, 0.05f, cz), new Vector3(0.02f, 0.1f, d), skirting);
        Prim(PrimitiveType.Cube, "SkirtRight", ward, new Vector3(WardX - 0.08f, 0.05f, cz), new Vector3(0.02f, 0.1f, d), skirting);
        Prim(PrimitiveType.Cube, "SkirtFront", ward, new Vector3(0, 0.05f, WardFrontZ - 0.08f), new Vector3(w, 0.1f, 0.02f), skirting);

        // ceiling lights
        Material panelLight = GlowMat("WardCeilingLight", new Color(1f, 1f, 0.97f));
        foreach (float lz in new[] { -2.5f, 0.5f, 3.5f })
            foreach (float lx in new[] { -2.2f, 2.2f })
                Prim(PrimitiveType.Cube, "CeilingLight", ward, new Vector3(lx, WardH - 0.06f, lz), new Vector3(1.2f, 0.03f, 0.6f), panelLight);
        foreach (float lz in new[] { -2f, 2.5f })
        {
            Light l = new GameObject("WardLight").AddComponent<Light>();
            l.type = LightType.Point; l.range = 9f; l.intensity = 0.95f; l.color = new Color(1f, 0.98f, 0.95f);
            l.transform.position = new Vector3(0, WardH - 0.4f, lz);
        }

        // sink with mirror and dispensers (left wall, near the door)
        Transform sink = new GameObject("Sink").transform; sink.SetParent(ward, false); sink.localPosition = new Vector3(-WardX + 0.3f, 0, -1.4f);
        Material ceramic = Mat("Ceramic", new Color(0.97f, 0.97f, 0.97f)); ceramic.SetFloat("_Glossiness", 0.8f);
        Prim(PrimitiveType.Cube, "Cabinet", sink, new Vector3(0, 0.42f, 0), new Vector3(0.5f, 0.84f, 0.8f), Mat("WardCabinet", new Color(0.85f, 0.87f, 0.88f)));
        Prim(PrimitiveType.Cube, "Basin", sink, new Vector3(0.02f, 0.88f, 0), new Vector3(0.48f, 0.08f, 0.6f), ceramic);
        Prim(PrimitiveType.Cylinder, "Tap", sink, new Vector3(-0.17f, 1.0f, 0), new Vector3(0.03f, 0.08f, 0.03f), Mat("Steel", new Color(0.75f, 0.76f, 0.78f)));
        Material mirror = Mat("Mirror", new Color(0.75f, 0.82f, 0.85f)); mirror.SetFloat("_Glossiness", 0.95f); mirror.SetFloat("_Metallic", 0.8f);
        Prim(PrimitiveType.Cube, "Mirror", sink, new Vector3(-0.2f, 1.55f, 0), new Vector3(0.02f, 0.65f, 0.55f), mirror);
        foreach (float z in new[] { 0.55f, 0.75f })
            Prim(PrimitiveType.Cube, "Dispenser", sink, new Vector3(-0.17f, 1.3f, z), new Vector3(0.1f, 0.22f, 0.12f), z < 0.6f ? Mat("DispenserBlue", new Color(0.2f, 0.45f, 0.75f)) : ceramic);
        GameObject cb = FitModel(ArPack + "cupboard_top.fbx", ward, new Vector3(-WardX + 0.3f, 1.95f, -3.0f), 90f, 0.75f);
        FitModel(ArPack + "cupboard_bottom.fbx", ward, new Vector3(-WardX + 0.35f, 0, -3.0f), 90f, 0.95f);
        FitModel(RoomPack + "TV.fbx", ward, new Vector3(-WardX + 0.1f, 2.15f, 1.5f), 0f, 0.55f);
        GameObject clock = FitModel(RoomPack + "clock.fbx", ward, new Vector3(0, 2.55f, WardFrontZ - 0.08f), 0f, 0.32f);
        BuildClock(ward, new Vector3(0, 2.62f, WardFrontZ - 0.09f), 0.32f, Quaternion.identity);
        if (clock) Object.DestroyImmediate(clock);
        GameObject chair = FitModel(RoomPack + "big_chair.fbx", ward, new Vector3(3.6f, 0, -3.3f), -120f, 1.0f);
    }

    /// One bed with a patient sitting up in it, monitor, drip, cabinet, chart on the wall, question panel and choice button.
    static HospitalPatient PatientBed(Transform ward, float x, string name, string age, string model, string[] answers, string[] chart, string chosenText, Color blanketColor)
    {
        float side = x < 0 ? 1f : -1f;   // towards the middle of the room
        Transform root = new GameObject("Bed " + name).transform;
        root.SetParent(ward, false);
        GameObject bed = FitModel(RoomPack + "hospital_bed.fbx", root, new Vector3(x, 0, BedCenterZ), BedHeadYaw, BedLength, false);
        float top = bed ? TopAt(bed, new Vector3(x, 0, BedCenterZ - 0.3f), 0.6f) : 0.6f;
        Debug.Log($"[Ethics] Hospital bed {name}: mattress top {top:F2} m");
        if (bed == null)
        {
            Prim(PrimitiveType.Cube, "Mattress", root, new Vector3(x, 0.5f, BedCenterZ), new Vector3(1f, 0.2f, BedLength), Mat("Mattress", Color.white));
            top = 0.6f;
        }
        float hipsZ = BedCenterZ + BedLength / 2f - 0.75f;
        float footZ = BedCenterZ - BedLength / 2f;

        // the patient
        Talker t = Character(root, name, model, new Vector3(x, top, hipsZ), 180f, true, "Patient.controller");
        Material blanket = Mat("Blanket_" + name, blanketColor);
        Prim(PrimitiveType.Cube, "Blanket", root, new Vector3(x, top + 0.11f, (hipsZ + footZ) / 2f), new Vector3(0.86f, 0.18f, hipsZ - footZ - 0.05f), blanket);
        Prim(PrimitiveType.Cube, "Pillow", root, new Vector3(x, top + 0.38f, hipsZ + 0.3f), new Vector3(0.6f, 0.42f, 0.14f), Mat("Pillow", new Color(0.95f, 0.96f, 0.98f)), rot: Quaternion.Euler(-18, 0, 0));

        // furniture around the bed
        FitModel(RoomPack + "pole.fbx", root, new Vector3(x - side * 0.75f, 0, hipsZ - 0.2f), 0f, 1.95f);
        GameObject cab = FitModel(RoomPack + "drawer.fbx", root, new Vector3(x - side * 0.85f, 0, WardFrontZ - 0.35f), 180f, 0.8f);
        if (cab == null) Prim(PrimitiveType.Cube, "Cabinet", root, new Vector3(x - side * 0.85f, 0.4f, WardFrontZ - 0.35f), new Vector3(0.5f, 0.8f, 0.45f), Mat("WardCabinet", new Color(0.85f, 0.87f, 0.88f)));
        FitModel(RoomPack + "cup.fbx", root, new Vector3(x - side * 0.95f, 0.8f, WardFrontZ - 0.32f), 0f, 0.11f);
        FitModel(RoomPack + "pills.fbx", root, new Vector3(x - side * 0.75f, 0.8f, WardFrontZ - 0.38f), 0f, 0.09f);
        FitModel(RoomPack + "small_chair.fbx", root, new Vector3(x - side * 1.25f, 0, BedCenterZ - 0.6f), side > 0 ? 90f : -90f, 0.9f);

        // bedside monitor on a stand (towards the middle), turned to you
        Transform mon = new GameObject("Monitor").transform;
        mon.SetParent(root, false);
        mon.localPosition = new Vector3(x + side * 0.85f, 0, WardFrontZ - 0.45f);
        mon.localRotation = Quaternion.Euler(0, side * -20f, 0);
        Material dark = Mat("MonitorCase", new Color(0.2f, 0.21f, 0.23f));
        Prim(PrimitiveType.Cylinder, "Stand", mon, new Vector3(0, 0.7f, 0), new Vector3(0.05f, 0.7f, 0.05f), Mat("Steel", new Color(0.75f, 0.76f, 0.78f)));
        Prim(PrimitiveType.Cylinder, "Foot", mon, new Vector3(0, 0.02f, 0), new Vector3(0.45f, 0.02f, 0.45f), dark);
        Transform scr = new GameObject("Screen").transform;
        scr.SetParent(mon, false);
        scr.localPosition = new Vector3(0, 1.62f, 0);
        scr.localRotation = Quaternion.Euler(180f, 0, 0) * Quaternion.Euler(-180f, 180f, 0);   // text faces -Z (towards you)
        scr.localRotation = Quaternion.identity;
        Prim(PrimitiveType.Cube, "Case", scr, new Vector3(0, 0, 0.03f), new Vector3(0.5f, 0.36f, 0.08f), dark);
        Prim(PrimitiveType.Cube, "Display", scr, new Vector3(0, 0, -0.012f), new Vector3(0.46f, 0.32f, 0.005f), Mat("MonitorDisplay", new Color(0.02f, 0.03f, 0.04f)));
        HeartMonitor hm = scr.gameObject.AddComponent<HeartMonitor>();
        GameObject traceGo = new GameObject("Trace");
        traceGo.transform.SetParent(scr, false);
        traceGo.transform.localPosition = new Vector3(-0.05f, 0.02f, -0.018f);
        LineRenderer lr = traceGo.AddComponent<LineRenderer>();
        lr.widthMultiplier = 0.006f; lr.useWorldSpace = false;
        lr.sharedMaterial = Mat("MonitorTrace", Color.white, "Sprites/Default");
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        hm.trace = lr; hm.width = 0.32f; hm.height = 0.09f;
        Text("HrLabel", scr, new Vector3(0.17f, 0.12f, -0.018f), new Vector2(0.1f, 0.04f), "HR", new Color(0.3f, 1f, 0.45f), 0.25f);
        hm.bpmText = Text("Bpm", scr, new Vector3(0.17f, 0.06f, -0.018f), new Vector2(0.11f, 0.08f), "76", new Color(0.3f, 1f, 0.45f), 0.6f);
        hm.spo2Text = Text("SpO2", scr, new Vector3(0.0f, -0.12f, -0.018f), new Vector2(0.42f, 0.05f), "SpO2 96%", new Color(0.4f, 0.85f, 1f), 0.3f);
        hm.normalBpm = name == "Walter" ? 72f : 84f;
        AudioSource beep = scr.gameObject.AddComponent<AudioSource>();
        beep.spatialBlend = 1f; beep.minDistance = 1.5f; beep.maxDistance = 12f; beep.volume = 0.35f;
        hm.beep = beep;

        // chart on the wall above the bed: what you have found out
        Transform ch = new GameObject("Chart").transform;
        ch.SetParent(root, false);
        ch.localPosition = new Vector3(x, 2.15f, WardFrontZ - 0.08f);
        Prim(PrimitiveType.Cube, "Board", ch, new Vector3(0, 0, 0.005f), new Vector3(1.25f, 0.66f, 0.02f), Mat("ChartBoard", new Color(0.98f, 0.98f, 0.96f)));
        Prim(PrimitiveType.Cube, "Stripe", ch, new Vector3(0, 0.3f, -0.007f), new Vector3(1.25f, 0.06f, 0.005f), Mat("ChartStripe", new Color(0.15f, 0.4f, 0.7f)));
        TextMeshPro chartText = Text("Text", ch, new Vector3(0, -0.03f, -0.012f), new Vector2(1.15f, 0.54f), "", new Color(0.1f, 0.1f, 0.12f), 0.5f);
        chartText.alignment = TextAlignmentOptions.TopLeft;

        HospitalPatient p = root.gameObject.AddComponent<HospitalPatient>();
        p.patientName = name;
        p.ageShort = age;
        p.talker = t;
        p.monitor = hm;
        p.chart = chartText;
        p.chartLines = chart;
        string[] keys = { "Hello", "Age", "Job", "Family" };
        for (int i = 0; i < 4; i++)
        {
            p.answers[i] = answers[i];
            p.clips[i] = FindAudio("Voices/" + name + "_" + keys[i]);
        }
        p.chosenClip = FindAudio("Voices/" + name + "_Chosen");
        p.chosenText = chosenText;

        // talking spot at the foot of the bed
        Transform tp = new GameObject("TalkPoint").transform;
        tp.SetParent(root, false);
        tp.localPosition = new Vector3(x, 0, footZ - 0.9f);
        p.talkPoint = tp;
        p.talkDistance = 1.9f;

        // the questions: a panel at the foot of the bed (low, so you still see the face), always turned to you
        Transform qp = new GameObject("Questions").transform;
        qp.SetParent(root, false);
        // fixed in front of the foot of the bed, tilted up a little – it never turns into the bed
        qp.localPosition = new Vector3(x, 1.2f, footZ - 0.4f);
        qp.localRotation = Quaternion.Euler(15f, 0f, 0f);
        Material qMat = Mat("QuestionButton", new Color(0.15f, 0.42f, 0.5f));
        Prim(PrimitiveType.Cube, "Bg", qp, new Vector3(0, 0, 0.03f), new Vector3(0.98f, 0.7f, 0.02f), Mat("QuestionPanel", new Color(0.1f, 0.12f, 0.14f)));
        string[] labels = { "Say hello", "How old\nare you?", "What is\nyour job?", "Tell me about\nyour family" };
        for (int i = 0; i < 4; i++)
        {
            Vector3 bp = new Vector3((i % 2 == 0 ? -0.23f : 0.23f), i < 2 ? 0.16f : -0.16f, 0);
            MenuButton b = MakeMenuButton(qp, keys[i], bp, labels[i], qMat, MenuButton.Action.Custom, null, 0.42f);
            b.normalColor = new Color(0.15f, 0.42f, 0.5f);
            b.hoverColor = new Color(0.3f, 0.75f, 0.85f);
            p.buttons[i] = b;
        }
        p.questionPanel = qp.gameObject;

        // "walk closer" sign while you are too far away
        Transform hint = new GameObject("WalkCloser").transform;
        hint.SetParent(root, false);
        hint.localPosition = new Vector3(x, 1.75f, footZ - 0.1f);
        hint.gameObject.AddComponent<FacePlayer>().speed = 6f;
        Prim(PrimitiveType.Quad, "Bg", hint, new Vector3(0, 0, 0.01f), new Vector3(1.1f, 0.24f, 1f), TransparentMat("HintBg", new Color(0.05f, 0.25f, 0.35f, 0.75f)));
        Text("Text", hint, Vector3.zero, new Vector2(1.05f, 0.2f), "Walk over to talk to <b>" + name + "</b>", Color.white, 0.6f);
        p.farHint = hint.gameObject;

        // choice (only after the alarm): big red button above the foot of the bed
        Transform cp = new GameObject("Choose").transform;
        cp.SetParent(root, false);
        cp.localPosition = new Vector3(x, 1.75f, footZ - 0.1f);
        cp.gameObject.AddComponent<FacePlayer>().speed = 6f;
        MenuButton choose = MakeMenuButton(cp, "Give", Vector3.zero, "Give the last dose\nto <b>" + name + "</b>", Mat("ChooseButton", new Color(0.65f, 0.1f, 0.08f)), MenuButton.Action.Custom, null, 0.8f);
        choose.normalColor = new Color(0.65f, 0.1f, 0.08f);
        choose.hoverColor = new Color(0.95f, 0.3f, 0.2f);
        p.chooseButton = choose;
        p.choosePanel = cp.gameObject;
        return p;
    }

    /// Rocketbox person with a Talker: idle/talk animation, voice and a subtitle plate above the head.
    static Talker Character(Transform parent, string name, string model, Vector3 pos, float yaw, bool sitting, string controllerFile)
    {
        Transform person = new GameObject(name).transform;
        person.SetParent(parent, false);
        person.localPosition = pos;
        person.localRotation = Quaternion.Euler(0, yaw, 0);
        Talker t = person.gameObject.AddComponent<Talker>();
        t.displayName = name;

        GameObject prefab = PersonModel(model);
        AnimationClip idle = ClipAt(AnimDir + (sitting ? "NPC_Sitting.fbx" : "NPC_Idle.fbx"));
        AnimationClip talk = ClipAt(AnimDir + (sitting ? "NPC_SittingTalking.fbx" : "NPC_Talking.fbx"));
        float headY = sitting ? 0.9f : 1.75f;
        if (prefab != null && idle != null)
        {
            GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            m.transform.SetParent(person, false);
            Animator a = m.GetComponent<Animator>();
            a.applyRootMotion = false;
            if (sitting)
            {
                idle.SampleAnimation(m, 0f);
                Vector3 hips = person.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Hips).position);
                m.transform.localPosition = new Vector3(-hips.x, 0.14f - hips.y, -hips.z);
                Transform h = a.GetBoneTransform(HumanBodyBones.Head);
                if (h) headY = person.InverseTransformPoint(h.position).y + 0.1f - hips.y;
                a.Rebind();
                HipsLock hl = person.gameObject.AddComponent<HipsLock>();
                hl.animator = a;
                hl.target = new Vector3(0, 0.14f, 0);
            }
            a.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(AnimDir + controllerFile) ?? TalkController(controllerFile, idle, talk ?? idle, true);
            t.animator = a;
        }
        else
        {
            GameObject p = PlaceholderPerson(new System.Random(name.Length));
            p.transform.SetParent(person, false);
        }

        AudioSource voice = new GameObject("Voice").AddComponent<AudioSource>();
        voice.transform.SetParent(person, false);
        voice.transform.localPosition = Vector3.up * headY;
        voice.spatialBlend = 0.7f; voice.minDistance = 2f; voice.maxDistance = 25f; voice.playOnAwake = false;
        t.voice = voice;

        Transform plate = new GameObject("Subtitle").transform;
        plate.SetParent(person, false);
        plate.localPosition = Vector3.up * (sitting ? 1.35f : 2.2f);   // above the head
        plate.gameObject.AddComponent<FacePlayer>().speed = 10f;
        Prim(PrimitiveType.Quad, "Bg", plate, new Vector3(0, 0, 0.01f), new Vector3(1.7f, 0.5f, 1f), TransparentMat("SubtitleBg", new Color(0f, 0f, 0f, 0.6f)));
        Text("Name", plate, new Vector3(0, 0.2f, 0), new Vector2(1.6f, 0.08f), "<b>" + name + "</b>", new Color(1f, 0.85f, 0.5f), 0.45f);
        t.subtitle = Text("Text", plate, new Vector3(0, -0.04f, 0), new Vector2(1.6f, 0.38f), "", Color.white, 0.6f);
        t.subtitlePlate = plate.gameObject;
        return t;
    }
}
