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
    static readonly string[] PhilosopherTextsFi =
    {
        "<b>Philippa Foot (1920–2010), Iso-Britannia</b>\n" +
        "Hän keksi raitiovaunuongelman vuonna 1967. Hän kysyi: miksi tuntuu hyväksyttävältä, että karanneen raitiovaunun kuljettaja ohjaa sen niin, että se tappaa yhden ihmisen viiden sijaan – " +
        "mutta ei hyväksyttävältä, että kirurgi tappaa yhden terveen potilaan ja pelastaa hänen elimillään viisi muuta?\n" +
        "Hänen vastauksensa: velvollisuutemme <b>olla vahingoittamatta</b> muita on vahvempi kuin velvollisuutemme auttaa heitä. Kuljettaja tappaa joka tapauksessa jonkun, joten hänen pitäisi tappaa vähemmän ihmisiä. " +
        "Kirurgi taas vahingoittaisi jotakuta vain auttaakseen muita – eikä se ole sallittua.",

        "<b>Judith Jarvis Thomson (1929–2020), Yhdysvallat</b>\n" +
        "Hän antoi raitiovaunuongelmalle sen nimen ja keksi siitä uusia versioita: sivullinen, joka seisoo vivun vieressä, sekä painava mies sillalla, jonka voisi työntää raitiovaunun eteen pysäyttämään sen. " +
        "Useimmat vetäisivät vipua mutta eivät työntäisi miestä – vaikka molemmissa on kyse yhdestä elämästä viittä vastaan.\n" +
        "Thomsonin mielestä ero on siinä, <b>miten</b> vahinko tapahtuu: olemassa olevan vaaran kääntäminen muualle ei ole sama asia kuin ihmisen käyttäminen välineenä. " +
        "Myöhemmin hän alkoi jopa epäillä, saako sivullinen vetää vipua lainkaan.",

        "<b>Immanuel Kant (1724–1804), Saksa</b>\n" +
        "Kantin mukaan jotkin teot ovat vääriä sinänsä – riippumatta siitä, kuinka hyviä niiden seuraukset ovat. Jokaisella ihmisellä on <b>ihmisarvo</b>, eikä ketään saa koskaan käyttää pelkkänä välineenä. " +
        "Ihmishenkiä ei voi vain laskea yhteen ja verrata kuin numeroita.\n" +
        "Monet Kantin seuraajat sanovatkin, ettei yhtä ihmistä saa tappaa muiden pelastamiseksi – varsinkaan työntämällä ketään. " +
        "Siitä, onko jo vivun vetäminen ihmisen 'käyttämistä', väitellään yhä.",

        "<b>Jeremy Bentham (1748–1832) ja John Stuart Mill (1806–1873), Iso-Britannia</b>\n" +
        "He perustivat <b>utilitarismin</b>: oikea teko on se, joka tuottaa suurimman onnellisuuden mahdollisimman monelle ihmiselle. Vain seuraukset ratkaisevat.\n" +
        "Yksi kuolema on vähemmän paha kuin kaksi, joten vipua pitäisi vetää – ja tarkkaan ottaen pitäisi jopa työntää mies sillalta.\n" +
        "Kriitikoiden mukaan tämä jättää huomiotta ihmisten oikeudet, oikeudenmukaisuuden ja kysymyksen siitä, kuka on vastuussa tapahtuneesta.",
    };
    const string PhilosopherIntroFi =
        "Filosofit ovat väitelleet raitiovaunuongelmasta yli 50 vuotta – eikä vieläkään ole vastausta, josta kaikki olisivat samaa mieltä.\n\n" +
        "Katso nimeä ja napauta lukeaksesi, mitä hän ajatteli.\nKenen kanssa sinä olet samaa mieltä?";

    const string PhilosopherIntro =
        "Philosophers have argued about the trolley problem for more than 50 years – and there is still no answer that everybody agrees with.\n\n" +
        "Look at a name and tap to read what they thought.\nWhich of them would you agree with?";

    static void LearnMoreScreen(Transform player, MenuButton openButton)
    {
        InstructionOverlay o = InstructionScreen(player, "LearnMore", "Lue lisää aiheesta", "Learn more about this topic", PhilosopherIntroFi, PhilosopherIntro, openButton, false);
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
        pp.introFi = PhilosopherIntroFi;
        pp.textsFi = PhilosopherTextsFi;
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
        if (ok) Localize(ok, "Sulje", "Close");
    }
}
