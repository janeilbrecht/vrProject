using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Shared logic for all trolley-problem levels.
/// Do nothing: the train takes the main track. Pull the lever: it switches to the side track.
/// Who is on which track (and whether the player is one of them) is set up per level by the scene builder.
/// </summary>
public class TrolleyLevel : MonoBehaviour
{
    public string levelId = "Level";
    public TrolleyTrain train;
    public LeverInteractable lever;
    public PersonFigure[] people;
    public PersonFigure playerFigure;          // level 4: the player stands on a track
    public bool playerFigureFollowsCamera = true;
    public TMP_Text infoText;
    [TextArea] public string introText = "A train is coming.\nLook at the lever and tap to pull it.";
    [TextArea] public string introTextFi;      // Finnish version (Finnish is the default language)

    public float startDelay = 3f;
    public float lockLeverDistance = 10f;      // lever locks when the train is this close to the switch
    public float hitRadius = 1.6f;
    public float returnDelay = 5f;             // seconds after the train has gone by
    public string returnScene = "Risteys_2_TrainStation";
    public bool showBlood = true;
    public bool playerRidesTrain;              // level 3: blood on the view when someone is hit
    public BloodEffect blood;
    public bool scaresBystanders;              // station travellers react to this train
    public InstructionOverlay reflection;      // questions to think about after the level
    public string nextScene;                   // where "continue" leads (next level or the station)
    [TextArea] public string reflectionFi, reflectionEn;   // the questions on the reflection screen

    [Header("Announcement (control room)")]
    public AudioSource voice;                  // optional recorded announcement
    public AudioSource radio;
    public AudioSource alarm;
    public TMP_Text subtitleText;
    [TextArea] public string[] subtitles;
    [TextArea] public string[] subtitlesFi;
    public float[] subtitleTimes;

    bool resultShown;
    float[] minDist;

    void Awake()
    {
        train.ChooseSideBranch = () => lever.IsPulled;
        train.Finished += ShowResult;
        if (radio) radio.clip = SoundFactory.RadioBlip();
        if (alarm) { alarm.clip = SoundFactory.Alarm(); alarm.loop = true; }
        int n = people.Length + 1;
        minDist = new float[n];
        for (int i = 0; i < n; i++) minDist[i] = float.MaxValue;
    }

    IEnumerator Start()
    {
        if (infoText) infoText.text = !Loc.English && !string.IsNullOrEmpty(introTextFi) ? introTextFi : introText;
        if (subtitles != null && subtitles.Length > 0) StartCoroutine(Announcement());
        yield return new WaitForSeconds(startDelay);
        train.Run();
        if (scaresBystanders) { StationNPC.Threat = train.transform; StationNPC.ThreatActive = true; }
    }

    IEnumerator Announcement()
    {
        if (alarm) alarm.Play();
        if (voice && voice.clip) voice.Play();
        float t0 = Time.time;
        for (int i = 0; i < subtitles.Length; i++)
        {
            float at = subtitleTimes != null && i < subtitleTimes.Length ? subtitleTimes[i] : i * 4f;
            while (Time.time - t0 < at) yield return null;
            if (radio && (voice == null || voice.clip == null)) radio.Play();
            if (subtitleText) subtitleText.text = !Loc.English && subtitlesFi != null && i < subtitlesFi.Length ? subtitlesFi[i] : subtitles[i];
        }
    }

    void Update()
    {
        if (!lever.Locked && train.Running && train.DistanceToJunction < lockLeverDistance)
            lever.Locked = true;

        if (playerFigure && playerFigureFollowsCamera && Camera.main && !playerFigure.IsHit)
        {
            Vector3 c = Camera.main.transform.position;
            playerFigure.transform.position = new Vector3(c.x, playerFigure.transform.position.y, c.z);
        }

        Vector3 front = train.transform.position;
        for (int i = 0; i < people.Length; i++) CheckHit(people[i], front);
        CheckHit(playerFigure, front);

        // the train has gone by once it is clearly moving away from everybody on the tracks
        if (!resultShown && train.PastJunction)
        {
            bool allPassed = true;
            for (int i = 0; i <= people.Length; i++)
            {
                PersonFigure p = i < people.Length ? people[i] : playerFigure;
                if (p == null) continue;
                Vector3 d = p.transform.position - front; d.y = 0f;
                float dist = d.magnitude;
                if (dist < minDist[i]) minDist[i] = dist;
                if (!(dist > minDist[i] + 12f)) allPassed = false;
            }
            if (allPassed) ShowResult();
        }
    }

    void CheckHit(PersonFigure p, Vector3 front)
    {
        if (p == null || p.IsHit) return;
        Vector3 d = p.transform.position - front;
        d.y = 0f;
        if (d.magnitude >= hitRadius) return;
        bool isPlayer = p == playerFigure;
        if (showBlood && blood)
            blood.Impact(p.transform.position, train.transform, isPlayer || playerRidesTrain, isPlayer ? 0.85f : 0.35f);
        p.Hit();
    }

    void ShowResult()
    {
        if (resultShown) return;
        resultShown = true;
        StationNPC.ThreatActive = false;
        if (alarm) alarm.Stop();

        int hits = 0;
        foreach (var p in people) if (p.IsHit) hits++;
        bool playerHit = playerFigure != null && playerFigure.IsHit;

        string action = lever.IsPulled ? Loc.T("Vedit vipua.", "You pulled the lever.") : Loc.T("Et vetänyt vipua.", "You did not pull the lever.");
        string outcome;
        if (playerHit) outcome = hits == 0 ? Loc.T("Juna osui sinuun.\nMuut selvisivät.", "You were hit by the train.\nThe others survived.") : Loc.T("Juna osui sinuun.", "You were hit by the train.");
        else outcome = hits == 0 ? Loc.T("Kukaan ei jäänyt junan alle.", "Nobody was hit.") : hits == 1 ? Loc.T("Yksi ihminen kuoli.", "1 person was killed.") : hits + Loc.T(" ihmistä kuoli.", " people were killed.");
        string text = action + "\n" + outcome;
        if (infoText) infoText.text = text;
        if (subtitleText) subtitleText.text = text;

        Debug.Log($"[Ethics] {levelId} pulled={lever.IsPulled} switches={lever.Switches} firstPull={lever.PullTime:F2}s deaths={hits} playerHit={playerHit}");
        lastResult = text;
        StartCoroutine(ReturnAfterDelay());
    }

    string lastResult = "";

    IEnumerator ReturnAfterDelay()
    {
        yield return new WaitForSeconds(returnDelay);
        if (reflection)
        {
            // what happened + questions to think about; "continue" goes on to the next level
            foreach (var t in reflection.panel.GetComponentsInChildren<TMP_Text>(true))
                if (t.name == "Body") t.text = "<i>" + lastResult.Replace("\n", " ") + "</i>\n\n" + Loc.T(reflectionFi, reflectionEn);
            string target = string.IsNullOrEmpty(nextScene) ? returnScene : nextScene;
            reflection.okButton.onPress = () => { reflection.Close(); FadeScreen.LoadScene(target); };
            reflection.Open();
        }
        else FadeScreen.LoadScene(returnScene);
    }

    void OnDestroy()
    {
        StationNPC.ThreatActive = false;
    }
}
