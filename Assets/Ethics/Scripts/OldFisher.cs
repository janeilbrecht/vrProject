using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// An old fisher rows up next to you when the lake is half empty, warns you (voice + subtitles) and rows away again.
/// FishingGame waits for Visit() between two rounds.
/// </summary>
public class OldFisher : MonoBehaviour
{
    public Transform boat;                 // root of his boat; placed where he stops
    public Animator animator;
    public AudioSource voice;
    public TMP_Text subtitle;
    public GameObject subtitlePlate;
    [TextArea] public string[] lines;
    [TextArea] public string[] linesFi;   // Finnish subtitles (the voice is English)
    public float travel = 28f, approachTime = 9f;

    Vector3 stopPos;
    Quaternion stopRot;

    void Awake()
    {
        stopPos = boat.position;
        stopRot = boat.rotation;
        boat.gameObject.SetActive(false);
    }

    public IEnumerator Visit(TMP_Text info)
    {
        Vector3 fwd = stopRot * Vector3.forward;
        Vector3 start = stopPos - fwd * travel;
        boat.SetPositionAndRotation(start, stopRot);
        boat.gameObject.SetActive(true);
        if (subtitlePlate) subtitlePlate.SetActive(false);
        HideLowerLegs();
        if (info) info.text = Loc.T("Joku soutaa sinua kohti...", "Somebody is rowing towards you...");
        string[] show = !Loc.English && linesFi != null && linesFi.Length == lines.Length ? linesFi : lines;

        for (float t = 0f; t < 1f; t += Time.deltaTime / approachTime)
        {
            float e = 1f - (1f - t) * (1f - t);   // slows down when arriving
            boat.position = Vector3.Lerp(start, stopPos, e);
            yield return null;
        }
        boat.position = stopPos;

        if (info) info.text = Loc.T("<b>Vanha kalastaja</b> on pysähtynyt viereesi <b>(oikealla)</b>.\nKuuntele, mitä hän sanoo.",
                                    "<b>An old fisher</b> has stopped next to you <b>(on your right)</b>.\nListen to what he says.");
        if (animator) animator.SetBool("Talking", true);
        if (subtitlePlate) subtitlePlate.SetActive(true);
        int chars = 0;
        foreach (string l in lines) chars += l.Length;
        float total = voice && voice.clip ? voice.clip.length : chars / 11f;   // no voice: subtitles at a comfortable reading speed
        if (voice && voice.clip) voice.Play();
        Debug.Log("[Ethics] Fishing: the old fisher warns the player");
        for (int i = 0; i < lines.Length; i++)
        {
            if (subtitle) subtitle.text = show[i];
            yield return new WaitForSeconds(total * lines[i].Length / chars);   // timing follows the (English) voice
        }
        if (animator) animator.SetBool("Talking", false);
        yield return new WaitForSeconds(1.0f);
        if (subtitlePlate) subtitlePlate.SetActive(false);
        StartCoroutine(Leave(fwd));
    }

    IEnumerator Leave(Vector3 fwd)
    {
        Vector3 a = boat.position, b = a + fwd * 45f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 16f)
        {
            boat.position = Vector3.Lerp(a, b, t * t);   // starts slowly
            yield return null;
        }
        boat.gameObject.SetActive(false);
    }

    // his legs would stick through the side of the boat while he sits turned towards you
    void HideLowerLegs()
    {
        if (!animator || !animator.isHuman) return;
        foreach (var bone in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
        {
            Transform t = animator.GetBoneTransform(bone);
            if (t) t.localScale = Vector3.one * 0.001f;
        }
    }
}
