using UnityEngine;

/// <summary>Master volume, saved between sessions and applied at startup.</summary>
public static class VolumeSettings
{
    const string Key = "MasterVolume";

    public static float Volume => AudioListener.volume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply() => AudioListener.volume = PlayerPrefs.GetFloat(Key, 1f);

    public static void Change(float delta)
    {
        float v = Mathf.Clamp01(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f);
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(Key, v);
        PlayerPrefs.Save();
    }
}
