using UnityEngine;

/// <summary>
/// Fishing 2 classroom: chalk tile that chooses the game mode (ethical / free) before you pick a place.
/// The chosen one is outlined; GameSettings.FishingFreeMode is read by the fishing game.
/// </summary>
public class FishingModeSwitch : Interactive
{
    public bool free;
    public Renderer face;
    public GameObject selectedMark;
    public Color normalColor = Color.white, hoverColor = Color.white;

    static event System.Action Changed;
    Material mat;

    void Start()
    {
        if (face) { mat = face.material; mat.color = normalColor; }
        Changed += Refresh;
        Refresh();
    }

    void OnDestroy() => Changed -= Refresh;

    void Refresh() { if (selectedMark) selectedMark.SetActive(GameSettings.FishingFreeMode == free); }

    void Update()
    {
        if (mat) mat.color = Color.Lerp(mat.color, CameraInteract.selected == this ? hoverColor : normalColor, 12f * Time.deltaTime);
    }

    public new void Interact()
    {
        GameSettings.FishingFreeMode = free;
        Changed?.Invoke();
    }
}
