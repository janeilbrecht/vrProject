using System;
using UnityEngine;

/// <summary>
/// Language of all instructions: Finnish by default, English can be chosen on the chalkboard in the classroom.
/// The choice is remembered on the phone (PlayerPrefs).
/// </summary>
public static class Loc
{
    const string Key = "ethics_lang_en";
    static int cached = -1;

    public static bool English
    {
        get { if (cached < 0) cached = PlayerPrefs.GetInt(Key, 0); return cached == 1; }
    }

    public static event Action Changed;

    public static void SetEnglish(bool en)
    {
        cached = en ? 1 : 0;
        PlayerPrefs.SetInt(Key, cached);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }

    /// Finnish or English text, depending on the chosen language.
    public static string T(string fi, string en) => English ? en : fi;
}

/// <summary>Game options chosen in the classroom (kept while switching scenes).</summary>
public static class GameSettings
{
    public static bool FishingFreeMode;
}
