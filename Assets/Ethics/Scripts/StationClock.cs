using System;
using UnityEngine;

/// <summary>Station clock showing the real time. Hands rotate around their local Z axis.</summary>
public class StationClock : MonoBehaviour
{
    public Transform hourHand, minuteHand, secondHand;

    void Update()
    {
        DateTime now = DateTime.Now;
        float sec = now.Second;
        float min = now.Minute + sec / 60f;
        float hour = (now.Hour % 12) + min / 60f;
        if (hourHand) hourHand.localRotation = Quaternion.Euler(0, 0, -hour * 30f);
        if (minuteHand) minuteHand.localRotation = Quaternion.Euler(0, 0, -min * 6f);
        if (secondHand) secondHand.localRotation = Quaternion.Euler(0, 0, -sec * 6f);
    }
}
