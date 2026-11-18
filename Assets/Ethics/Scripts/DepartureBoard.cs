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

    float nextUpdate;

    void Update()
    {
        if (Time.time < nextUpdate || text == null) return;
        nextUpdate = Time.time + 0.25f;

        string status = fixedStatus;
        ArrivingTrain t = ArrivingTrain.Instance;
        if (string.IsNullOrEmpty(status) && t != null)
        {
            switch (t.CurrentPhase)
            {
                case ArrivingTrain.Phase.Arriving:
                    status = t.passThrough ? "<color=#ffcc00>Train passing – please stand back!</color>"
                                           : "<color=#ffcc00>Train arriving – mind the gap!</color>";
                    break;
                case ArrivingTrain.Phase.Stopped: status = "Please board"; break;
                case ArrivingTrain.Phase.Departing: status = "Departing"; break;
                default:
                    int s = Mathf.CeilToInt(t.SecondsUntilArrival);
                    status = (t.passThrough ? "Passing in " : "Arriving in ") + $"{s / 60}:{s % 60:00}";
                    break;
            }
        }
        text.text = $"<b>{platform}</b>   {line}   {destination}\n{status}";
    }
}
