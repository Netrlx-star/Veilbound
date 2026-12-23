using Godot;
using System;
using System.Linq;

namespace Veilbound.Systems;

public enum WaveType { Sine, Square, Triangle, Noise }

/// <summary>
/// One layer of a sound. A tone moves from `From` to `To` Hz; noise is a band around that pitch (`Width` 1 = wide, 6 = whistling).
/// `Drop`: the pitch falls fast and then slowly (0 = evenly). `Tail`: this share of it fades with `TailDecay` instead of `Decay`.
/// `Chop` switches it on and off that many times a second, `Crackle` breaks it into that many irregular snaps a second.
/// `Drive` clips it softly; `Delay` starts it later.
/// </summary>
public readonly record struct Layer(WaveType Wave, float From, float To, float Amp, float Decay,
    float Width = 1f, float Chop = 0f, float Delay = 0f, float Attack = 0.003f,
    float Drop = 0f, float Tail = 0f, float TailDecay = 6f, float Drive = 0f, float Crackle = 0f);

/// <summary>
/// Builds the game's sounds from layers. Pure: the caller hands in the random generator for the noise, so a sound is the
/// same every start, can be built on any thread, and never touches the generator the game's rules use.
/// </summary>
public static class SoundSynth
{
    public const int SampleRate = 44100;

    public static Layer Tone(float from, float to, float amp, float decay, WaveType wave = WaveType.Sine, float delay = 0f) =>
        new(wave, from, to, amp, decay, Delay: delay);
    public static Layer Hiss(float from, float to, float amp, float decay, float width = 1f, float chop = 0f, float delay = 0f, float attack = 0.003f) =>
        new(WaveType.Noise, from, to, amp, decay, width, chop, delay, attack);

    /// <summary>Struck metal, stone or ice: partials that aren't multiples of each other; the higher, the shorter.</summary>
    public static Layer[] Ring(float freq, float amp, float decay, float delay, params float[] ratios) =>
        ratios.Select((r, i) => new Layer(WaveType.Sine, freq * r, freq * r * 0.995f, amp / (1f + i), decay * (1f + 0.6f * i), Delay: delay)).ToArray();

    /// <summary>Another take of the same sound: a little higher or lower, longer or shorter. Take 0 is the recipe itself.</summary>
    public static Layer[] Take(Layer[] layers, int take, Random dice)
    {
        if (take == 0) return layers;
        float pitch = Around(dice, 0.03f);
        return layers.Select(l =>
        {
            float p = pitch * Around(dice, 0.012f);
            return l with { From = l.From * p, To = l.To * p, Decay = l.Decay * Around(dice, 0.08f), Delay = l.Delay * Around(dice, 0.10f) };
        }).ToArray();
    }

    private static float Around(Random dice, float spread) => 1f + (dice.NextSingle() * 2f - 1f) * spread;

    /// <summary>Mixes the layers and sets the loudest 50 ms to <paramref name="loudness"/> dBFS.</summary>
    public static float[] Build(Random noise, float seconds, float loudness, Layer[] layers)
    {
        int total = (int)(SampleRate * seconds);
        var mix = new float[total];
        foreach (var l in layers)
        {
            int first = (int)(l.Delay * SampleRate), count = total - first;
            if (count <= 0) continue;
            float phase = 0f, x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f, snap = 0f;
            var layer = new float[count];
            float power = 0f, snapFade = Mathf.Exp(-420f / SampleRate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate, v;
                float freq = l.Drop > 0f ? l.To + (l.From - l.To) * Mathf.Exp(-l.Drop * t) : Mathf.Lerp(l.From, l.To, i / (float)count);
                if (l.Wave == WaveType.Noise)
                {
                    // White noise through a band-pass (RBJ biquad) that follows the frequency
                    float w = Mathf.Tau * freq / SampleRate, alpha = Mathf.Sin(w) / (2f * l.Width), a0 = 1f + alpha;
                    float x = (float)(noise.NextDouble() * 2.0 - 1.0);
                    v = (alpha * x - alpha * x2 + 2f * Mathf.Cos(w) * y1 - (1f - alpha) * y2) / a0;
                    x2 = x1; x1 = x; y2 = y1; y1 = v;
                }
                else { phase += freq / SampleRate; v = Wave(l.Wave, phase, noise); }
                power += v * v;
                float env = (1f - l.Tail) * Mathf.Exp(-l.Decay * t);
                if (l.Tail > 0f) env += l.Tail * Mathf.Exp(-l.TailDecay * t);
                env *= Mathf.Min(1f, t / l.Attack);
                if (l.Chop > 0f && (t * l.Chop) % 1f > 0.45f) env *= 0.12f;
                if (l.Crackle > 0f)
                {
                    if (i == 0 || noise.NextSingle() < l.Crackle / SampleRate) snap = i == 0 ? 1f : 0.4f + 0.6f * noise.NextSingle();
                    env *= 0.10f + snap;
                    snap *= snapFade;
                }
                layer[i] = v * env;
            }
            // Equal strength before the envelope, so `Amp` means the same for a tone and for any noise band
            float level = l.Amp / Mathf.Max(1e-6f, Mathf.Sqrt(power / count));
            for (int i = 0; i < count; i++)
            {
                float v = layer[i] * level;
                mix[first + i] += l.Drive > 0f ? MathF.Tanh(v * l.Drive) / MathF.Tanh(l.Drive) : v;
            }
        }
        float gain = Mathf.DbToLinear(loudness) / Mathf.Max(1e-6f, LoudestRms(mix));
        int fade = SampleRate / 200;   // 5 ms, so the end doesn't click
        for (int i = 0; i < total; i++) mix[i] *= gain * Mathf.Min(1f, (total - i) / (float)fade);
        return mix;
    }

    public static float Wave(WaveType wave, float cycles, Random noise)
    {
        float frac = cycles - Mathf.Floor(cycles);
        return wave switch
        {
            WaveType.Sine => Mathf.Sin(frac * Mathf.Tau),
            WaveType.Square => frac < 0.5f ? 1.0f : -1.0f,
            WaveType.Triangle => 1.0f - 4.0f * Mathf.Abs(frac - 0.5f),
            WaveType.Noise => (float)(noise.NextDouble() * 2.0 - 1.0),
            _ => 0.0f
        };
    }

    /// <summary>What lies within an octave around a pitch (two band-passes in a row).</summary>
    public static float[] Octave(float[] s, float centre, int rate)
    {
        var o = (float[])s.Clone();
        float w = Mathf.Tau * centre / rate, alpha = Mathf.Sin(w) / (2f * 1.41f), a0 = 1f + alpha, c = 2f * Mathf.Cos(w);
        for (int pass = 0; pass < 2; pass++)
        {
            float x1 = 0f, x2 = 0f, y1 = 0f, y2 = 0f;
            for (int i = 0; i < o.Length; i++)
            {
                float x = o[i], y = (alpha * x - alpha * x2 + c * y1 - (1f - alpha) * y2) / a0;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                o[i] = y;
            }
        }
        return o;
    }

    /// <summary>The loudest 50 ms.</summary>
    public static float LoudestRms(float[] s, int rate = SampleRate)
    {
        int window = Mathf.Min(s.Length, rate / 20);
        double sum = 0, best = 0;
        for (int i = 0; i < s.Length; i++)
        {
            sum += s[i] * s[i];
            if (i >= window) sum -= s[i - window] * s[i - window];
            best = Math.Max(best, sum);
        }
        return (float)Math.Sqrt(best / window);
    }
}
