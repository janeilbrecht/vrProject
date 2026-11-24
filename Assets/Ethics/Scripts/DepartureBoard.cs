using TMPro;
using UnityEngine;

/// <summary>Platform display showing the next train and a countdown (or a fixed message).</summary>
public class DepartureBoard : MonoBehaviour
{
    public TMP_Text text;
    public string platform = "Platform 2";
    public string line = "RE 42";
    public string destination = "Ethicsville";
    [Tooltip("If set, shown instead of the live status (e.g. in the levels).")]
    public string fixedStatus;
    public string fixedStatusFi;

    float nextUpdate;

    void Update()
    {
        if (Time.time < nextUpdate || text == null) return;
        nextUpdate = Time.time + 0.25f;

        string status = !Loc.English && !string.IsNullOrEmpty(fixedStatusFi) ? fixedStatusFi : fixedStatus;
        ArrivingTrain t = ArrivingTrain.Instance;
        if (string.IsNullOrEmpty(status) && t != null)
        {
            switch (t.CurrentPhase)
            {
                case ArrivingTrain.Phase.Arriving:
                    status = t.passThrough ? Loc.T("<color=#ffcc00>Juna ohittaa – pysy kaukana reunasta!</color>", "<color=#ffcc00>Train passing – please stand back!</color>")
                                           : Loc.T("<color=#ffcc00>Juna saapuu – varo rakoa!</color>", "<color=#ffcc00>Train arriving – mind the gap!</color>");
                    break;
                case ArrivingTrain.Phase.Stopped: status = Loc.T("Nouskaa kyytiin", "Please board"); break;
                case ArrivingTrain.Phase.Departing: status = Loc.T("Lähtee", "Departing"); break;
                default:
                    int s = Mathf.CeilToInt(t.SecondsUntilArrival);
                    status = (t.passThrough ? Loc.T("Ohittaa: ", "Passing in ") : Loc.T("Saapuu: ", "Arriving in ")) + $"{s / 60}:{s % 60:00}";
                    break;
            }
        }
        text.text = $"<b>{platform}</b>   {line}   {destination}\n{status}";
    }
}
