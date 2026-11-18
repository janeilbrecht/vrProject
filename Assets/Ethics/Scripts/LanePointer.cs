using UnityEngine;

/// <summary>Big red arrows over the tracks: shows on which track the train will go (follows the lever).</summary>
public class LanePointer : MonoBehaviour
{
    public LeverInteractable lever;
    public Transform mainPointer, sidePointer;
    Vector3 mainBase, sideBase;

    void Start()
    {
        mainBase = mainPointer.localPosition;
        sideBase = sidePointer.localPosition;
    }

    void Update()
    {
        bool side = lever && lever.IsPulled;
        mainPointer.gameObject.SetActive(!side);
        sidePointer.gameObject.SetActive(side);
        float bob = Mathf.Sin(Time.time * 3f) * 0.25f;
        mainPointer.localPosition = mainBase + Vector3.up * bob;
        sidePointer.localPosition = sideBase + Vector3.up * bob;
        mainPointer.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
        sidePointer.Rotate(0f, 60f * Time.deltaTime, 0f, Space.World);
    }
}
