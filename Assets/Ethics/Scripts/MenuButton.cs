using UnityEngine;
using TMPro;

/// <summary>
/// Button of the floating menu behind the player (look at it + tap).
/// </summary>
public class MenuButton : Interactive
{
    public enum Action { LoadScene, ToggleSettings, VolumeDown, VolumeUp, Custom, ScanViewer }

    public Action action;
    public string targetScene;
    public GameObject settingsPanel;     // ToggleSettings
    public TMP_Text volumeLabel;         // VolumeDown / VolumeUp
    public Renderer face;
    public Color normalColor = new Color(0.2f, 0.3f, 0.5f);
    public Color hoverColor = new Color(0.35f, 0.7f, 1f);
    public float hoverScale = 1.08f;
    [System.NonSerialized] public System.Action onPress;   // Custom (set from code)

    Material mat;
    Vector3 baseScale;

    void Start()
    {
        baseScale = transform.localScale;
        if (face) { mat = face.material; mat.color = normalColor; }
        UpdateLabel();
    }

    void Update()
    {
        bool hover = CameraInteract.selected == this;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (hover ? hoverScale : 1f), 12f * Time.deltaTime);
        if (mat) mat.color = Color.Lerp(mat.color, hover ? hoverColor : normalColor, 12f * Time.deltaTime);
    }

    public new void Interact()
    {
        switch (action)
        {
            case Action.LoadScene:
                if (!string.IsNullOrEmpty(targetScene) && !FadeScreen.IsBusy) FadeScreen.LoadScene(targetScene);
                break;
            case Action.ToggleSettings:
                if (settingsPanel) settingsPanel.SetActive(!settingsPanel.activeSelf);
                break;
            case Action.VolumeDown: VolumeSettings.Change(-0.1f); UpdateLabel(); break;
            case Action.VolumeUp: VolumeSettings.Change(0.1f); UpdateLabel(); break;
            case Action.Custom: onPress?.Invoke(); break;
            case Action.ScanViewer: CardboardBoot.ScanViewer(); break;
        }
    }

    void UpdateLabel()
    {
        if (volumeLabel) volumeLabel.text = Loc.T("Ääni\n", "Volume\n") + Mathf.RoundToInt(VolumeSettings.Volume * 100f) + " %";
    }
}
