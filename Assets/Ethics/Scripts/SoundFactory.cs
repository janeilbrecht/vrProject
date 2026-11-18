using UnityEngine;

/// <summary>Procedurally generated sounds, so the project needs no audio files.</summary>
public static class SoundFactory
{
    static AudioClip horn, rumble, alarm, radio, water, splash, gull, songbirds;

    public static AudioClip Horn()
    {
        if (horn) return horn;
        const int rate = 44100;
        const float len = 1.8f;
        int n = (int)(rate * len);
        var data = new float[n];
        float[] freqs = { 277.2f, 349.2f };   // two-tone horn
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float env = Mathf.Clamp01(t / 0.06f) * Mathf.Clamp01((len - t) / 0.35f);
            float s = 0f;
            foreach (float f in freqs)
                for (int h = 1; h <= 5; h++)
                    s += Mathf.Sin(2f * Mathf.PI * f * h * t) / h;
            data[i] = s * 0.18f * env;
        }
        horn = AudioClip.Create("Horn", n, 1, rate, false);
        horn.SetData(data, 0);
        return horn;
    }

    public static AudioClip Rumble()
    {
        if (rumble) return rumble;
        const int rate = 22050;
        int n = rate * 7;
        var data = new float[n];
        var rng = new System.Random(1);
        float b = 0f;
        for (int i = 0; i < n; i++)
        {
            b = (b + 0.02f * (float)(rng.NextDouble() * 2 - 1)) / 1.02f;   // brown noise
            data[i] = b * 3f * (0.85f + 0.15f * Mathf.Sin(i * 0.00031f));
        }
        // rail joints: "da-dum" pairs at slightly irregular distances
        int pos = rate / 5;
        while (pos < n - rate / 2)
        {
            foreach (int off in new[] { 0, (int)(rate * 0.11f) })
                for (int i = 0; i < 350 && pos + off + i < n; i++)
                    data[pos + off + i] += (float)(rng.NextDouble() * 2 - 1) * 0.22f * (1f - i / 350f);
            pos += (int)(rate * (0.55f + (float)rng.NextDouble() * 0.35f));
        }
        for (int i = 0; i < 500; i++) { float k = i / 500f; data[i] *= k; data[n - 1 - i] *= k; }
        rumble = AudioClip.Create("Rumble", n, 1, rate, false);
        rumble.SetData(data, 0);
        return rumble;
    }

    /// Control-room alarm: two short beeps per second (loop).
    public static AudioClip Alarm()
    {
        if (alarm) return alarm;
        const int rate = 22050;
        int n = rate;
        var data = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            bool on = (t % 0.5f) < 0.18f;
            data[i] = on ? Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 880f * t)) * 0.12f : 0f;
        }
        alarm = AudioClip.Create("Alarm", n, 1, rate, false);
        alarm.SetData(data, 0);
        return alarm;
    }

    /// Radio "click + static" played before each line of the announcement.
    public static AudioClip RadioBlip()
    {
        if (radio) return radio;
        const int rate = 22050;
        int n = (int)(rate * 0.35f);
        var data = new float[n];
        var rng = new System.Random(5);
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float tone = t < 0.08f ? Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.3f : 0f;
            float noise = (float)(rng.NextDouble() * 2 - 1) * 0.15f * Mathf.Clamp01(1f - t / 0.35f);
            data[i] = tone + noise;
        }
        radio = AudioClip.Create("Radio", n, 1, rate, false);
        radio.SetData(data, 0);
        return radio;
    }

    /// Gentle lapping water (30 s loop): the swell comes from several unrelated slow waves plus small random laps,
    /// so it does not sound like a short repeating pattern.
    public static AudioClip Water()
    {
        if (water) return water;
        const int rate = 22050;
        int n = rate * 30;
        var data = new float[n];
        var rng = new System.Random(9);
        float lp = 0f, lp2 = 0f;
        float[] per = { 2.3f, 3.7f, 5.9f, 9.1f, 13.3f };
        float[] ph = new float[per.Length];
        for (int k = 0; k < per.Length; k++) ph[k] = (float)rng.NextDouble() * 6.28f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float white = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.08f * (white - lp);
            lp2 += 0.02f * (lp - lp2);
            float w = 0f;
            for (int k = 0; k < per.Length; k++) w += Mathf.Sin(2f * Mathf.PI * t / per[k] + ph[k]) / (k + 1.5f);
            float waves = Mathf.Clamp(0.5f + 0.5f * w, 0.15f, 1.2f);
            data[i] = (lp * 0.45f + lp2 * 2.5f) * waves;
        }
        // small laps against the boat at random moments
        for (int e = 0; e < 40; e++)
        {
            int start = rng.Next(0, n - rate);
            int len = (int)(rate * (0.12f + (float)rng.NextDouble() * 0.25f));
            float vol = 0.05f + (float)rng.NextDouble() * 0.08f;
            float f0 = 180f + (float)rng.NextDouble() * 350f, phase = 0f, bl = 0f;
            for (int i = 0; i < len; i++)
            {
                float k = (float)i / len;
                bl += 0.3f * ((float)(rng.NextDouble() * 2 - 1) - bl);
                phase += 2f * Mathf.PI * f0 * (1f + 0.6f * k) / rate;
                data[start + i] += (bl * 0.7f + Mathf.Sin(phase) * 0.3f) * Mathf.Sin(k * Mathf.PI) * vol;
            }
        }
        int fade = rate;
        for (int i = 0; i < fade; i++)   // crossfade the end into the start for a seamless loop
        {
            float k = (float)i / fade;
            data[i] = data[i] * k + data[n - fade + i] * (1f - k);
        }
        var trimmed = new float[n - fade];
        System.Array.Copy(data, trimmed, n - fade);
        water = AudioClip.Create("Water", trimmed.Length, 1, rate, false);
        water.SetData(trimmed, 0);
        return water;
    }

    /// Short splash when a fish is pulled out of the water.
    public static AudioClip Splash()
    {
        if (splash) return splash;
        const int rate = 22050;
        int n = (int)(rate * 0.5f);
        var data = new float[n];
        var rng = new System.Random(4);
        float lp = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float white = (float)(rng.NextDouble() * 2 - 1);
            lp += 0.35f * (white - lp);
            float env = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 9f);
            float bubble = Mathf.Sin(2f * Mathf.PI * (300f + 900f * t) * t) * Mathf.Exp(-t * 14f) * 0.3f;
            data[i] = (lp * 0.8f + bubble) * env;
        }
        splash = AudioClip.Create("Splash", n, 1, rate, false);
        splash.SetData(data, 0);
        return splash;
    }

    /// A gull's "kee-ow" call (two calls).
    public static AudioClip Gull()
    {
        if (gull) return gull;
        const int rate = 22050;
        int n = (int)(rate * 1.1f);
        var data = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / rate;
            float local = t < 0.5f ? t : t - 0.55f;
            if (local < 0f || local > 0.42f) { data[i] = 0f; continue; }
            float k = local / 0.42f;
            float f = Mathf.Lerp(2100f, 1300f, k) + 180f * Mathf.Sin(local * 60f);
            ph += 2f * Mathf.PI * f / rate;
            float env = Mathf.Sin(k * Mathf.PI) * (t < 0.5f ? 1f : 0.7f);
            data[i] = (Mathf.Sin(ph) * 0.6f + Mathf.Sin(ph * 2f) * 0.25f + Mathf.Sin(ph * 3f) * 0.1f) * env * 0.25f;
        }
        gull = AudioClip.Create("Gull", n, 1, rate, false);
        gull.SetData(data, 0);
        return gull;
    }

    static readonly AudioClip[] birdPhrases = new AudioClip[8];

    /// One short bird song (1–3 s); 8 different ones. Played now and then by AmbientBirds instead of a constant loop.
    public static AudioClip BirdPhrase(int variant)
    {
        variant = Mathf.Abs(variant) % birdPhrases.Length;
        if (birdPhrases[variant]) return birdPhrases[variant];
        const int rate = 22050;
        var rng = new System.Random(100 + variant * 17);
        int n = (int)(rate * (1.2f + (float)rng.NextDouble() * 1.8f));
        var data = new float[n];
        int style = variant % 4;
        float baseF = 2200f + (float)rng.NextDouble() * 2800f;
        int pos = (int)(rate * 0.05f);
        while (pos < n - rate / 10)
        {
            int len = (int)(rate * (style == 0 ? 0.03f : style == 1 ? 0.09f : style == 2 ? 0.05f : 0.14f) * (0.7f + (float)rng.NextDouble() * 0.6f));
            float f0 = baseF * (0.8f + (float)rng.NextDouble() * 0.4f);
            float f1 = style == 3 ? f0 * 0.6f : f0 * (0.75f + (float)rng.NextDouble() * 0.6f);
            float vol = 0.12f + (float)rng.NextDouble() * 0.06f, ph = 0f;
            for (int i = 0; i < len && pos + i < n; i++)
            {
                float t = (float)i / len;
                float f = Mathf.Lerp(f0, f1, t) * (1f + (style == 1 ? 0.05f * Mathf.Sin(t * 60f) : 0f));
                ph += 2f * Mathf.PI * f / rate;
                data[pos + i] += (Mathf.Sin(ph) + 0.2f * Mathf.Sin(ph * 2f)) * Mathf.Sin(t * Mathf.PI) * vol;
            }
            pos += len + (int)(rate * (style == 0 ? 0.03f : 0.05f + (float)rng.NextDouble() * 0.12f));
            if (rng.NextDouble() < 0.12) pos += (int)(rate * 0.3f);   // a little pause inside the song
        }
        var c = AudioClip.Create("Bird" + variant, n, 1, rate, false);
        c.SetData(data, 0);
        birdPhrases[variant] = c;
        return c;
    }

    /// Forest ambience: songbirds chirping and trilling from different directions (8 s loop).
    public static AudioClip Songbirds()
    {
        if (songbirds) return songbirds;
        const int rate = 22050;
        int n = rate * 8;
        var data = new float[n];
        var rng = new System.Random(12);
        for (int call = 0; call < 26; call++)
        {
            int start = rng.Next(0, n - rate);
            int notes = 2 + rng.Next(6);
            float baseF = 2600f + (float)rng.NextDouble() * 2400f;
            float vol = 0.04f + (float)rng.NextDouble() * 0.08f;
            int pos = start;
            for (int k = 0; k < notes && pos < n - 2000; k++)
            {
                int len = (int)(rate * (0.04f + (float)rng.NextDouble() * 0.08f));
                float f0 = baseF * (0.85f + (float)rng.NextDouble() * 0.3f), f1 = f0 * (0.7f + (float)rng.NextDouble() * 0.6f);
                float ph = 0f;
                for (int i = 0; i < len && pos + i < n; i++)
                {
                    float t = i / (float)len;
                    ph += 2f * Mathf.PI * Mathf.Lerp(f0, f1, t) / rate;
                    data[pos + i] += Mathf.Sin(ph) * Mathf.Sin(t * Mathf.PI) * vol;
                }
                pos += len + (int)(rate * (0.02f + (float)rng.NextDouble() * 0.06f));
            }
        }
        songbirds = AudioClip.Create("Songbirds", n, 1, rate, false);
        songbirds.SetData(data, 0);
        return songbirds;
    }
}
