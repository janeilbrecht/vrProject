using TMPro;
using UnityEngine;

/// <summary>"Learn more" screen: one button per philosopher; tapping shows a short summary of what they thought.</summary>
public class PhilosopherPanel : MonoBehaviour
{
    public MenuButton[] buttons;
    [TextArea] public string[] texts;
    [TextArea] public string[] textsFi;
    public TMP_Text body;
    public InstructionOverlay overlay;
    [TextArea] public string intro;
    [TextArea] public string introFi;
    public Color normal = new Color(0.2f, 0.3f, 0.5f), selected = new Color(0.85f, 0.45f, 0.15f);

    void Awake()
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            int k = i;
            buttons[i].onPress = () => Show(k);
        }
    }

    void Start()   // after InstructionOverlay.Awake, which also sets the open button
    {
        if (overlay && overlay.openButton)
        {
            MenuButton open = overlay.openButton;
            // reset to the intro text every time the screen is opened
            open.onPress = () => { Show(-1); overlay.Open(); };
        }
    }

    void Show(int k)
    {
        if (body) body.text = k < 0 ? Loc.T(introFi, intro) : Loc.T(textsFi[k], texts[k]);
        for (int i = 0; i < buttons.Length; i++) buttons[i].normalColor = i == k ? selected : normal;
        if (k >= 0) Debug.Log("[Ethics] Learn more: " + buttons[k].name);
    }
}
