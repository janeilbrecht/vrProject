using UnityEngine;

/// <summary>Turns an object around one of its local axes (e.g. a water wheel).</summary>
public class Spinner : MonoBehaviour
{
    public Vector3 axis = Vector3.right;
    public float degreesPerSecond = 20f;

    void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
}
