using UnityEngine;

/// <summary>
/// Keeps the menu floating behind the player at a fixed distance, following them when they move
/// and always turned towards them.
/// The offset is in the scene's frame (the direction the player faces when the scene starts,
/// i.e. towards the level select / main content), not in the head's or the recentred body's frame:
/// RecenterYaw turns the body by whatever the phone heading was, so using the body frame could put
/// the menu right in front of you. Behind = it never blocks anything important; turn around to use it.
/// </summary>
public class FloatingMenuFollow : MonoBehaviour
{
    public Transform player;
    public Transform head;
    public Vector3 offset = new Vector3(0f, 0.1f, -1.4f);
    public float follow = 6f;
    public Transform anchor;   // if set, the menu stands there instead of following you (e.g. a sign by the house in Max Fishing)

    Quaternion sceneLocal;
    bool init;

    void Awake() => Init();

    void Init()
    {
        if (init || !player) return;
        sceneLocal = player.localRotation;   // before RecenterYaw changes it
        init = true;
    }

    /// The scene's forward frame (follows a moving parent such as the train cab).
    Quaternion Frame()
    {
        Init();
        Quaternion r = player.parent ? player.parent.rotation * sceneLocal : sceneLocal;
        Vector3 f = r * Vector3.forward; f.y = 0f;
        return f.sqrMagnitude > 0.001f ? Quaternion.LookRotation(f) : Quaternion.identity;
    }

    Vector3 Target()
    {
        Vector3 h = head.position;
        return h + Frame() * offset;
    }

    void Start() => Snap();

    void LateUpdate()
    {
        if (anchor) { transform.SetPositionAndRotation(anchor.position, anchor.rotation); return; }
        if (!player || !head) return;
        transform.position = Vector3.Lerp(transform.position, Target(), 1f - Mathf.Exp(-follow * Time.deltaTime));
        Vector3 look = transform.position - head.position;
        if (look.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(look);
    }

    public void Snap()
    {
        if (!player || !head) return;
        transform.position = Target();
        transform.rotation = Quaternion.LookRotation(transform.position - head.position);
    }
}
