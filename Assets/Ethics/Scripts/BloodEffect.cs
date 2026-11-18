using System.Collections;
using UnityEngine;

/// <summary>
/// Impact effect for the trolley levels: a spray of blood, pools on the track, splatter on the train front
/// and – if the player is hit or rides the train – red on the view.
/// The particle system and the materials are created by the scene builder.
/// </summary>
public class BloodEffect : MonoBehaviour
{
    public ParticleSystem spray;
    public Material bloodMat;
    public Material bloodDarkMat;
    public int sprayCount = 260;

    public void Impact(Vector3 pos, Transform train, bool screen, float screenAlpha = 0.6f)
    {
        if (spray)
        {
            spray.transform.position = pos + Vector3.up * 0.4f;
            if (train) spray.transform.rotation = Quaternion.LookRotation(train.forward + Vector3.up * 0.6f);
            spray.Emit(sprayCount);
        }
        StartCoroutine(Pools(pos, train ? train.forward : Vector3.back));
        if (train) Splatter(train);
        if (screen && FadeScreen.Instance) FadeScreen.Instance.Flash(new Color(0.45f, 0f, 0f), screenAlpha, 1.5f, 2.5f);
    }

    IEnumerator Pools(Vector3 pos, Vector3 dir)
    {
        dir.y = 0f; dir.Normalize();
        for (int i = 0; i < 9; i++)
        {
            Vector3 p = pos + dir * Random.Range(0f, 7f) + Vector3.Cross(dir, Vector3.up) * Random.Range(-0.9f, 0.9f);
            float s = Random.Range(0.25f, 0.9f);
            MakeBlob(null, new Vector3(p.x, pos.y + 0.27f + i * 0.001f, p.z), new Vector3(s, 0.004f, s * Random.Range(0.6f, 1.6f)),
                     Quaternion.Euler(0, Random.Range(0f, 360f), 0), i % 3 == 0 ? bloodDarkMat : bloodMat, PrimitiveType.Cylinder);
            yield return new WaitForSeconds(0.04f);
        }
    }

    void Splatter(Transform train)
    {
        // the train pivot is its front at rail height, facing +Z
        for (int i = 0; i < 12; i++)
        {
            float s = Random.Range(0.12f, 0.45f);
            Vector3 local = new Vector3(Random.Range(-1.3f, 1.3f), Random.Range(0.3f, 1.6f), 0.08f + i * 0.002f);
            MakeBlob(train, local, new Vector3(s, s * Random.Range(0.5f, 1.4f), 1f), Quaternion.Euler(0, 180, Random.Range(0f, 360f)),
                     i % 2 == 0 ? bloodMat : bloodDarkMat, PrimitiveType.Quad);
        }
    }

    static void MakeBlob(Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material m, PrimitiveType type)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.name = "Blood";
        if (parent) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale;
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
