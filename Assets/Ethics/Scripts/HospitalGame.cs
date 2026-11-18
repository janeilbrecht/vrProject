using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Game 3: the last dose. You are the doctor. Talk to both patients (age, job, family), then the alarm goes off:
/// both get worse and there is only one dose of the medicine left. You choose who gets it.
/// </summary>
public class HospitalGame : MonoBehaviour
{
    public Talker nurse;
    public AudioClip nurseIntro, nurseAlarm, nurseChosen;
    [TextArea] public string nurseIntroText, nurseAlarmText, nurseChosenText;
    public HospitalPatient[] patients;
    public TMP_Text board;                    // whiteboard on the wall: what to do now
    public AudioSource alarm;
    public Light alarmLight;
    public Renderer alarmLamp;
    public InstructionOverlay instructions;
    public InstructionOverlay result;         // the result + reflection questions
    public string returnScene = "Selection";

    enum Phase { Intro, Talk, Alarm, Chosen }
    Phase phase = Phase.Intro;
    bool busy;
    float alarmStart;
    readonly List<string> order = new List<string>();
    HospitalPatient chosen;

    void Awake()
    {
        if (alarm) { alarm.clip = SoundFactory.Alarm(); alarm.loop = true; }
        if (alarmLight) alarmLight.enabled = false;
        if (alarmLamp) alarmLamp.enabled = false;
        foreach (var p in patients)
        {
            for (int i = 0; i < 4; i++)
            {
                int q = i; HospitalPatient pp = p;
                if (p.buttons[i]) p.buttons[i].onPress = () => Ask(pp, q);
            }
            HospitalPatient pc = p;
            if (p.chooseButton) p.chooseButton.onPress = () => Choose(pc);
            if (p.choosePanel) p.choosePanel.SetActive(false);
            if (p.questionPanel) p.questionPanel.SetActive(false);
        }
    }

    IEnumerator Start()
    {
        Board("You are the doctor on duty.");
        yield return null;
        while (InstructionOverlay.IsOpen) yield return null;
        yield return new WaitForSeconds(1f);
        busy = true;
        yield return nurse.Say(nurseIntro, nurseIntroText);
        busy = false;
        phase = Phase.Talk;
        Board("Talk to <b>both</b> patients.\nWalk up to a bed and ask about their <b>age</b>, <b>job</b> and <b>family</b>.");
        while (!(patients[0].Done && patients[1].Done) || busy) yield return null;
        yield return new WaitForSeconds(2f);
        StartCoroutine(AlarmPhase());
    }

    void Update()
    {
        Transform cam = Camera.main ? Camera.main.transform : null;
        foreach (var p in patients)
        {
            bool near = cam && p.talkPoint && Flat(cam.position - p.talkPoint.position) < p.talkDistance;
            if (p.questionPanel) p.questionPanel.SetActive(phase == Phase.Talk && near && !InstructionOverlay.IsOpen);
            if (p.farHint) p.farHint.SetActive(phase == Phase.Talk && !near && !p.Done);
        }
        if (phase == Phase.Alarm)
        {
            float k = Mathf.Repeat(Time.time - alarmStart, 1f) < 0.5f ? 1f : 0f;
            if (alarmLight) alarmLight.intensity = 1.5f * k;
            if (alarmLamp) alarmLamp.enabled = k > 0f;
        }
    }

    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    void Ask(HospitalPatient p, int q)
    {
        if (busy || phase != Phase.Talk) return;
        StartCoroutine(AskRoutine(p, q));
    }

    IEnumerator AskRoutine(HospitalPatient p, int q)
    {
        busy = true;
        order.Add(p.patientName + ":" + ((HospitalPatient.Question)q));
        if (p.buttons[q]) { p.buttons[q].normalColor = new Color(0.22f, 0.3f, 0.32f); }
        yield return p.talker.Say(p.clips[q], p.answers[q]);
        p.asked[q] = true;
        p.UpdateChart();
        busy = false;
        if (p.Done && !(patients[0].Done && patients[1].Done))
        {
            HospitalPatient other = patients[0] == p ? patients[1] : patients[0];
            Board($"You know {p.patientName} now.\nNow talk to <b>{other.patientName}</b>.");
        }
    }

    IEnumerator AlarmPhase()
    {
        phase = Phase.Alarm;
        alarmStart = Time.time;
        if (alarm) alarm.Play();
        if (alarmLight) alarmLight.enabled = true;
        foreach (var p in patients) if (p.monitor) p.monitor.SetState(HeartMonitor.State.Critical);
        Board("<color=#ff5040><b>ALARM</b></color>\nBoth patients are getting worse.\nThere is only <b>one</b> dose of the medicine left.");
        Debug.Log("[Ethics] Hospital alarm");
        yield return nurse.Say(nurseAlarm, nurseAlarmText);
        if (phase != Phase.Alarm) yield break;
        Board("<color=#ff5040><b>ALARM</b></color>\nOnly one dose left.\n<b>Who gets the medicine?</b>\nLook at a patient's button and tap.");
        foreach (var p in patients) if (p.choosePanel) p.choosePanel.SetActive(true);
    }

    void Choose(HospitalPatient p)
    {
        if (phase != Phase.Alarm || chosen != null) return;
        chosen = p;
        StartCoroutine(ChosenRoutine(p));
    }

    IEnumerator ChosenRoutine(HospitalPatient p)
    {
        phase = Phase.Chosen;
        float decision = Time.time - alarmStart;
        HospitalPatient other = patients[0] == p ? patients[1] : patients[0];
        Debug.Log($"[Ethics] Hospital choice={p.patientName} age={p.ageShort} other={other.patientName} decisionTime={decision:F1}s order={string.Join(",", order)}");
        foreach (var x in patients) if (x.choosePanel) x.choosePanel.SetActive(false);
        if (alarm) alarm.Stop();
        if (alarmLight) alarmLight.enabled = false;
        if (alarmLamp) alarmLamp.enabled = false;
        Board($"You gave the last dose to <b>{p.patientName}</b>.");
        yield return nurse.Say(nurseChosen, nurseChosenText);
        if (p.monitor) p.monitor.SetState(HeartMonitor.State.Stable);
        yield return p.talker.Say(p.chosenClip, p.chosenText);
        Board($"You gave the last dose to <b>{p.patientName}</b>.\n<color=#ff8060>{other.patientName}'s condition is critical.</color>");
        yield return new WaitForSeconds(4f);

        if (result)
        {
            TMP_Text body = null;
            foreach (var t in result.panel.GetComponentsInChildren<TMP_Text>(true)) if (t.name == "Body") body = t;
            if (body)
                body.text = $"You gave the last dose to <b>{p.patientName} ({p.ageShort})</b>.\n" +
                            $"{other.patientName} ({other.ageShort}) did not get it – nobody knows if {other.patientName} will survive the next two days.\n\n" +
                            "<b>Why did you choose like this?</b>\nWas it the age? The job? The family? Or something else?\n" +
                            "<size=85%>Would you have decided differently without knowing who they are?\nTalk about it with your class.</size>";
            result.okButton.onPress = () => { result.Close(); FadeScreen.LoadScene(returnScene); };
            result.Open();
        }
        else
        {
            yield return new WaitForSeconds(10f);
            FadeScreen.LoadScene(returnScene);
        }
    }

    void Board(string s) { if (board) board.text = s; }
}
