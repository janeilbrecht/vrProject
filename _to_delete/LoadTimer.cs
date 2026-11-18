using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Diagnostics only (delete when done): shows a small yellow status text in the lower part of the view
/// and logs scene loads + frames longer than 0.25 s ("[LoadTimer]" in the Xcode console).
/// Uses the old built-in TextMesh, not TextMeshPro, so it doesn't depend on TMP.
/// </summary>
public class LoadTimer : MonoBehaviour
{
    static float lastRealtime, sceneStart, worstFrame, worstShownUntil;
    static string lastHitch = "-";
    static TextMesh hud;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        var go = new GameObject("LoadTimer");
        DontDestroyOnLoad(go);
        go.AddComponent<LoadTimer>();
        SceneManager.sceneLoaded += (s, m) =>
        {
            sceneStart = Time.realtimeSinceStartup;
            Debug.Log($"[LoadTimer] {Time.realtimeSinceStartup:F2}s sceneLoaded {s.name}");
        };
    }

    public static void Mark(string what) =>
        Debug.Log($"[LoadTimer] {Time.realtimeSinceStartup:F2}s {what}");

    void Update()
    {
        float now = Time.realtimeSinceStartup;
        float dt = now - lastRealtime;
        if (lastRealtime > 0f && dt > 0.25f)
        {
            lastHitch = $"{dt:F1}s at t={now - sceneStart:F1}s";
            Debug.Log($"[LoadTimer] {now:F2}s HITCH {dt:F2}s in scene {SceneManager.GetActiveScene().name} (frame {Time.frameCount})");
        }
        if (dt > worstFrame || now > worstShownUntil) { worstFrame = dt; worstShownUntil = now + 2f; }
        lastRealtime = now;

        Camera cam = Camera.main;
        if (cam == null) return;
        if (hud == null || hud.transform.parent != cam.transform)
        {
            var h = new GameObject("DebugHUD");
            h.transform.SetParent(cam.transform, false);
            h.transform.localPosition = new Vector3(0f, -0.28f, 1.2f);
            hud = h.AddComponent<TextMesh>();
            hud.characterSize = 0.012f;
            hud.fontSize = 48;
            hud.anchor = TextAnchor.MiddleCenter;
            hud.alignment = TextAlignment.Center;
            hud.color = Color.yellow;
            var r = h.GetComponent<MeshRenderer>();
            r.sharedMaterial = hud.font.material;
        }
        Vector3 e = cam.transform.eulerAngles;
        string sel = CameraInteract.selected ? CameraInteract.selected.name : "-";
        hud.text = $"{SceneManager.GetActiveScene().name}  t={now - sceneStart:F1}s  frame {Time.frameCount}\n" +
                   $"worst frame {worstFrame * 1000f:F0} ms   last hitch {lastHitch}\n" +
                   $"head yaw {e.y:F0}  pitch {e.x:F0}   looking at {sel}";
    }
}
