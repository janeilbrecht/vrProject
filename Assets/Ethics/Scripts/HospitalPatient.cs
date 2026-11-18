using TMPro;
using UnityEngine;

/// <summary>One patient in the hospital game: the answers to the questions, the question buttons, the bed chart and the monitor.</summary>
public class HospitalPatient : MonoBehaviour
{
    public enum Question { Hello, Age, Job, Family }

    public string patientName = "Walter";
    public string ageShort = "74";
    public Talker talker;
    public HeartMonitor monitor;
    public bool hideLowerLegs = true;

    [Header("Answers (index = Question)")]
    public AudioClip[] clips = new AudioClip[4];
    [TextArea] public string[] answers = new string[4];
    public string[] chartLines = new string[4];        // what you know after the question (shown on the bed chart)
    public AudioClip chosenClip;
    [TextArea] public string chosenText;

    [Header("UI")]
    public MenuButton[] buttons = new MenuButton[4];
    public GameObject questionPanel;
    public GameObject farHint;                         // "walk closer" sign
    public TMP_Text chart;
    public MenuButton chooseButton;
    public GameObject choosePanel;
    public Transform talkPoint;                        // you must be this close to talk
    public float talkDistance = 2.7f;

    public readonly bool[] asked = new bool[4];
    public bool Done => asked[(int)Question.Age] && asked[(int)Question.Job] && asked[(int)Question.Family];

    void Start()
    {
        if (hideLowerLegs && talker) talker.HideLowerLegs();
        UpdateChart();
    }

    public void UpdateChart()
    {
        if (!chart) return;
        string s = $"<b>Bed: {patientName}</b>\n<size=70%>Diagnosis: severe infection</size>\n";
        for (int i = 1; i < 4; i++)
            s += "\n" + (asked[i] ? chartLines[i] : "<color=#9a9a9a>" + (i == 1 ? "Age: ?" : i == 2 ? "Job: ?" : "Family: ?") + "</color>");
        chart.text = s;
    }
}
