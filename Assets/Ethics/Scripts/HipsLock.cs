using UnityEngine;

/// <summary>
/// Keeps a sitting character's hips on the seat: different Mixamo sitting clips (idle / talking) put the hips
/// at different heights, so after the animation the model is shifted back to the seat point.
/// </summary>
public class HipsLock : MonoBehaviour
{
    public Animator animator;
    public Vector3 target;      // hips position in this transform's space
    Transform hips;

    void LateUpdate()
    {
        if (!animator) return;
        if (!hips) hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (!hips) return;
        Vector3 cur = transform.InverseTransformPoint(hips.position);
        Vector3 d = target - cur;
        d.x *= 0.5f;   // allow a little sideways movement
        animator.transform.localPosition += new Vector3(d.x, d.y, d.z);
    }
}
