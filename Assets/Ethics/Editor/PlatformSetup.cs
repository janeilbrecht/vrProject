using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Keeps the Android DPI calibration (ruler scenes, Landscape Right) out of the iOS build and in the Android build:
/// when you switch platform, and as a check before every build.
/// </summary>
public class PlatformSetup : IActiveBuildTargetChanged, IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnActiveBuildTargetChanged(BuildTarget previousTarget, BuildTarget newTarget)
    {
        EthicsSceneBuilder.ApplyPlatform(newTarget);
        Debug.Log("[Ethics] Scenes and orientation set up for " + newTarget);
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        BuildTarget target = report.summary.platform;
        if (target != BuildTarget.Android && target != BuildTarget.iOS) return;
        bool scenesOk = EthicsSceneBuilder.PlatformScenesOk(target);
        EthicsSceneBuilder.ApplyPlatform(target);   // orientation is read later in the build, so this still counts
        if (!scenesOk)   // the scene list of this build was already taken, so it can only be fixed for the next one
            throw new BuildFailedException("[Ethics] The ruler (DPI calibration) scenes were not set up for " + target +
                                           ". They are fixed now – please start the build again.");
    }
}
