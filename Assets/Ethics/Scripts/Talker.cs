using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>A character who talks: plays a voice clip (if there is one), shows the subtitle above the head and the "Talking" animation.</summary>
public class Talker : MonoBehaviour
{
    public string displayName = "";
    public Animator animator;
    public AudioSource voice;
    public TMP_Text subtitle;
    public GameObject subtitlePlate;

    public bool Talking { get; private set; }

    void Start()
    {
        if (subtitlePlate) subtitlePlate.SetActive(false);
    }

    public IEnumerator Say(AudioClip clip, string text)
    {
        Talking = true;
        if (animator) animator.SetBool("Talking", true);
        if (subtitlePlate) subtitlePlate.SetActive(true);
        if (subtitle) subtitle.text = text;
        float dur = clip ? clip.length : Mathf.Max(2f, text.Length / 14f);
        if (voice && clip) { voice.Stop(); voice.clip = clip; voice.Play(); }
        yield return new WaitForSeconds(dur + 0.3f);
        if (animator) animator.SetBool("Talking", false);
        yield return new WaitForSeconds(0.5f);
        if (subtitlePlate) subtitlePlate.SetActive(false);
        Talking = false;
    }

    /// Hides the lower legs (sitting in bed or in a boat: they would stick through the mattress or the hull).
    public void HideLowerLegs()
    {
        if (!animator || !animator.isHuman) return;
        foreach (var bone in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
        {
            Transform t = animator.GetBoneTransform(bone);
            if (t) t.localScale = Vector3.one * 0.001f;
        }
    }
}
