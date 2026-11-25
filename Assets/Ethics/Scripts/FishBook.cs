using TMPro;
using UnityEngine;

/// <summary>
/// Max Fishing, free mode: a fish book (lexicon) lying in your boat. Look at it and tap to open it.
/// Three bookmarks (lake, sea, river); every fish is a black silhouette until you have caught one.
/// What you have caught is remembered on the phone (PlayerPrefs), across all three places.
/// </summary>
public class FishBook : Interactive
{
    [System.Serializable]
    public class Entry
    {
        public string id;            // = the fish model's name (e.g. "Trout", "Tuna", "Grayling")
        public string fi, en;
        public int place;            // 0 lake, 1 sea, 2 river
        public GameObject colour;    // the fish as it is
        public GameObject silhouette;   // the same fish, all black
        public TMP_Text label;
    }

    public static FishBook Instance { get; private set; }
    public static bool IsOpen { get; private set; }

    public Entry[] entries;
    public GameObject panel;           // the open book
    public Transform head;
    public TMP_Text title, progress;
    public MenuButton[] tabs;          // lake, sea, river
    public MenuButton closeButton;
    public Color[] tabColours = { new Color(0.25f, 0.55f, 0.45f), new Color(0.18f, 0.3f, 0.55f), new Color(0.3f, 0.55f, 0.6f) };
    public int place;                  // where you are fishing now: the book opens at this bookmark
    public Renderer cover;
    public Color coverColour = new Color(0.45f, 0.22f, 0.12f), coverHover = new Color(0.8f, 0.45f, 0.2f);

    Material coverMat;
    int shown;

    static string Key(string id) => "fishbook_" + id;
    public static int Caught(string id) => PlayerPrefs.GetInt(Key(id), 0);

    void Awake()
    {
        Instance = this;
        IsOpen = false;
        if (panel) panel.SetActive(false);
    }

    void Start()
    {
        if (!GameSettings.FishingFreeMode) { gameObject.SetActive(false); return; }   // only in free mode
        if (cover) { coverMat = cover.material; coverMat.color = coverColour; }
        for (int i = 0; i < tabs.Length; i++)
        {
            int p = i;
            tabs[i].onPress = () => Show(p);
        }
        if (closeButton) closeButton.onPress = Close;
    }

    void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }

    void Update()
    {
        if (coverMat) coverMat.color = Color.Lerp(coverMat.color, CameraInteract.selected == this ? coverHover : coverColour, 12f * Time.deltaTime);
    }

    public new void Interact() { if (!IsOpen) Open(); }

    public void Open()
    {
        IsOpen = true;
        panel.SetActive(true);
        if (FindAnyObjectByType<FishingCaster>() is FishingCaster c) c.Hint("");   // the hint text would float in front of the book
        // in front of you, a little below eye level, turned towards you
        Vector3 f = head.forward; f.y = 0f;
        f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
        panel.transform.position = head.position + f * 1.35f + Vector3.down * 0.1f;
        panel.transform.rotation = Quaternion.LookRotation(panel.transform.position - head.position);
        Show(place);
    }

    public void Close()
    {
        IsOpen = false;
        panel.SetActive(false);
    }

    public void Show(int p)
    {
        shown = p;
        int got = 0, all = 0;
        foreach (var e in entries)
        {
            bool here = e.place == p;
            int n = Caught(e.id);
            if (e.colour) e.colour.SetActive(here && n > 0);
            if (e.silhouette) e.silhouette.SetActive(here && n == 0);
            if (e.label)
            {
                e.label.gameObject.SetActive(here);
                e.label.text = n > 0 ? Loc.T(e.fi, e.en) + "\n<size=65%>" + Loc.T("Saatu ", "Caught ") + n + "×</size>" : "???";
            }
            if (here) { all++; if (n > 0) got++; }
        }
        string[] fi = { "Järven kalat", "Meren kalat", "Joen kalat" }, en = { "Lake fish", "Sea fish", "River fish" };
        if (title) title.text = Loc.T(fi[p], en[p]);
        if (progress) progress.text = Loc.T($"Löydetty {got}/{all}", $"Found {got}/{all}");
        for (int i = 0; i < tabs.Length; i++)
        {
            Color c = i < tabColours.Length ? tabColours[i] : Color.grey;
            tabs[i].normalColor = i == p ? Color.Lerp(c, Color.white, 0.35f) : c * 0.75f;
            tabs[i].transform.localPosition = new Vector3(tabs[i].transform.localPosition.x, i == p ? 0.56f : 0.53f, tabs[i].transform.localPosition.z);   // the open bookmark sticks out more
        }
    }

    /// Called when you land a fish (free mode). Returns true the first time this kind is caught.
    public bool Record(Transform fish)
    {
        string id = fish.childCount > 0 ? fish.GetChild(0).name : fish.name;
        Entry e = System.Array.Find(entries, x => x.id == id);
        if (e == null) return false;
        int n = Caught(id) + 1;
        PlayerPrefs.SetInt(Key(id), n);
        PlayerPrefs.Save();
        if (IsOpen) Show(shown);
        if (n == 1 && FindAnyObjectByType<FishingCaster>() is FishingCaster c)
            c.Hint(Loc.T("<color=#ffd040>Uusi kala kirjassa: " + e.fi + "!</color>", "<color=#ffd040>New fish in your book: " + e.en + "!</color>"));
        return n == 1;
    }
}
