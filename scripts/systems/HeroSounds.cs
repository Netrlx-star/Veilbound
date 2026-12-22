using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>
/// The heroes' attack and dash sounds, one pair per element. They play three times a second under boss warnings, so
/// they are short, level with the old tear sound, never rise (rising means "coming") and hold no clear tone above
/// 1 kHz, where the parry and the gold cue live. test_hero_elements.gd measures all of that.
/// </summary>
public partial class AudioManager
{
    /// <summary>Loudest 50 ms of every hero sound, in dBFS: about today's tear.</summary>
    private const float HeroLoudness = -22f;

    private static readonly Random _noise = new(20261222);   // fixed: the same sounds every start

    /// <summary>One layer. Tone 0 = noise around `from` Hz, moving to `to`; `width` is the noise band (1 = wide, 6 = whistling).
    /// `chop` switches it on and off that many times a second (crackle); `delay` starts it later.</summary>
    private readonly record struct Layer(bool Noise, WaveType Wave, float From, float To, float Amp, float Decay,
        float Width = 1f, float Chop = 0f, float Delay = 0f, float Attack = 0.003f);

    private static Layer Tone(float from, float to, float amp, float decay, WaveType wave = WaveType.Sine, float delay = 0f) =>
        new(false, wave, from, to, amp, decay, Delay: delay);
    private static Layer Hiss(float from, float to, float amp, float decay, float width = 1f, float chop = 0f, float delay = 0f, float attack = 0.003f) =>
        new(true, WaveType.Noise, from, to, amp, decay, width, chop, delay, attack);

    private void BuildHeroSfx()
    {
        // One soft, low bell note
        _sfxLibrary[SfxType.StarAttack] = HeroSound(0.12f, Tone(415f, 415f, 1f, 22f), Tone(830f, 830f, 0.25f, 40f));
        _sfxLibrary[SfxType.StarDash] = HeroSound(0.16f, Tone(554f, 277f, 1f, 12f), Hiss(900f, 500f, 0.4f, 14f));
        // Low anvil thud with a scrape
        _sfxLibrary[SfxType.SteelAttack] = HeroSound(0.12f, Tone(230f, 130f, 1f, 24f, WaveType.Triangle), Tone(610f, 590f, 0.35f, 45f), Hiss(2600f, 2200f, 0.8f, 30f));
        _sfxLibrary[SfxType.SteelDash] = HeroSound(0.15f, Hiss(2900f, 1000f, 1f, 14f, 1.5f), Tone(170f, 90f, 0.7f, 16f, WaveType.Triangle));
        // Crackle and whoosh
        _sfxLibrary[SfxType.FlameAttack] = HeroSound(0.115f, Hiss(560f, 380f, 1f, 16f), Hiss(3200f, 2600f, 0.5f, 18f, 1f, 70f));
        _sfxLibrary[SfxType.FlameDash] = HeroSound(0.16f, Hiss(620f, 260f, 1f, 9f, 0.8f), Hiss(3000f, 2400f, 0.35f, 10f, 1f, 55f));
        // Ice crack: two dry clicks, high noise only
        _sfxLibrary[SfxType.FrostAttack] = HeroSound(0.09f, Hiss(5200f, 4200f, 1f, 70f, 1.5f), Hiss(6400f, 5000f, 0.8f, 55f, 1.5f, delay: 0.032f));
        _sfxLibrary[SfxType.FrostDash] = HeroSound(0.14f, Hiss(6200f, 3400f, 1f, 16f, 1.2f));
        // A breathy puff of flame that flutters
        _sfxLibrary[SfxType.FoxfireAttack] = HeroSound(0.12f, Hiss(330f, 240f, 1f, 12f, 2.5f, attack: 0.012f), Tone(294f, 208f, 0.5f, 16f));
        _sfxLibrary[SfxType.FoxfireDash] = HeroSound(0.16f, Hiss(420f, 220f, 1f, 8f, 2.5f, 28f), Tone(330f, 175f, 0.4f, 10f));
        // Electric crackle
        _sfxLibrary[SfxType.BoltAttack] = HeroSound(0.08f, Hiss(3600f, 2700f, 1f, 20f, 1f, 130f), Tone(125f, 110f, 0.5f, 22f, WaveType.Square));
        _sfxLibrary[SfxType.BoltDash] = HeroSound(0.13f, Hiss(4000f, 2400f, 0.9f, 10f, 1f, 90f), Tone(150f, 75f, 0.6f, 12f, WaveType.Square));
        // A dull purse: three muffled knocks, each lower
        _sfxLibrary[SfxType.CoinAttack] = HeroSound(0.105f, Hiss(880f, 800f, 1f, 90f, 4f), Hiss(740f, 680f, 0.9f, 90f, 4f, delay: 0.030f), Hiss(620f, 570f, 0.8f, 80f, 4f, delay: 0.058f));
        _sfxLibrary[SfxType.CoinDash] = HeroSound(0.16f, Hiss(1500f, 1350f, 1f, 80f, 4f), Hiss(1280f, 1150f, 1f, 80f, 4f, delay: 0.035f), Hiss(1080f, 980f, 1f, 80f, 4f, delay: 0.07f), Hiss(900f, 820f, 1f, 70f, 4f, delay: 0.105f));
        // A breath
        _sfxLibrary[SfxType.SpiritAttack] = HeroSound(0.12f, Hiss(1250f, 750f, 1f, 9f, 3f, attack: 0.030f));
        _sfxLibrary[SfxType.SpiritDash] = HeroSound(0.16f, Hiss(1700f, 600f, 1f, 6f, 2.5f, attack: 0.040f));
        // A low cut
        _sfxLibrary[SfxType.ShadowAttack] = HeroSound(0.11f, Tone(165f, 62f, 1f, 16f, WaveType.Triangle), Hiss(480f, 200f, 0.6f, 24f));
        _sfxLibrary[SfxType.ShadowDash] = HeroSound(0.16f, Tone(120f, 45f, 1f, 9f), Hiss(300f, 140f, 0.6f, 12f));
    }

    private static AudioStreamWav HeroSound(float seconds, params Layer[] layers)
    {
        int total = (int)(SampleRate * seconds);
        var mix = new float[total];
        foreach (var l in layers)
        {
            int first = (int)(l.Delay * SampleRate), count = total - first;
            float phase = 0f, x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            var layer = new float[count];
            float power = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate, freq = Mathf.Lerp(l.From, l.To, i / (float)count), v;
                if (l.Noise)
                {
                    // White noise through a band-pass (RBJ biquad) that follows the frequency
                    float w = Mathf.Tau * freq / SampleRate, alpha = Mathf.Sin(w) / (2f * l.Width), a0 = 1f + alpha;
                    float x = (float)(_noise.NextDouble() * 2.0 - 1.0);
                    v = (alpha * x - alpha * x2 + 2f * Mathf.Cos(w) * y1 - (1f - alpha) * y2) / a0;
                    x2 = x1; x1 = x; y2 = y1; y1 = v;
                }
                else { phase += freq / SampleRate; v = SampleWave(l.Wave, phase); }
                power += v * v;
                float env = Mathf.Exp(-l.Decay * t) * Mathf.Min(1f, t / l.Attack);
                if (l.Chop > 0f && (t * l.Chop) % 1f > 0.45f) env *= 0.12f;
                layer[i] = v * env;
            }
            // Equal strength before the envelope, so `Amp` means the same for a tone and for any noise band
            float level = l.Amp / Mathf.Max(1e-6f, Mathf.Sqrt(power / count));
            for (int i = 0; i < count; i++) mix[first + i] += layer[i] * level;
        }
        float gain = Mathf.DbToLinear(HeroLoudness) / Mathf.Max(1e-6f, LoudestRms(mix));
        int fade = SampleRate / 200;   // 5 ms, so the end doesn't click
        for (int i = 0; i < total; i++) mix[i] *= gain * Mathf.Min(1f, (total - i) / (float)fade);
        return CreateWav(mix);
    }

    /// <summary>The loudest 50 ms.</summary>
    private static float LoudestRms(float[] s)
    {
        int window = Mathf.Min(s.Length, SampleRate / 20);
        double sum = 0, best = 0;
        for (int i = 0; i < s.Length; i++)
        {
            sum += s[i] * s[i];
            if (i >= window) sum -= s[i - window] * s[i - window];
            best = Math.Max(best, sum);
        }
        return (float)Math.Sqrt(best / window);
    }

    /// <summary>
    /// What a sound measures (debug/test helper): length in s, loudness in dB (loudest 50 ms), pitch (the strongest
    /// sixth of an octave, Hz), centre (middle of its spectrum, Hz), tone (the strongest band's share, 0 to 1),
    /// high_tone (the strongest single band above 1 kHz, as a share) and rise (centre of the second half / the first).
    /// </summary>
    public Godot.Collections.Dictionary DebugSoundStats(string type)
    {
        if (!Enum.TryParse<SfxType>(type, out var t) || !_sfxLibrary.TryGetValue(t, out var wav)) return new();
        var data = wav.Data;
        var s = new float[data.Length / 2];
        for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(data, i * 2) / 32768f;
        var (pitch, centre, tone, highTone) = Spectrum(s);
        int half = s.Length / 2;
        return new()
        {
            ["length"] = s.Length / (float)SampleRate, ["loudness"] = Mathf.LinearToDb(LoudestRms(s)),
            ["pitch"] = pitch, ["centre"] = centre, ["tone"] = tone, ["high_tone"] = highTone,
            ["rise"] = Spectrum(s[half..]).centre / Mathf.Max(1f, Spectrum(s[..half]).centre)
        };
    }

    private static (float pitch, float centre, float tone, float highTone) Spectrum(float[] s)
    {
        const float step = 1.0293f;   // a 24th of an octave
        double total = 0, weighted = 0;
        var bands = new List<(float f, double p)>();
        for (float f = 40f; f < 10000f; f *= step)
        {
            double re = 0, im = 0, w = Math.Tau * f / SampleRate;
            for (int i = 0; i < s.Length; i += 2) { re += s[i] * Math.Cos(w * i); im += s[i] * Math.Sin(w * i); }
            double p = (re * re + im * im) * f;   // the bands widen with the pitch
            bands.Add((f, p)); total += p; weighted += p * Math.Log(f);
        }
        if (total <= 0) return (0, 0, 0, 0);
        double best = 0, high = 0; float pitch = 0;
        for (int i = 2; i + 2 < bands.Count; i++)
        {
            double sum = 0;
            for (int k = -2; k <= 2; k++) sum += bands[i + k].p;
            if (sum > best) { best = sum; pitch = bands[i].f; }
            if (bands[i].f > 1000f) high = Math.Max(high, sum);
        }
        return (pitch, (float)Math.Exp(weighted / total), (float)(best / total), (float)(high / total));
    }

    /// <summary>Every sound's name (debug/test helper).</summary>
    public string[] DebugSoundNames() => Enum.GetNames<SfxType>();

    /// <summary>Writes a sound to a .wav file, to listen to outside the game (debug/test helper).</summary>
    public bool DebugSaveSound(string type, string path) =>
        Enum.TryParse<SfxType>(type, out var t) && _sfxLibrary.TryGetValue(t, out var wav) && wav.SaveToWav(path) == Error.Ok;
}
