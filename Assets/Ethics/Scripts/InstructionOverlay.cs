using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Full-view instruction screen: the world disappears into a dark, foggy grey and only the text panel is left.
/// Opens in front of you; "OK" closes it again. Can open by itself the first time a scene is entered.
/// The panel is on its own layer (UI), and while it is open the camera only renders that layer.
/// </summary>
public class InstructionOverlay : MonoBehaviour
{
    public GameObject panel;
    public Camera cam;
    public MenuButton okButton;
    public MenuButton openButton;          // optional "Instructions" button in the scene
    public bool openOnFirstVisit = true;
    public string key = "Instructions";
    public float distance = 2.2f;
    public Color background = new Color(0.07f, 0.07f, 0.08f);

    public static bool IsOpen { get; private set; }
    static readonly HashSet<string> seen = new HashSet<string>();

    int oldMask;
    CameraClearFlags oldFlags;
    Color oldColor;
    bool oldFog;
    readonly List<Collider> disabled = new List<Collider>();

    void Awake()
    {
        IsOpen = false;
        panel.SetActive(false);
        okButton.onPress = Close;
        if (openButton) openButton.onPress = Open;
    }

    IEnumerator Start()
    {
        if (!openOnFirstVisit || seen.Contains(key)) yield break;
        seen.Add(key);
        IsOpen = true;                                   // the game waits already
        while (Time.timeSinceLevelLoad < 0.6f) yield return null;   // after the fade-in and the view reset
        Open();
    }

    public void Open()
    {
        if (panel.activeSelf) return;
        Vector3 f = cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        f.Normalize();
        // the panel moves with the player (e.g. inside the moving train in level 3), so it never gets left behind
        if (cam.transform.parent) panel.transform.SetParent(cam.transform.parent, true);
        panel.transform.position = cam.transform.position + f * distance;
        panel.transform.rotation = Quaternion.LookRotation(f);
        panel.SetActive(true);

        oldMask = cam.cullingMask; oldFlags = cam.clearFlags; oldColor = cam.backgroundColor; oldFog = RenderSettings.fog;
        cam.cullingMask = 1 << panel.layer;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        RenderSettings.fog = false;

        // nothing else can be selected while the instructions are shown
        disabled.Clear();
        foreach (var it in FindObjectsByType<Interactive>(FindObjectsInactive.Exclude))
        {
            if (it.transform.IsChildOf(panel.transform)) continue;
            Collider c = it.GetComponent<Collider>();
            if (c && c.enabled) { c.enabled = false; disabled.Add(c); }
        }
        IsOpen = true;
    }

    public void Close()
    {
        if (!panel.activeSelf) return;
        panel.SetActive(false);
        cam.cullingMask = oldMask; cam.clearFlags = oldFlags; cam.backgroundColor = oldColor; RenderSettings.fog = oldFog;
        foreach (var c in disabled) if (c) c.enabled = true;
        disabled.Clear();
        IsOpen = false;
    }
}
