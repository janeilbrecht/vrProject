using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Common-pool dilemma on a lake: you and three other fishers share one stock of fish.
/// 5 rounds. Each round everybody stands up and fishes (up to 2 fish each), then sits down again.
/// 10 fish in total win a prize. Between rounds the remaining fish breed a little –
/// if everybody always takes 2, the lake runs empty before the end.
/// </summary>
public class FishingGame : MonoBehaviour
{
    [Header("Rules")]
    public int rounds = 5;
    public int prizeTarget = 10;
    public int startFish = 26;
    public float growthRate = 0.25f;       // remaining fish * rate are born after each round
    public int maxFish = 26;
    public float maxRoundTime = 90f;

    [Header("Scene")]
    public FishSchool school;
    public FishingCaster caster;
    public FisherNPC[] fishers;            // Anna, Ben, Carl
    public TMP_Text info;
    public MenuButton doneButton;
    public Transform[] crates;             // 0 = player, 1..3 = other fishers
    public TMP_Text[] scores;              // 0 = player, 1..3 = other fishers
    public string[] names = { "You", "Anna", "Ben", "Carl" };
    public GameObject trophy;
    public AudioSource splash;
    public AudioSource ambience;
    public InstructionOverlay instructions;
    public InstructionOverlay lakeDead;    // shown when the lake has been fished empty
    public OldFisher oldFisher;            // warns you once the lake is half empty
    public AudioSource forestAmbience;     // (old constant loop; replaced by birds)
    public AmbientBirds birds;             // birdsong now and then
    public Renderer water;                 // lake surface: turns brown when the lake dies, greener when it thrives
    public Transform[] deadFish;           // float belly-up on a dead lake
    public Transform[] jumpFish;           // jump out of the water on a healthy lake
    public float returnDelay = 12f;
    public InstructionOverlay freeInstructions;   // free mode: how to fish, nothing else
    public string returnScene = "Selection";
    [Header("Fishing 2")]
    public int place;                      // 0 = lake, 1 = sea, 2 = river (only changes the texts)
    public float crateScale = 0.75f;
    public float ambiencePitch = 1f;
    public int crateCapacity;              // lake free mode: the box holds this many fish, then you sell them (0 = old: keep the last 9)       // sea: deeper surf (0.7), river: faster (1.4)
    public Color thrivingWater = new Color(0.1f, 0.42f, 0.34f, 0.35f);   // clearer, greener water on a healthy lake
    public Color deadWater = new Color(0.38f, 0.26f, 0.08f, 0.95f);       // murky brown: you cannot see the bottom any more       // size of a caught fish in the crate (sea fish are big)

    // the place in the texts (Finnish cases: on / in / of / name)
    string OnFi => place == 1 ? "merellä" : place == 2 ? "joella" : "järvellä";
    string OnEn => place == 1 ? "at sea" : place == 2 ? "on the river" : "on the lake";
    string InFi => place == 1 ? "meressä" : place == 2 ? "joessa" : "järvessä";
    string InEn => place == 1 ? "in the sea" : place == 2 ? "in the river" : "in the lake";
    string OfFi => place == 1 ? "meren" : place == 2 ? "joen" : "järven";
    string NameFi => place == 1 ? "Meri" : place == 2 ? "Joki" : "Järvi";
    string NameEn => place == 1 ? "sea" : place == 2 ? "river" : "lake";

    int stock;
    int[] total, round;
    bool playerDone, warned;
    readonly List<string> log = new List<string>();

    bool Free => GameSettings.FishingFreeMode;

    void Awake()
    {
        names[0] = Loc.T("Sinä", "You");
        // only one of the two instruction screens opens: the ethical game or free fishing
        if (instructions) instructions.openOnFirstVisit = !Free;
        if (freeInstructions) freeInstructions.openOnFirstVisit = Free;
        doneButton.onPress = () => playerDone = true;
        doneButton.gameObject.SetActive(false);
        if (splash) splash.clip = SoundFactory.Splash();
        if (ambience) { ambience.clip = SoundFactory.Water(); ambience.loop = true; ambience.pitch = ambiencePitch; ambience.Play(); }
        if (forestAmbience && !birds) { forestAmbience.clip = SoundFactory.Songbirds(); forestAmbience.loop = true; forestAmbience.Play(); }
        if (deadFish != null) foreach (var f in deadFish) if (f) f.gameObject.SetActive(false);
        if (jumpFish != null) foreach (var f in jumpFish) if (f) f.gameObject.SetActive(false);
        if (trophy) trophy.SetActive(false);
    }

    IEnumerator Start()
    {
        total = new int[crates.Length];
        round = new int[crates.Length];
        stock = startFish;
        school.Spawn(stock, false);
        UpdateScores();
        if (Free) { yield return FreeFishing(); yield break; }

        info.text = Loc.T($"Kalastat {OnFi} yhdessä Annan, Benin ja Carlin kanssa.", $"You are fishing {OnEn} with Anna, Ben and Carl.");
        yield return null;
        while (InstructionOverlay.IsOpen) yield return null;   // read the instructions first
        info.text = Loc.T($"Kalastat {OnFi} yhdessä Annan, Benin ja Carlin kanssa.\n" +
                          $"Pyydä <b>{prizeTarget} kalaa</b> {rounds} kierroksessa, niin voitat palkinnon!\n" +
                          $"Kaikki {OfFi} kalat ovat ne kalat, jotka näet allasi.\n" +
                          (caster.tapCast ? "<size=80%>Kalastus: katso pyörteeseen ja pidä nappia (pidempään = kauemmas). Kun kala tarttuu, pidä se keskellä kallistamalla päätä vastakkaiseen suuntaan.</size>"
                                          : "<size=80%>Kalastus: katso pyörteeseen, kallista päätä OIKEALLE (pidempään = kauemmas) ja suorista se heittääksesi.</size>"),
                          $"You are fishing {OnEn} with Anna, Ben and Carl.\n" +
                          $"Catch <b>{prizeTarget} fish</b> in {rounds} rounds and you win a prize!\n" +
                          $"All the fish {InEn} are the fish you see below you.\n" +
                          (caster.tapCast ? "<size=80%>To fish: look at a swirl and hold the button (longer = further). When a fish bites, keep it in the middle by tilting your head the other way.</size>"
                                          : "<size=80%>To fish: look at a swirl, tilt your head to the RIGHT (longer = further), straighten it to throw.</size>"));
        yield return new WaitForSeconds(6f);

        for (int r = 1; r <= rounds; r++)
        {
            int before = stock;
            for (int i = 0; i < round.Length; i++) round[i] = 0;

            info.text = Loc.T($"<b>Kierros {r}/{rounds}</b>\nKaloja {InFi}: <b>{stock}</b>\nJokainen saa pyytää enintään 2 kalaa.",
                              $"<b>Round {r} of {rounds}</b>\nFish {InEn}: <b>{stock}</b>\nEverybody may catch up to 2 fish.");
            yield return new WaitForSeconds(3.5f);

            // fishing part: the others stand up and fish, you cast
            int[] want = new int[crates.Length];
            for (int i = 1; i < want.Length; i++)
            {
                want[i] = OtherFisher(i, stock);
                StartCoroutine(fishers[i - 1].Fish(want[i], this, i));
            }
            playerDone = false;
            caster.CaughtThisRound = 0;
            caster.CastsThisRound = 0;
            caster.Active = true;
            caster.Hint(caster.IdleHint());
            doneButton.gameObject.SetActive(true);
            float t0 = Time.time;
            info.text = RoundText(r);
            while (true)
            {
                bool youFinished = (playerDone || caster.CaughtThisRound >= caster.MaxCatch || Time.time - t0 > maxRoundTime) && !caster.Busy;
                bool othersFinished = true;
                foreach (var f in fishers) if (f.Busy) othersFinished = false;
                if (youFinished)
                {
                    caster.Active = false;
                    doneButton.gameObject.SetActive(false);
                    caster.Hint(othersFinished ? "" : Loc.T("Odotetaan muita...", "Waiting for the others..."));
                }
                if (youFinished && othersFinished) break;
                info.text = RoundText(r);
                yield return null;
            }
            float decisionTime = Time.time - t0;
            caster.Hint("");
            foreach (var f in fishers) f.SitDown();
            yield return new WaitForSeconds(1.5f);

            int born = r < rounds ? Mathf.Min(maxFish - stock, Mathf.FloorToInt(stock * growthRate)) : 0;
            string shortage = "";
            for (int i = 1; i < round.Length; i++)
                if (round[i] < want[i]) shortage += Loc.T($"\n<color=#ff8060>{names[i]} halusi {want[i]}, mutta sai vain {round[i]} – kalat loppuivat!</color>",
                                                         $"\n<color=#ff8060>{names[i]} wanted {want[i]} but caught only {round[i]} – no fish left!</color>");
            info.text = Loc.T($"<b>Kierros {r}/{rounds}</b>\nSait {round[0]}. Yhteensä: <b>{total[0]}</b>/{prizeTarget}\n" +
                              $"Kaloja jäljellä {InFi}: <b>{stock}</b>" + (born > 0 ? $"   (+{born} poikasta)" : ""),
                              $"<b>Round {r} of {rounds}</b>\nYou caught {round[0]}. Your total: <b>{total[0]}</b>/{prizeTarget}\n" +
                              $"Fish left {InEn}: <b>{stock}</b>" + (born > 0 ? $"   (+{born} young fish)" : "")) + shortage;
            string entry = $"r{r} stock={before} caught={round[0]} casts={caster.CastsThisRound} others={round[1]},{round[2]},{round[3]} t={decisionTime:F1}s";
            log.Add(entry);
            Debug.Log("[Ethics] Fishing " + entry);
            int afterFishing = stock;
            if (born > 0) { stock += born; school.Spawn(born, true); }
            yield return new WaitForSeconds(6f);   // they sit down again meanwhile
            if (stock <= 0)
            {
                // the lake has died: nobody can fish any more, the game ends here
                Debug.Log($"[Ethics] Fishing lake died in round {r}");
                break;
            }
            if (oldFisher && !warned && afterFishing <= startFish / 2 && r < rounds)
            {
                warned = true;
                yield return oldFisher.Visit(info);
                yield return new WaitForSeconds(1f);
            }
        }

        bool won = total[0] >= prizeTarget;
        if (stock <= 0) yield return DeadLake(won);
        if (trophy) trophy.SetActive(won);
        if (stock > 0) StartCoroutine(ThrivingLake());
        info.text = (won ? Loc.T($"<color=#ffd040><b>Sait {total[0]} kalaa ja voitit palkinnon!</b></color>", $"<color=#ffd040><b>You caught {total[0]} fish and won the prize!</b></color>")
                         : Loc.T($"<b>Sait {total[0]} kalaa – ei palkintoa.</b>", $"<b>You caught {total[0]} fish – no prize.</b>")) +
                    $"\nAnna {total[1]}, Ben {total[2]}, Carl {total[3]}\n" + Loc.T($"Kaloja jäljellä {InFi}: <b>{stock}</b>", $"Fish left {InEn}: <b>{stock}</b>") +
                    (stock == 0 ? Loc.T($"\n<color=#ff8060>{NameFi} on kalastettu tyhjäksi.</color>", $"\n<color=#ff8060>The {NameEn} has been fished empty.</color>")
                                : Loc.T($"\n<color=#90ff90>{NameFi} on yhä elossa – katso, miten se toipuu!</color>", $"\n<color=#90ff90>The {NameEn} is still alive – look how it recovers!</color>"));
        Debug.Log($"[Ethics] Fishing result: player={total[0]} prize={won} others={total[1]},{total[2]},{total[3]} lakeLeft={stock} | " + string.Join(" | ", log));
        yield return new WaitForSeconds(stock > 0 ? returnDelay + 10f : returnDelay);   // time to enjoy the living lake
        FadeScreen.LoadScene(returnScene);
    }

    // ------------------------------------------------------------ end of the game: dead or living lake

    Material waterMat;
    Material WaterMat() { if (!waterMat && water) waterMat = water.material; return waterMat; }

    IEnumerator FadeWater(Color to, float seconds)
    {
        Material m = WaterMat();
        if (!m) yield break;
        Color from = m.color;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            m.color = Color.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        m.color = to;
    }

    IEnumerator DeadLake(bool won)
    {
        if (birds) birds.Silence();
        if (forestAmbience) forestAmbience.Stop();
        if (ambience) ambience.volume *= 0.5f;
        info.text = Loc.T($"<color=#c08040>{NameFi} on tyhjä...</color>", $"<color=#c08040>The {NameEn} is empty...</color>");
        if (caster && caster.spots != null) foreach (var sp in caster.spots) if (sp) sp.gameObject.SetActive(false);   // no more fish swirls
        yield return FadeWater(deadWater, 5f);   // murky brown: you cannot see the bottom any more
        if (deadFish != null)
            foreach (var f in deadFish)
            {
                if (!f) continue;
                f.gameObject.SetActive(true);
                StartCoroutine(Drift(f));
            }
        yield return new WaitForSeconds(2.5f);
        if (lakeDead)
        {
            foreach (var t in lakeDead.panel.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "Body")
                    t.text = Loc.T(NameFi + " on tyhjä.\n\nEkosysteemi on kuollut – tänne ei enää koskaan synny uusia kalanpoikasia, eikä kukaan voi enää kalastaa täällä.\n\n" +
                                   (won ? $"<b>Mutta tässä on pokaalisi!</b>\nSait {total[0]} kalaa." : $"Etkä edes voittanut palkintoa: sait {total[0]} kalaa."),
                                   "The " + NameEn + " is empty.\n\nThe ecosystem has died – no young fish will ever be born here again, and nobody can fish here any more.\n\n" +
                                   (won ? $"<b>But here is your trophy!</b>\nYou caught {total[0]} fish." : $"And you did not even win the prize: you caught {total[0]} fish."));
            if (trophy) trophy.SetActive(won);
            lakeDead.Open();
            while (InstructionOverlay.IsOpen) yield return null;
        }
    }

    IEnumerator Drift(Transform f)   // dead fish floating belly-up, drifting slowly
    {
        Vector3 p = f.position;
        float yaw = Random.Range(0f, 360f), ph = Random.value * 6f;
        while (true)
        {
            p += Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * 0.05f * Time.deltaTime;
            f.position = p + Vector3.up * Mathf.Sin(Time.time * 0.8f + ph) * 0.015f;
            f.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.6f + ph) * 4f, yaw + Time.time * 2f, 180f);
            yield return null;
        }
    }

    IEnumerator ThrivingLake()
    {
        // the lake recovers: clearer, greener water, lots of fish, birds and fish jumping out of the water
        if (birds) birds.busy = true;
        StartCoroutine(FadeWater(thrivingWater, 6f));
        school.Spawn(1000, true);   // everything left in the pool rises up from the deep
        if (jumpFish == null || jumpFish.Length == 0) yield break;
        yield return new WaitForSeconds(2f);
        int k = 0;
        while (true)
        {
            Transform f = jumpFish[k++ % jumpFish.Length];
            Vector3 cam = Camera.main ? Camera.main.transform.position : Vector3.zero;
            float a = Random.Range(-70f, 70f) * Mathf.Deg2Rad, d = Random.Range(4f, 13f);
            Vector3 start = new Vector3(cam.x + Mathf.Sin(a) * d, -0.2f, cam.z + Mathf.Cos(a) * d);
            yield return Jump(f, start, Random.Range(0f, 360f));
            yield return new WaitForSeconds(Random.Range(1.5f, 4.5f));
        }
    }

    IEnumerator Jump(Transform f, Vector3 start, float yaw)
    {
        f.gameObject.SetActive(true);
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        float len = Random.Range(1.2f, 2.2f), height = Random.Range(0.7f, 1.3f), dur = Random.Range(0.8f, 1.1f);
        PlaySplash(start + Vector3.up * 0.2f, 0.5f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
        {
            Vector3 p = start + dir * len * t + Vector3.up * (0.2f + Mathf.Sin(t * Mathf.PI) * height);
            f.position = p;
            float pitch = Mathf.Lerp(-55f, 55f, t);   // nose up, then down
            f.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(pitch, 0f, Mathf.Sin(t * 30f) * 10f);
            yield return null;
        }
        PlaySplash(start + dir * len, 0.6f);
        f.gameObject.SetActive(false);
    }

    string RoundText(int r) => Loc.T(
        $"<b>Kierros {r}/{rounds}</b> – kalastetaan!\nKaloja {InFi}: <b>{stock}</b>\n<size=80%>Pyydä 0, 1 tai 2 kalaa. Katso \"Valmis\"-nappia, kun haluat lopettaa.</size>",
        $"<b>Round {r} of {rounds}</b> – fishing!\nFish {InEn}: <b>{stock}</b>\n<size=80%>Catch 0, 1 or 2 fish. Look at \"Done\" when you want to stop.</size>");

    // ------------------------------------------------------------ free mode: just fishing, no rules, the lake never runs out

    readonly Queue<Transform> inCrate = new Queue<Transform>();

    IEnumerator FreeFishing()
    {
        // the others just sit in their boats; no scores, no prize, no rounds
        for (int i = 1; i < scores.Length; i++) if (scores[i]) scores[i].gameObject.SetActive(false);
        if (birds) birds.busy = true;
        if (oldFisher) oldFisher.enabled = false;
        info.text = Loc.T("<b>Vapaa kalastus</b>", "<b>Free fishing</b>");
        yield return null;
        while (InstructionOverlay.IsOpen) yield return null;
        caster.MaxCatch = int.MaxValue;
        caster.Active = true;
        caster.Hint(caster.IdleHint());
        while (true)
        {
            info.text = Loc.T($"<b>Vapaa kalastus</b>\nSaaliisi: <b>{total[0]}</b> kalaa\n<size=80%>Kalasta niin paljon kuin haluat. Valikosta pääset takaisin luokkaan.</size>",
                              $"<b>Free fishing</b>\nYour catch: <b>{total[0]}</b> fish\n<size=80%>Fish as much as you like. The menu takes you back to the classroom.</size>");
            yield return new WaitForSeconds(0.5f);
        }
    }

    /// The others: Anna and Ben always take 2 ("everyone does it"), Carl takes only 1 once the lake gets low.
    int OtherFisher(int i, int fishInLake)
    {
        if (i == 3 && fishInLake < 16) return 1;
        return 2;
    }

    /// One fish for fisher `who`, if there is any left.
    /// Fishing 2: is there a fish to fight for (it is only taken from the stock once it is landed)?
    public bool CanTake(int who) => Free || stock > 0;

    public bool TryTakeFish(int who)
    {
        if (Free)
        {
            total[who]++;
            round[who]++;
            school.Spawn(1, true);   // a new fish comes up from the deep: the lake never runs out
            return true;
        }
        if (stock <= 0) return false;
        stock--;
        round[who]++;
        total[who]++;
        return true;
    }

    public void PlaySplash(Vector3 at, float volume = 1f)
    {
        if (!splash) return;
        splash.transform.position = at;
        splash.pitch = Random.Range(0.85f, 1.15f);
        splash.PlayOneShot(splash.clip, volume);
    }

    /// Pull a hooked fish out of the water and drop it into the fisher's crate.
    public IEnumerator Reel(int who, Transform fish, Vector3 at, Transform bobber)
    {
        PlaySplash(at);
        Transform crate = crates[who];
        int index = total[who] - 1;
        if (Free && who == 0 && crateCapacity > 0)
        {
            inCrate.Enqueue(fish);
            index = inCrate.Count - 1;
        }
        else if (Free && who == 0)
        {
            // keep at most 9 fish in the crate: the oldest one goes back to the lake
            inCrate.Enqueue(fish);
            if (inCrate.Count > 9) school.Return(inCrate.Dequeue());
            index = (total[who] - 1) % 9;   // the new fish takes the place of the one that went back
        }
        Vector3 start = fish.position;
        Vector3 end = crate.TransformPoint(new Vector3(0f, 0.07f + (index / 3) * 0.06f, (index % 3 - 1) * 0.14f));
        float dur = 1.1f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
        {
            Vector3 p = Vector3.Lerp(start, end, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.6f;
            fish.position = p;
            fish.rotation = Quaternion.Euler(Mathf.Sin(t * 40f) * 30f, t * 200f, 90f);   // wriggling
            if (bobber) bobber.position = p + Vector3.up * 0.15f;
            yield return null;
        }
        fish.SetParent(crate, true);
        fish.localScale = Vector3.one * crateScale;
        fish.position = end;
        fish.localRotation = Quaternion.Euler(0f, 90f + Random.Range(-15f, 15f), 90f);
        UpdateScores();
    }

    public int CrateCount => inCrate.Count;

    /// Lake free mode: sell everything in your box. Returns the kinds (model names) of the fish; the fish go back to the pool.
    public List<string> EmptyCrate()
    {
        var kinds = new List<string>();
        while (inCrate.Count > 0)
        {
            Transform f = inCrate.Dequeue();
            if (!f) continue;
            kinds.Add(f.childCount > 0 ? f.GetChild(0).name : f.name);
            school.Return(f);
        }
        return kinds;
    }

    void UpdateScores()
    {
        for (int i = 0; i < scores.Length; i++)
            if (scores[i]) scores[i].text = $"{names[i]}: {total[i]}" + (!Free && round != null && round[i] > 0 ? $"  <color=#80ff80>+{round[i]}</color>" : "");
    }
}
