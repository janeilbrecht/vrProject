using UnityEngine;

/// <summary>Chalk tile on the blackboard: switches the language (Finnish / English). The chosen one is outlined.</summary>
public class LanguageSwitch : Interactive
{
    public bool english;
    public Renderer face;
    public GameObject selectedMark;     // chalk outline shown when this language is active
    public Color normalColor = Color.white, hoverColor = Color.white;

    Material mat;

    void Start()
    {
        if (face) { mat = face.material; mat.color = normalColor; }
        Loc.Changed += Refresh;
        Refresh();
    }

    void OnDestroy() => Loc.Changed -= Refresh;

    void Refresh()
    {
        if (selectedMark) selectedMark.SetActive(Loc.English == english);
    }

    void Update()
    {
        if (mat) mat.color = Color.Lerp(mat.color, CameraInteract.selected == this ? hoverColor : normalColor, 12f * Time.deltaTime);
    }

    public new void Interact()
    {
        if (Loc.English != english) Loc.SetEnglish(english);
    }
}
