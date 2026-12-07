using Google.XR.Cardboard;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Starts Cardboard (like the sample CardboardStartup) and handles the gear (scan viewer QR code) and close buttons.
/// The plugin's own gear check only looks at the first touch slot, which on iOS is often not the new touch –
/// so the gear sometimes doesn't react. Here every touch that starts in (or near) the gear button counts.
/// Does nothing in the Unity editor (no Cardboard loader there).
/// </summary>
public class CardboardBoot : MonoBehaviour
{
    static float lastScan = -10f;

    /// Opens the Cardboard QR-code scanner (also used by the "Scan viewer" button in the settings menu).
    public static void ScanViewer()
    {
#if !UNITY_EDITOR
        if (Time.unscaledTime - lastScan < 2f) return;   // one tap, one scanner
        lastScan = Time.unscaledTime;
        Api.ScanDeviceParams();
#else
        Debug.Log("[Ethics] Scan viewer QR code (only on the phone)");
#endif
    }

    /// The DPI calibration (ruler) scenes that run before the game keep their own camera alive across scene loads.
    /// That camera is not part of the VR rig but is also tagged MainCamera, so Camera.main could return it and the
    /// game's interactions (teleport, chalkboard tiles, ...) would use the wrong camera. Switch off such leftover
    /// cameras and audio listeners here – only the components, so the calibration plugin's scripts keep working.
    void Awake()
    {
        foreach (Camera c in Camera.allCameras)
            if (c.gameObject.scene.name == "DontDestroyOnLoad") c.enabled = false;
        foreach (AudioListener l in FindObjectsByType<AudioListener>())
            if (l.gameObject.scene.name == "DontDestroyOnLoad") l.enabled = false;
    }

#if !UNITY_EDITOR
    void Start()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.brightness = 1.0f;
        if (!Api.HasDeviceParams())
            ScanViewer();
    }

    void Update()
    {
        if (Api.IsGearButtonPressed || TouchStartedIn(Widget.GearButtonRect)) ScanViewer();
        if (Api.IsCloseButtonPressed || TouchStartedIn(Widget.CloseButtonRect)) Application.Quit();
        if (Api.IsTriggerHeldPressed) Api.Recenter();
        if (Api.HasNewDeviceParams()) Api.ReloadDeviceParams();
        Api.UpdateScreenParams();
    }

    static bool TouchStartedIn(RectInt r)
    {
        Touchscreen ts = Touchscreen.current;
        if (ts == null) return false;
        int pad = Mathf.RoundToInt(r.width * 0.6f);   // generous: the button is small
        RectInt big = new RectInt(r.x - pad, r.y - pad, r.width + 2 * pad, r.height + 2 * pad);
        foreach (var t in ts.touches)
            if (t.press.wasPressedThisFrame && big.Contains(Vector2Int.RoundToInt(t.position.ReadValue())))
                return true;
        return false;
    }
#endif
}
