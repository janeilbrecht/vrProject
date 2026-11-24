using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>The old fisher who rows up when the lake is half empty and warns you (FishingGame / OldFisher).</summary>
public static partial class EthicsSceneBuilder
{
    static readonly string[] OldFisherLines =
    {
        "Hey there, young one. Hold on a moment.",
        "I've been fishing on this lake for sixty years. Look down into the water. Half of the fish are already gone.",
        "A lake like this needs many years to grow back – and if you keep taking this many, soon it won't recover at all.",
        "Then nobody will catch anything here ever again. Not you, not your children.",
        "Forget about that prize. Think about the lake. Think about the ones who come after you.",
    };

    static readonly string[] OldFisherLinesFi =
    {
        "Hei sinä, nuori kalastaja. Odota hetki.",
        "Olen kalastanut tällä järvellä kuusikymmentä vuotta. Katso veteen. Puolet kaloista on jo poissa.",
        "Tällaisen järven toipuminen kestää monta vuotta – ja jos otat edelleen näin paljon, se ei pian toivu ollenkaan.",
        "Silloin kukaan ei saa täältä enää koskaan mitään. Et sinä, eivätkä lapsesi.",
        "Unohda se palkinto. Ajattele järveä. Ajattele niitä, jotka tulevat sinun jälkeesi.",
    };

    static OldFisher OldFisherVisit(Transform env, Material lineMat)
    {
        Vector3 head = new Vector3(0, BoatSeatY + 0.85f, RearSeatZ);
        // he stops on your right, his boat parallel to yours
        Transform root = new GameObject("Old fisher boat").transform;
        root.SetParent(env, false);
        root.SetPositionAndRotation(new Vector3(2.7f, 0, 0.2f), Quaternion.Euler(0, 195f, 0));
        Transform boat = KenneyBoat(root, "Boat (old fisher)", Vector3.zero, Quaternion.identity, true, out Transform crate);
        boat.localPosition = Vector3.zero; boat.localRotation = Quaternion.identity;   // KenneyBoat places in world space
        Prim(PrimitiveType.Cube, "TackleBox", boat, new Vector3(0, BoatSeatY + 0.08f, RearSeatZ), new Vector3(0.5f, 0.16f, 0.3f), Mat("TackleBoxOld", new Color(0.45f, 0.3f, 0.15f)));
        float boxTop = BoatSeatY + 0.16f;

        Transform person = new GameObject("Old fisher").transform;
        person.SetParent(boat, false);
        person.localPosition = new Vector3(0, 0, RearSeatZ);
        Vector3 toYou = head - person.position; toYou.y = 0f;
        person.rotation = Quaternion.LookRotation(toYou);   // turned towards you

        OldFisher of = new GameObject("OldFisherVisit").AddComponent<OldFisher>();
        of.boat = root;
        of.lines = OldFisherLines;
        of.linesFi = OldFisherLinesFi;

        GameObject model = PersonModel("Male_Adult_14");
        AnimationClip sit = ClipAt(AnimDir + "NPC_Sitting.fbx"), talk = ClipAt(AnimDir + "NPC_SittingTalking.fbx");
        if (model != null && sit != null)
        {
            GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(model);
            m.transform.SetParent(person, false);
            Animator a = m.GetComponent<Animator>();
            sit.SampleAnimation(m, 0f);
            Vector3 hips = person.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.Hips).position);
            m.transform.localPosition = new Vector3(-hips.x, boxTop + 0.09f - hips.y, -hips.z + 0.05f);
            HipsLock hl = person.gameObject.AddComponent<HipsLock>();
            hl.animator = a;
            hl.target = new Vector3(0, boxTop + 0.09f, 0.05f);
            a.Rebind();
            a.applyRootMotion = false;
            a.runtimeAnimatorController = TalkController("OldFisher.controller", sit, talk ?? sit, true);
            of.animator = a;
            // a fisherman's hat
            Transform h = a.GetBoneTransform(HumanBodyBones.Head);
            if (h != null)
            {
                Transform hat = new GameObject("Hat").transform;
                hat.SetParent(h, false);
                hat.localScale = Vector3.one / h.lossyScale.x;
                hat.position = h.position + Vector3.up * 0.15f;
                hat.rotation = person.rotation;
                Material felt = Mat("HatFelt", new Color(0.3f, 0.32f, 0.22f));
                Prim(PrimitiveType.Cylinder, "Brim", hat, Vector3.zero, new Vector3(0.34f, 0.006f, 0.34f), felt);
                Prim(PrimitiveType.Cylinder, "Crown", hat, new Vector3(0, 0.05f, 0), new Vector3(0.2f, 0.05f, 0.2f), felt);
            }
        }
        else
        {
            GameObject p = PlaceholderPerson(new System.Random(9));
            p.transform.SetParent(person, false);
            p.transform.localPosition = new Vector3(0, BoatFloorY, 0);
        }

        AudioSource voice = new GameObject("Voice").AddComponent<AudioSource>();
        voice.transform.SetParent(person, false);
        voice.transform.localPosition = Vector3.up * 1.0f;
        voice.spatialBlend = 0.6f; voice.minDistance = 4f; voice.maxDistance = 40f; voice.playOnAwake = false; voice.volume = 1f;
        voice.clip = FindAudio("Voices/OldFisher_Warning");
        of.voice = voice;

        // subtitle on a dark plate above his head, always turned towards you
        Transform plate = new GameObject("Subtitle").transform;
        plate.SetParent(root, false);
        plate.localPosition = new Vector3(0, 1.85f, RearSeatZ);
        plate.gameObject.AddComponent<FacePlayer>().speed = 20f;
        Prim(PrimitiveType.Quad, "Bg", plate, new Vector3(0, 0, 0.01f), new Vector3(2.3f, 0.62f, 1f), TransparentMat("SubtitleBg", new Color(0f, 0f, 0f, 0.55f)), rot: Quaternion.identity);
        of.subtitlePlate = plate.gameObject;
        TextMeshPro sub = Text("Text", plate, Vector3.zero, new Vector2(2.15f, 0.55f), "", Color.white, 0.9f);
        of.subtitle = sub;
        return of;
    }

    /// Animator controller with "Sit" and "Talk" states, switched by the bool "Talking".
    static RuntimeAnimatorController TalkController(string file, AnimationClip idle, AnimationClip talk, bool allowDelete)
    {
        string path = AnimDir + file;
        if (allowDelete) AssetDatabase.DeleteAsset(path);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Talking", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sTalk = sm.AddState("Talk"); sTalk.motion = talk;
        sm.defaultState = sIdle;
        var t1 = sIdle.AddTransition(sTalk); t1.hasExitTime = false; t1.duration = 0.4f; t1.AddCondition(AnimatorConditionMode.If, 0, "Talking");
        var t2 = sTalk.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0.5f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Talking");
        return ctrl;
    }
}
