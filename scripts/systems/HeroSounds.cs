using Godot;
using System;
using System.Collections.Generic;
using static Veilbound.Systems.SoundSynth;

namespace Veilbound.Systems;

/// <summary>
/// The heroes' sounds: attack, dash and power, one set per element. The first two play three times a second under boss warnings, so
/// they are short, level with the old tear sound, never rise (rising means "coming") and hold no clear tone above
/// 1 kHz, where the parry and the gold cue live. test_hero_elements.gd measures all of that.
/// </summary>
public partial class AudioManager
{
    /// <summary>Loudest 50 ms of every hero sound, in dBFS: about today's tear.</summary>
    private const float HeroLoudness = -22f;

    private void HeroAttack(SfxType type, float seconds, params Layer[] layers) => Sound(type, Takes, seconds, HeroLoudness, layers);
    private void HeroDash(SfxType type, float seconds, params Layer[] layers) => Sound(type, 1, seconds, HeroLoudness, layers);

    /// <summary>A power: longer and 3 dB louder than an attack, under a kill, and still to be heard with a heavy hit in the same frame.</summary>
    private void HeroPower(SfxType type, float seconds, params Layer[] layers) => Sound(type, Takes, seconds, HeroLoudness + 3f, layers);

    private void BuildHeroSfx()
    {
        // One soft, low bell note
        HeroAttack(SfxType.StarAttack, 0.12f, Tone(415f, 415f, 1f, 22f), Tone(830f, 830f, 0.25f, 40f));
        HeroDash(SfxType.StarDash, 0.16f, Tone(554f, 277f, 1f, 12f), Hiss(900f, 500f, 0.4f, 14f));
        // Low anvil thud with a scrape
        HeroAttack(SfxType.SteelAttack, 0.12f, Tone(230f, 130f, 1f, 24f, WaveType.Triangle), Tone(610f, 590f, 0.35f, 45f), Hiss(2600f, 2200f, 0.8f, 30f));
        HeroDash(SfxType.SteelDash, 0.15f, Hiss(2900f, 1000f, 1f, 14f, 1.5f), Tone(170f, 90f, 0.7f, 16f, WaveType.Triangle));
        // Crackle and whoosh
        HeroAttack(SfxType.FlameAttack, 0.115f, Hiss(560f, 380f, 1f, 16f), Hiss(3200f, 2600f, 0.5f, 18f, 1f, 70f));
        HeroDash(SfxType.FlameDash, 0.16f, Hiss(620f, 260f, 1f, 9f, 0.8f), Hiss(3000f, 2400f, 0.35f, 10f, 1f, 55f));
        // Ice crack: two dry clicks, high noise only
        HeroAttack(SfxType.FrostAttack, 0.09f, Hiss(5200f, 4200f, 1f, 70f, 1.5f), Hiss(6400f, 5000f, 0.8f, 55f, 1.5f, delay: 0.032f));
        HeroDash(SfxType.FrostDash, 0.14f, Hiss(6200f, 3400f, 1f, 16f, 1.2f));
        // A breathy puff of flame that flutters
        HeroAttack(SfxType.FoxfireAttack, 0.12f, Hiss(330f, 240f, 1f, 12f, 2.5f, attack: 0.012f), Tone(294f, 208f, 0.5f, 16f));
        HeroDash(SfxType.FoxfireDash, 0.16f, Hiss(420f, 220f, 1f, 8f, 2.5f, 28f), Tone(330f, 175f, 0.4f, 10f));
        // Electric crackle
        HeroAttack(SfxType.BoltAttack, 0.08f, Hiss(3600f, 2400f, 1f, 22f, 1f, 130f), Tone(125f, 110f, 0.5f, 22f, WaveType.Square));
        HeroDash(SfxType.BoltDash, 0.13f, Hiss(4000f, 2400f, 0.9f, 10f, 1f, 90f), Tone(150f, 75f, 0.6f, 12f, WaveType.Square));
        // A dull purse: three muffled knocks, each lower
        HeroAttack(SfxType.CoinAttack, 0.105f, Hiss(880f, 800f, 1f, 90f, 4f), Hiss(740f, 680f, 0.9f, 90f, 4f, delay: 0.030f), Hiss(620f, 570f, 0.8f, 80f, 4f, delay: 0.058f));
        HeroDash(SfxType.CoinDash, 0.16f, Hiss(1500f, 1350f, 1f, 80f, 4f), Hiss(1280f, 1150f, 1f, 80f, 4f, delay: 0.035f), Hiss(1080f, 980f, 1f, 80f, 4f, delay: 0.07f), Hiss(900f, 820f, 1f, 70f, 4f, delay: 0.105f));
        // A breath
        HeroAttack(SfxType.SpiritAttack, 0.12f, Hiss(1250f, 750f, 1f, 9f, 3f, attack: 0.030f));
        HeroDash(SfxType.SpiritDash, 0.16f, Hiss(1700f, 600f, 1f, 6f, 2.5f, attack: 0.040f));
        // A low cut
        HeroAttack(SfxType.ShadowAttack, 0.11f, Tone(165f, 62f, 1f, 16f, WaveType.Triangle), Hiss(480f, 200f, 0.6f, 24f));
        HeroDash(SfxType.ShadowDash, 0.16f, Tone(120f, 45f, 1f, 9f), Hiss(300f, 140f, 0.6f, 12f));

        // ── Powers (measured by test_hero_signatures.gd) ──
        // Anvil and a dull tear
        HeroPower(SfxType.SteelPower, 0.30f, [Tone(170f, 70f, 0.8f, 16f), Hiss(1500f, 500f, 1.5f, 15f, 1.2f, delay: 0.02f) with { Crackle = 110f }, .. Ring(365f, 1f, 11f, 0f, 1f, 2.76f, 5.4f)]);
        // The held cut of the Anvil Path: a heavy blade through the air, then the hammer
        HeroPower(SfxType.AnvilCut, 0.26f, [Hiss(1700f, 620f, 0.9f, 15f, 1.3f), Tone(150f, 62f, 1f, 14f, delay: 0.03f) with { Drive = 1.3f }, .. Ring(292f, 0.45f, 13f, 0.03f, 1f, 2.76f)]);
        // A low bell, then a softer one below it
        HeroPower(SfxType.StarPower, 0.35f, [.. Ring(494f, 1f, 9f, 0f, 1f, 2.0f), .. Ring(370f, 0.7f, 7f, 0.10f, 1f, 2.0f)]);
        // The form left behind: a dry knock, as from another room
        HeroAttack(SfxType.BoneStrike, 0.09f, Hiss(640f, 470f, 1f, 60f, 3f), Tone(148f, 96f, 0.6f, 40f, WaveType.Triangle), Hiss(480f, 390f, 0.5f, 70f, 3f, delay: 0.035f));
        // The hanging stars turn round: a breath drawn in, and two bells further away than the others
        HeroDash(SfxType.StarsHome, 0.24f, [Hiss(820f, 420f, 0.8f, 9f, 2f, attack: 0.03f), .. Ring(330f, 0.6f, 12f, 0.02f, 1f, 2.0f), .. Ring(277f, 0.4f, 11f, 0.08f, 1f)]);
        // A deep burst with crackle
        HeroPower(SfxType.FlamePower, 0.35f, Hiss(380f, 150f, 1f, 8f, 0.8f), Tone(90f, 38f, 0.9f, 8f) with { Drop = 12f }, Hiss(1900f, 1100f, 0.45f, 8f) with { Crackle = 70f });
        // Three cracks within 40 ms, then splinters
        HeroPower(SfxType.FrostPower, 0.24f, Hiss(4600f, 3600f, 1f, 75f, 1.4f), Hiss(5600f, 4300f, 0.9f, 70f, 1.4f, delay: 0.018f), Hiss(3900f, 3000f, 1f, 55f, 1.4f, delay: 0.038f), Hiss(5200f, 3600f, 0.4f, 16f, 1.2f, delay: 0.05f) with { Crackle = 170f });
        // A breath that swells, then a soft puff
        HeroPower(SfxType.FoxfirePower, 0.34f, Hiss(760f, 640f, 0.9f, 1f, 3f, attack: 0.16f), Hiss(420f, 200f, 0.9f, 18f, 1.5f, delay: 0.17f), Tone(262f, 175f, 0.45f, 8f, delay: 0.16f));
        // Snap and a short crackle
        HeroPower(SfxType.BoltPower, 0.24f, Hiss(3400f, 1900f, 1f, 45f), Hiss(3000f, 1700f, 0.7f, 13f) with { Crackle = 260f }, Tone(110f, 62f, 0.6f, 18f, WaveType.Square));
        // A dull iron toll, nothing like the bright coin pickup
        HeroPower(SfxType.CoinPower, 0.34f, [Hiss(700f, 520f, 0.6f, 50f, 1.5f), .. Ring(208f, 1f, 8f, 0f, 1f, 1.52f, 2.31f, 3.1f)]);
        // A breath that turns into a low cut
        HeroPower(SfxType.ShadowPower, 0.33f, Hiss(1200f, 800f, 0.8f, 5f, 2f, attack: 0.09f), Tone(150f, 48f, 1f, 11f, WaveType.Triangle, 0.12f), Hiss(420f, 180f, 0.6f, 16f, delay: 0.12f));

        // "The next one counts": a very quiet tick, its pitch is the element's
        Sound(SfxType.PowerReady, 1, 0.07f, HeroLoudness - 11f, Tone(560f, 540f, 1f, 55f, WaveType.Triangle), Hiss(900f, 800f, 0.4f, 90f, 2f));
        // The Sundered: a breath drawn in to a thud, and a shell that breaks into mist
        Sound(SfxType.FormBody, 1, 0.22f, HeroLoudness - 1f, Hiss(1000f, 420f, 1f, 4f, 2f, attack: 0.07f), Tone(105f, 50f, 0.9f, 14f, delay: 0.09f));
        Sound(SfxType.FormSoul, 1, 0.22f, HeroLoudness - 1f, Hiss(1900f, 1300f, 1f, 9f, 2f) with { Crackle = 120f }, Tone(330f, 262f, 0.35f, 9f));
    }

    /// <summary>
    /// What a sound measures (debug/test helper): length in s, loudness in dB (loudest 50 ms), pitch (the strongest
    /// sixth of an octave, Hz), centre (middle of its spectrum, Hz), tone (the strongest band's share, 0 to 1),
    /// high_tone (the strongest single band above 1 kHz, as a share) and rise (centre of the second half / the first).
    /// </summary>
    public Godot.Collections.Dictionary DebugSoundStats(string type) => DebugTakeStats(type, 0);

    /// <summary>How many takes a sound has (debug/test helper).</summary>
    public int DebugTakes(string type) => Enum.TryParse<SfxType>(type, out var t) && _sfxLibrary.TryGetValue(t, out var takes) ? takes.Length : 0;

    /// <summary>The same for one of a sound's takes (debug/test helper).</summary>
    public Godot.Collections.Dictionary DebugTakeStats(string type, int take)
    {
        if (take >= DebugTakes(type)) return new();
        var s = Samples(type, take);
        var (pitch, centre, tone, highTone) = Spectrum(s);
        int half = s.Length / 2;
        return new()
        {
            ["length"] = s.Length / (float)SampleRate, ["loudness"] = Mathf.LinearToDb(LoudestRms(s)),
            ["pitch"] = pitch, ["centre"] = centre, ["tone"] = tone, ["high_tone"] = highTone,
            ["rise"] = Spectrum(s[half..]).centre / Mathf.Max(1f, Spectrum(s[..half]).centre)
        };
    }

    /// <summary>
    /// How many ms of a sound stand out while another one plays from the same moment: in some band (a third of an octave,
    /// 20 ms) it is as strong as its own main band to within 12 dB and at least 6 dB over the other sound (debug/test helper).
    /// </summary>
    public int DebugHeardOver(string type, string other)
    {
        float[] a = Samples(type, 0), b = Samples(other, 0);
        int window = SampleRate / 50, ms = 0;
        for (int at = 0; at + window <= Math.Min(a.Length, b.Length); at += window)
        {
            double best = 0; var bands = new List<(double own, double over)>();
            for (float f = 60f; f < 9000f; f *= 1.26f)
            {
                double own = Power(a, at, window, f);
                bands.Add((own, Power(b, at, window, f)));
                best = Math.Max(best, own);
            }
            if (best > 0 && bands.Exists(x => x.own > best / 16 && x.own > x.over * 4)) ms += 20;
        }
        return ms;
    }

    private float[] Samples(string type, int take)
    {
        var data = _sfxLibrary[Enum.Parse<SfxType>(type)][take].Data;
        var s = new float[data.Length / 2];
        for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(data, i * 2) / 32768f;
        return s;
    }

    private static double Power(float[] s, int at, int window, float f)
    {
        double re = 0, im = 0, w = Math.Tau * f / SampleRate;
        for (int i = 0; i < window; i++)
        {
            double x = s[at + i] * (0.5 - 0.5 * Math.Cos(Math.Tau * i / window));
            re += x * Math.Cos(w * i); im += x * Math.Sin(w * i);
        }
        return re * re + im * im;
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
        Enum.TryParse<SfxType>(type, out var t) && _sfxLibrary.TryGetValue(t, out var takes) && takes[0].SaveToWav(path) == Error.Ok;
}
