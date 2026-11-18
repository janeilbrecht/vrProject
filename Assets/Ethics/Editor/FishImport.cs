using UnityEditor;
using UnityEngine;

/// <summary>Quaternius fish (Assets/Ethics/FishModels): legacy looping swim animation, no extra materials.</summary>
public class FishImport : AssetPostprocessor
{
    const string Dir = "Assets/Ethics/FishModels/";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var imp = (ModelImporter)assetImporter;
        imp.animationType = ModelImporterAnimationType.Legacy;
        imp.importCameras = false;
        imp.importLights = false;
        imp.importBlendShapes = false;
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(Dir)) return;
        var imp = (ModelImporter)assetImporter;
        var clips = imp.defaultClipAnimations;
        foreach (var c in clips) { c.loopTime = true; c.wrapMode = WrapMode.Loop; }
        imp.clipAnimations = clips;
    }
}
