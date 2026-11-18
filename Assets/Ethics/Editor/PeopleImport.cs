using UnityEditor;
using UnityEngine;

/// <summary>
/// Import settings for the Rocketbox avatars in Assets/Ethics/People and the Mixamo clips in Assets/Ethics/Animations.
/// Based on Rocketbox's FixRocketboxMaxImport, but makes the avatars Humanoid (so Mixamo animations work),
/// and limits textures to 1024 px (the exported avatars have a single ~7-10k triangle mesh, fine for the phone).
/// </summary>
public class PeopleImport : AssetPostprocessor
{
    const string PeopleDir = "Assets/Ethics/People/";
    const string AnimDir = "Assets/Ethics/Animations/";

    bool IsPeople => assetPath.StartsWith(PeopleDir);
    bool IsAnim => assetPath.StartsWith(AnimDir);

    void OnPreprocessModel()
    {
        var imp = (ModelImporter)assetImporter;
        if (IsPeople)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
            imp.importBlendShapes = false;
        }
        else if (IsAnim)
        {
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
        }
    }

    void OnPreprocessAnimation()
    {
        if (!IsAnim) return;
        var imp = (ModelImporter)assetImporter;
        string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
        bool loop = !(file.Contains("StandUp") || file.Contains("FishingCast"));   // one-shot motions; everything else loops (Terrified too)
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips)
        {
            c.name = file;
            c.loopTime = loop;
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.keepOriginalPositionY = true;
            // walking: keep forward motion as root motion (it is discarded, so the character walks in place);
            // other clips: bake everything into the pose
            c.lockRootPositionXZ = !file.Contains("Walk");
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
    }

    void OnPreprocessTexture()
    {
        if (!IsPeople) return;
        var t = (TextureImporter)assetImporter;
        t.maxTextureSize = 1024;
        if (assetPath.ToLower().Contains("normal"))
        {
            t.textureType = TextureImporterType.NormalMap;
            t.convertToNormalmap = false;
        }
    }

    void OnPostprocessMaterial(Material material)
    {
        if (!IsPeople) return;
        material.color = Color.white;
        if (material.HasProperty("_Mode") && material.GetFloat("_Mode") == 3f)
            material.SetFloat("_Mode", 2f);
    }

    void OnPostprocessModel(GameObject g)
    {
        if (!IsPeople) return;
        if (g.transform.Find("Bip02") != null) RenameBip(g.transform);
    }

    static void RenameBip(Transform t)
    {
        t.name = t.name.Replace("Bip02", "Bip01");
        foreach (Transform c in t) RenameBip(c);
    }
}
