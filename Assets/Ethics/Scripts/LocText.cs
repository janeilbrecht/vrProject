using TMPro;
using UnityEngine;

/// <summary>
/// Shows the Finnish or English version of a text. Texts that a script has changed at runtime
/// (anything that is neither the Finnish nor the English version) are left alone.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocText : MonoBehaviour
{
    [TextArea] public string fi;
    [TextArea] public string en;
    TMP_Text t;

    void Awake()
    {
        t = GetComponent<TMP_Text>();
        Apply();
        Loc.Changed += Apply;
    }

    void OnDestroy() => Loc.Changed -= Apply;

    void Apply()
    {
        if (!t) return;
        if (t.text == fi || t.text == en || string.IsNullOrEmpty(t.text)) t.text = Loc.English ? en : fi;
    }
}
