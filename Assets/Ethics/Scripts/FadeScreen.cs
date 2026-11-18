using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Black quad in front of the camera that fades the view in/out.
/// Use FadeScreen.LoadScene("Name") to fade to black and switch scenes.
/// </summary>
public class FadeScreen : MonoBehaviour
{
    public static FadeScreen Instance { get; private set; }

    public Renderer fadeRenderer;
    public float fadeOutTime = 0.6f;
    public float holdBlackTime = 0.4f;
    public float fadeInTime = 0.8f;
    public bool fadeInOnStart = true;

    Material mat;
    float alpha;
    bool busy;

    public static bool IsBusy => Instance != null && Instance.busy;

    void Awake()
    {
        Instance = this;
        mat = fadeRenderer.material;
        SetAlpha(fadeInOnStart ? 1f : 0f);
    }

    void Start()
    {
        if (fadeInOnStart)
            StartCoroutine(FadeTo(0f, fadeInTime));
    }

    public static void LoadScene(string sceneName)
    {
        if (Instance == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }
        if (Instance.busy) return;
        Instance.StartCoroutine(Instance.FadeAndLoad(sceneName));
    }

    IEnumerator FadeAndLoad(string sceneName)
    {
        busy = true;
        StopFlash();
        SetColor(Color.black);
        yield return FadeTo(1f, fadeOutTime);
        yield return new WaitForSeconds(holdBlackTime);
        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        while (op != null && !op.isDone)
            yield return null;
    }

    public IEnumerator FadeTo(float target, float duration)
    {
        float start = alpha;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(Mathf.Lerp(start, target, t / duration));
            yield return null;
        }
        SetAlpha(target);
    }

    Coroutine flash;

    /// Tint the view (e.g. red on impact): fade up to peak alpha, hold, fade out again.
    public void Flash(Color color, float peak, float hold, float fadeOut)
    {
        if (busy) return;
        StopFlash();
        flash = StartCoroutine(DoFlash(color, peak, hold, fadeOut));
    }

    void StopFlash()
    {
        if (flash != null) StopCoroutine(flash);
        flash = null;
    }

    IEnumerator DoFlash(Color color, float peak, float hold, float fadeOut)
    {
        SetColor(color);
        yield return FadeTo(peak, 0.08f);
        yield return new WaitForSeconds(hold);
        yield return FadeTo(0f, fadeOut);
        SetColor(Color.black);
        flash = null;
    }

    void SetColor(Color c)
    {
        c.a = alpha;
        mat.color = c;
    }

    void SetAlpha(float a)
    {
        alpha = a;
        Color c = mat.color;
        c.a = a;
        mat.color = c;
        fadeRenderer.enabled = a > 0.001f;
    }
}
