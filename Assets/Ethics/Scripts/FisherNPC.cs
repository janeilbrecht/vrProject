using System.Collections;
using UnityEngine;

/// <summary>
/// One of the other fishers: sits while the round is discussed, stands up and fishes during the fishing part,
/// then sits down again. Animator parameter "Fishing" (bool) drives Sit -> StandUp -> Fish -> SitDown -> Sit.
/// </summary>
public class FisherNPC : MonoBehaviour
{
    public Animator animator;
    public Transform rodTip;
    public LineRenderer line;
    public Transform bobber;
    public Vector3 castPoint;            // where the bait lands (world, on the water)
    public float standUpTime = 4.8f;

    public bool Busy { get; private set; }

    static readonly int FishingId = Animator.StringToHash("Fishing");
    bool lineOut;

    void Start()
    {
        // legs below the knee are hidden: they would only stick through the bottom of the boat
        if (animator && animator.isHuman)
            foreach (var b in new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg })
            {
                Transform t = animator.GetBoneTransform(b);
                if (t) t.localScale = Vector3.one * 0.001f;
            }
        if (line) line.enabled = false;
        if (bobber) bobber.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (!line || !rodTip) return;
        line.enabled = lineOut;
        if (lineOut)
        {
            line.SetPosition(0, rodTip.position);
            line.SetPosition(1, bobber ? bobber.position : castPoint);
        }
    }

    /// Fish for `want` fish this round. takeFish() asks the game for one fish (false = lake empty).
    public IEnumerator Fish(int want, FishingGame game, int who)
    {
        Busy = true;
        if (animator && animator.runtimeAnimatorController) animator.SetBool(FishingId, true);
        yield return new WaitForSeconds(standUpTime + Random.Range(0f, 0.8f));
        Cast(true);
        for (int i = 0; i < want; i++)
        {
            yield return new WaitForSeconds(Random.Range(3.5f, 7f));
            if (!game.TryTakeFish(who)) break;
            Transform fish = game.school.Take(castPoint);
            if (fish != null) fish.position = castPoint + Vector3.down * 0.3f;
            if (fish != null) yield return game.Reel(who, fish, castPoint, bobber);
            yield return new WaitForSeconds(0.6f);
            Cast(true);
        }
        Cast(false);
        Busy = false;
    }

    public void SitDown()
    {
        Cast(false);
        if (animator && animator.runtimeAnimatorController) animator.SetBool(FishingId, false);
    }

    void Cast(bool on)
    {
        lineOut = on;
        if (bobber)
        {
            bobber.gameObject.SetActive(on);
            bobber.position = castPoint;
        }
    }
}
