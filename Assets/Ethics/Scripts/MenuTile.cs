using UnityEngine;

/// <summary>
/// A selectable tile in a 3x3 grid. Look at it and tap (Press mode) to load targetScene.
/// </summary>
public class MenuTile : Interactive
{
    public string targetScene;
    public int fishingMode = -1;          // fishing classroom: 0 = ethical mode, 1 = free mode
    public Renderer face;
    public Color normalColor = new Color(0.25f, 0.45f, 0.85f);
    public Color hoverColor = new Color(0.35f, 0.7f, 1f);
    public float hoverScale = 1.08f;

    Material mat;
    Vector3 baseScale;

    void Start()
    {
        baseScale = transform.localScale;
        mat = face.material;
        mat.color = normalColor;
    }

    void Update()
    {
        bool hover = CameraInteract.selected == this;
        transform.localScale = Vector3.Lerp(transform.localScale, baseScale * (hover ? hoverScale : 1f), 12f * Time.deltaTime);
        mat.color = Color.Lerp(mat.color, hover ? hoverColor : normalColor, 12f * Time.deltaTime);
    }

    public new void Interact()
    {
        if (string.IsNullOrEmpty(targetScene) || FadeScreen.IsBusy) return;
        if (fishingMode >= 0) GameSettings.FishingFreeMode = fishingMode == 1;
        FadeScreen.LoadScene(targetScene);
    }
}
