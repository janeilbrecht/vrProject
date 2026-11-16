using UnityEngine;

public class PerformanceSettings : MonoBehaviour
{
    void Awake()
    {
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 120;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        // Optional: lower render resolution for better performance
        // UnityEngine.XR.XRSettings.eyeTextureResolutionScale = 0.7f;
    }
}