using UnityEditor;
using UnityEngine;

/// <summary>
/// Quaternius Stylized Nature MegaKit (Assets/Nature/MegaKit): textures limited to 1024 px for the phone,
/// leaves, grass and flowers rendered as cut-out (alpha test), no animation import.
/// </summary>
public class NatureImport : AssetPostprocessor
{
    const string Dir = "Assets/Nature/MegaKit/";

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Ethics/Textures/"))   // e.g. the chalkboard: keep it phone-friendly
        {
            ((TextureImporter)assetImporter).maxTextureSize = 2048;
            return;
        }
        if (!assetPath.StartsWith(Dir)) return;
        var imp = (TextureImporter)assetImporter;
        imp.maxTextureSize = 1024;
        if (assetPath.EndsWith("_Normal.png")) imp.textureType = TextureImporterType.NormalMap;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = true;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var imp = (ModelImporter)assetImporter;
        imp.importAnimation = false;
        imp.animationType = ModelImporterAnimationType.None;
        imp.importCameras = false;
        imp.importLights = false;
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.materialLocation = ModelImporterMaterialLocation.InPrefab;
        imp.materialSearch = ModelImporterMaterialSearch.Everywhere;
        imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
    }

    void OnPostprocessMaterial(Material m)
    {
        if (!assetPath.StartsWith(Dir)) return;
        string n = m.name.ToLowerInvariant();
        bool cutout = n.Contains("leaf") || n.Contains("leaves") || n.Contains("grass") || n.Contains("flower") || n.Contains("fern") || n.Contains("plant") || n.Contains("bush");
        // find a texture of the same kind in the kit if the FBX lost the link
        if (m.mainTexture == null)
        {
            string guess = n.Contains("pine") ? "Leaf_Pine" : n.Contains("twisted") ? "Leaves_TwistedTree" : n.Contains("leav") || n.Contains("leaf") ? "Leaves_NormalTree"
                         : n.Contains("bark") ? "Bark_NormalTree" : n.Contains("rock") || n.Contains("pebble") ? "Rocks_Diffuse" : n.Contains("grass") ? "Grass"
                         : n.Contains("flower") ? "Flowers" : null;
            if (guess != null) m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Textures/" + guess + ".png");
        }
        m.SetFloat("_Glossiness", 0.1f);
        if (cutout)
        {
            m.SetFloat("_Mode", 1f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.SetFloat("_Cutoff", 0.45f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = 2450;
            m.doubleSidedGI = true;
        }
    }
}
