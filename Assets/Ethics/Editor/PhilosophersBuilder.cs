using TMPro;
using UnityEngine;

/// <summary>"Learn more about this topic": four philosophers and what they thought about the trolley problem.</summary>
public static partial class EthicsSceneBuilder
{
    static readonly string[] PhilosopherNames = { "Philippa\nFoot", "Judith Jarvis\nThomson", "Immanuel\nKant", "Bentham\n& Mill" };
    static readonly string[] PhilosopherTexts =
    {
        "<b>Philippa Foot (1920–2010), United Kingdom</b>\n" +
        "She invented the trolley problem in 1967. She asked: why does it seem okay for the driver of a runaway tram to steer it so that it kills one person instead of five – " +
        "but not okay for a surgeon to kill one healthy patient and use his organs to save five others?\n" +
        "Her answer: our duty <b>not to harm</b> people is stronger than our duty to help them. The driver will kill somebody either way, so he should kill fewer people. " +
        "The surgeon would harm someone only in order to help others – and that is not allowed.",

        "<b>Judith Jarvis Thomson (1929–2020), USA</b>\n" +
        "She gave the trolley problem its name and invented new versions: a bystander standing at the lever, and a heavy man on a bridge whom you could push in front of the tram to stop it. " +
        "Most people would pull the lever but would not push the man – although it is one life against five both times.\n" +
        "Thomson thought the difference lies in <b>how</b> the harm happens: turning an existing danger away is not the same as using a person as a tool. " +
        "Later in her life she even doubted that a bystander is allowed to pull the lever at all.",

        "<b>Immanuel Kant (1724–1804), Germany</b>\n" +
        "For Kant some actions are wrong in themselves – no matter how good their results are. Every human being has <b>dignity</b> and must never be used merely as a means to an end. " +
        "Lives cannot simply be added up and compared like numbers.\n" +
        "Many Kantians therefore say you must not kill one person to save others – especially not by pushing someone. " +
        "Whether pulling a lever already counts as 'using' a person is still debated.",

        "<b>Jeremy Bentham (1748–1832) and John Stuart Mill (1806–1873), United Kingdom</b>\n" +
        "They founded <b>utilitarianism</b>: the right action is the one that leads to the greatest happiness for the greatest number of people. Only the consequences count.\n" +
        "One death is less bad than two, so you should pull the lever – and, strictly speaking, you should even push the man on the bridge.\n" +
        "Critics say this ignores people's rights, fairness and the question of who is responsible for what happens.",
    };
    const string PhilosopherIntro =
        "Philosophers have argued about the trolley problem for more than 50 years – and there is still no answer that everybody agrees with.\n\n" +
        "Look at a name and tap to read what they thought.\nWhich of them would you agree with?";

    static void LearnMoreScreen(Transform player, MenuButton openButton)
    {
        InstructionOverlay o = InstructionScreen(player, "LearnMore", "Learn more about this topic", PhilosopherIntro, openButton, false);
        Transform panel = o.panel.transform;
        TMP_Text body = null;
        foreach (var t in panel.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Body") body = t;
        // make room for a row of buttons under the title
        body.rectTransform.localPosition = new Vector3(0, -0.24f, 0);
        body.rectTransform.sizeDelta = new Vector2(2.6f, 0.86f);
        body.fontSizeMax = 0.85f;
        PhilosopherPanel pp = o.gameObject.AddComponent<PhilosopherPanel>();
        pp.body = body;
        pp.overlay = o;
        pp.intro = PhilosopherIntro;
        pp.texts = PhilosopherTexts;
        pp.buttons = new MenuButton[PhilosopherNames.Length];
        Material m = Mat("PhilosopherButton", new Color(0.2f, 0.3f, 0.5f));
        for (int i = 0; i < PhilosopherNames.Length; i++)
        {
            MenuButton b = MakeMenuButton(panel, PhilosopherNames[i].Replace("\n", " "), new Vector3(-0.99f + i * 0.66f, 0.38f, 0), PhilosopherNames[i], m, MenuButton.Action.Custom, null, 0.6f);
            b.normalColor = new Color(0.2f, 0.3f, 0.5f);
            b.hoverColor = new Color(0.35f, 0.7f, 1f);
            foreach (Transform x in b.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = UILayer;
            pp.buttons[i] = b;
        }
        TMP_Text ok = o.okButton.GetComponentInChildren<TMP_Text>();
        if (ok) ok.text = "Close";
    }
}
