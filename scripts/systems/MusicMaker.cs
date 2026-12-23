using System;

namespace Veilbound.Systems;

/// <summary>
/// Calculates the music: two pieces ("slow" and "driven") in five parts each, and a quiet sound for each kind of place.
/// Both pieces share tempo and chords, so any part of one fits any part of the other. Pure: no Godot objects and
/// generators of its own, so it can run on another thread.
/// </summary>
public static class MusicMaker
{
    public const int Rate = 22050, Parts = 5, Pieces = 2, Places = 4;
    public const float Bpm = 88f, Bar = 4f * 60f / Bpm, Round = 8f * Bar;
    public const int Strings = 0, Harp = 1, Pulse = 2, Drums = 3, Strokes = 4;
    private const float PlaceSeconds = 14f;

    // Eight bars: the bass note and its chord (MIDI numbers, 62 = D4). The last bar leads back to the first
    private static readonly (int bass, int[] chord)[] Bars =
    [
        (38, [50, 57, 62, 65]), (38, [50, 57, 62, 65]), (34, [50, 58, 62, 65]), (31, [50, 55, 58, 62]),
        (38, [50, 57, 62, 65]), (29, [48, 53, 57, 60]), (31, [50, 55, 58, 62]), (33, [49, 52, 57, 64]),
    ];

    /// <summary>What one piece plays: harp (bar, beat, note), pulse (steps above the bass, -1 = rest), beats of drums and strokes.</summary>
    private sealed record Piece((int bar, float beat, int note)[] Harp, int[] Pulse, float[] Kick, float[] Tom, float Hats, float[] Strokes);

    private static readonly Piece[] Both =
    [
        new([(0, 0, 62), (0, 1.5f, 65), (0, 3, 69), (1, 1, 67), (1, 2.5f, 65), (2, 0, 70), (2, 1.5f, 69), (2, 3, 65), (3, 1, 67), (3, 2.5f, 62),
             (4, 0, 69), (4, 1.5f, 65), (4, 3, 62), (5, 1, 60), (5, 2.5f, 65), (6, 0, 67), (6, 1.5f, 70), (6, 3, 69), (7, 1, 64), (7, 2.5f, 61)],
            [0, -1, 12, -1, 7, -1, 12, -1], [0, 2.5f], [1.5f, 3.5f], 0.5f, [0, 0.75f, 1.5f, 2, 2.75f, 3.5f]),
        new([(0, 0, 62), (0, 3, 64), (1, 0, 65), (1, 3, 64), (2, 0, 65), (2, 2, 62), (3, 0, 62), (3, 3, 58),
             (4, 0, 69), (4, 3, 67), (5, 0, 65), (5, 2, 60), (6, 0, 67), (6, 2, 70), (7, 0, 69), (7, 2, 64)],
            [0, 0, 12, 0, 7, 0, 12, 7], [0, 1.5f, 2.5f], [1, 3, 3.5f], 0.25f, [0, 0.5f, 1, 1.75f, 2, 2.5f, 3, 3.75f]),
    ];

    // Strength of the hall and loudness (dBFS, average) of each part
    private static readonly float[] Hall = [0.30f, 0.55f, 0.22f, 0.20f, 0.25f], Level = [-25f, -30f, -30f, -28f, -26f];

    /// <summary>One part of one piece as 16-bit stereo, or null when <paramref name="stop"/> said so.</summary>
    public static byte[] Part(int part, int piece, Func<bool> stop)
    {
        var s = new Sheet((int)Math.Round(Round * Rate), 7 + part * 31 + piece * 101);
        var p = Both[piece];
        const float beat = Bar / 4f;
        for (int b = 0; b < Bars.Length && !stop(); b++)
        {
            float t = b * Bar;
            var (bass, chord) = Bars[b];
            switch (part)
            {
                case Strings:
                    s.String(t - 0.4f, Bar + 1.6f, bass, 0.20f, 0f, 1.15f);
                    for (int i = 0; i < 4; i++) s.String(t - 0.4f, Bar + 1.6f, chord[i], 0.055f, -0.6f + 0.4f * i, 1f);
                    break;
                case Harp:
                    foreach (var h in p.Harp)
                        if (h.bar == b) s.Pluck(t + h.beat * beat, h.note, 0.75f, h.note % 5 / 5f - 0.4f, 0.996f, 3.2f);
                    break;
                case Pulse:
                    for (int i = 0; i < 8; i++)
                        if (p.Pulse[i] >= 0) s.Pluck(t + i * beat / 2f, bass + 12 + p.Pulse[i], i % 4 != 0 ? 0.55f : 0.8f, i % 2 != 0 ? 0.25f : -0.25f, 0.985f, 0.9f);
                    break;
                case Drums:
                    foreach (float k in p.Kick) s.Drum(t + k * beat, 120f, 52f, 7f, 0.75f, 0f, 0.7f);
                    foreach (float k in p.Tom) s.Drum(t + k * beat, 190f, 105f, 11f, 0.34f, k % 2 != 0 ? 0.35f : -0.3f, 1f);
                    for (float x = 0; x < 4; x += p.Hats) s.Shake(t + x * beat, (x % 1 != 0 ? 0.22f : 0.42f) * (0.85f + 0.3f * s.Dice()), 0.3f);
                    if (b == 7) for (int i = 0; i < 4; i++) s.Drum(t + (3f + i * 0.25f) * beat, 210f - i * 22f, 120f - i * 14f, 10f, 0.32f + 0.05f * i, -0.3f + 0.2f * i, 1f);
                    break;
                default:
                    for (int i = 0; i < p.Strokes.Length; i++)
                        foreach (int up in new[] { 0, 12, 19 })
                            s.Bow(t + p.Strokes[i] * beat, bass + up, i == 0 ? 0.143f : 0.104f, up == 0 ? 0f : up == 12 ? -0.35f : 0.35f);
                    s.Drum(t, 95f, 38f, 3.6f, 0.85f, 0f, 0.9f);
                    s.String(t - 0.2f, Bar + 0.8f, chord[1] + (b % 2 != 0 ? 0 : 12), 0.05f, 0.5f, 1.3f);
                    s.String(t - 0.2f, Bar + 0.8f, chord[2], 0.05f, -0.5f, 1.3f);
                    break;
            }
        }
        return stop() ? null : s.Finish(Hall[part], Level[part]);
    }

    /// <summary>The sound of a place (one channel: it is hardly louder than silence), in the order of RoomThemeType: dripping stone, a far hum, dry wind, embers.</summary>
    public static byte[] Place(int place, Func<bool> stop)
    {
        var s = new Sheet((int)(PlaceSeconds * Rate), 900 + place);
        switch (place)
        {
            case 0:
                s.Wind(170f, 60f, 1, 0.25f);
                foreach (var (t, f) in new[] { (0.7f, 740f), (3.1f, 620f), (3.5f, 890f), (6.4f, 700f), (9.2f, 560f), (10.9f, 820f), (12.6f, 660f) })
                    s.Drip(t, f, 0.45f + 0.4f * s.Dice(), s.Dice() * 1.4f - 0.7f);
                break;
            case 1:
                foreach (var (f, a) in new[] { (146.8f, 0.5f), (220f, 0.35f), (293.7f, 0.22f), (440f, 0.10f) }) s.Hum(f, a);
                s.Wind(700f, 250f, 2, 0.12f);
                break;
            case 2:
                s.Wind(420f, 260f, 3, 1f);
                break;
            default:
                s.Wind(120f, 40f, 2, 0.5f);
                for (int i = 0; i < 90; i++) s.Snap(s.Dice() * PlaceSeconds, 0.1f + 0.7f * s.Dice() * s.Dice(), s.Dice() * 1.2f - 0.6f);
                break;
        }
        return stop() ? null : s.Finish(place is 0 or 1 ? 0.5f : 0.15f, -44f, mono: true);
    }

    /// <summary>Two channels of a loop. Everything is written round its end, so tails sound on into the start.</summary>
    private sealed class Sheet(int length, int seed)
    {
        private readonly float[] _l = new float[length], _r = new float[length];
        private readonly Random _dice = new(seed);

        public float Dice() => _dice.NextSingle();
        private float Noise() => _dice.NextSingle() * 2f - 1f;
        private static double Hz(int note) => 440.0 * Math.Pow(2.0, (note - 69) / 12.0);

        private void Add(float at, float seconds, float pan, Func<float, float> sound)
        {
            int start = (int)Math.Round(at * Rate) % length, n = (int)(seconds * Rate);
            if (start < 0) start += length;
            float a = MathF.Cos((pan + 1f) * MathF.PI / 4f), b = MathF.Sin((pan + 1f) * MathF.PI / 4f);
            for (int i = 0, k = start; i < n; i++)
            {
                float v = sound(i / (float)Rate);
                _l[k] += v * a;
                _r[k] += v * b;
                if (++k == length) k = 0;
            }
        }

        /// <summary>A warm string: harmonics that fade with height, two voices slightly apart, slow in and out.</summary>
        public void String(float at, float seconds, int note, float amp, float pan, float bright)
        {
            foreach (float d in new[] { -0.0022f, 0.0019f })
            {
                double f = Hz(note) * (1.0 + d), ph = Dice() * Math.Tau;
                float vib = 4.2f + Dice();
                int most = (int)Math.Min(6, Math.Ceiling(1500.0 / f) - 1);
                var strength = new float[most + 1];
                for (int h = 1; h <= most; h++) strength[h] = MathF.Pow(h, -2.1f / bright);
                Add(at, seconds, pan + d * 160f, x =>
                {
                    float env = Math.Min(1f, x / 1.1f) * Math.Min(1f, (seconds - x) / 1.3f);
                    double w = Math.Tau * f * x + ph + 0.12 * Math.Sin(Math.Tau * vib * x);
                    double v = 0;
                    for (int h = 1; h <= most; h++) v += Math.Sin(w * h) * strength[h];
                    return (float)v * env * amp;
                });
            }
        }

        /// <summary>A plucked string (Karplus-Strong) with a soft start.</summary>
        public void Pluck(float at, int note, float amp, float pan, float damp, float seconds)
        {
            var ring = new float[(int)Math.Round(Rate / Hz(note))];
            float y = 0f, mean = 0f, last = 0f;
            for (int i = 0; i < ring.Length; i++) { y += 0.16f * (Noise() - y); ring[i] = y; mean += y / ring.Length; }
            for (int i = 0; i < ring.Length; i++) ring[i] -= mean;
            int j = 0;
            Add(at, seconds, pan, x =>
            {
                float v = ring[j];
                ring[j] = (v + last) * 0.5f * damp;
                last = v;
                if (++j == ring.Length) j = 0;
                return v * amp * Math.Min(1f, x / 0.008f) * Math.Min(1f, (seconds - x) / 0.1f);
            });
        }

        public void Drum(float at, float from, float to, float decay, float amp, float pan, float skin)
        {
            float phase = 0f, low = 0f, seconds = Math.Min(1.4f, 6f / decay);
            Add(at, seconds, pan, x =>
            {
                phase += (to + (from - to) * MathF.Exp(-26f * x)) / Rate;
                low += 0.22f * (Noise() - low);
                return amp * (MathF.Sin(MathF.Tau * phase) * MathF.Exp(-decay * x) + skin * low * MathF.Exp(-55f * x))
                    * Math.Min(1f, x / 0.002f) * Math.Min(1f, (seconds - x) / 0.03f);
            });
        }

        public void Shake(float at, float amp, float pan)
        {
            float a = 0f, b = 0f;
            Add(at, 0.09f, pan, x =>
            {
                float n = Noise();
                a += 0.5f * (n - a);
                b += 0.2f * (n - b);
                return amp * (a - b) * MathF.Exp(-50f * x) * Math.Min(1f, x / 0.006f);
            });
        }

        /// <summary>A short, heavy stroke of the bow.</summary>
        public void Bow(float at, int note, float amp, float pan)
        {
            double f = Hz(note), ph = Dice() * Math.Tau;
            Add(at, 0.34f, pan, x =>
            {
                double v = 0;
                for (int h = 1; h <= 9 && f * h < 1300.0; h++) v += Math.Sin(Math.Tau * f * h * x + ph * h) / h;
                return amp * (float)v * Math.Min(1f, x / 0.012f) * MathF.Exp(-6.5f * x) * Math.Min(1f, (0.34f - x) / 0.04f);
            });
        }

        /// <summary>Noise under a slowly moving low-pass. The same noise twice, so the loop's end meets its start.</summary>
        public void Wind(float middle, float sway, int gusts, float amp)
        {
            foreach (var ch in new[] { _l, _r })
            {
                var noise = new float[length];
                for (int i = 0; i < length; i++) noise[i] = Noise();
                float a = 0f, b = 0f, shift = Dice();
                for (int pass = 0; pass < 2; pass++)
                    for (int i = 0; i < length; i++)
                    {
                        float gust = MathF.Sin(MathF.Tau * (gusts * i / (float)length + shift));
                        float k = MathF.Tau * (middle + sway * gust) / Rate;
                        a += k * (noise[i] - a);
                        b += k * (a - b);
                        if (pass == 1) ch[i] += b * amp * (0.65f + 0.35f * gust);
                    }
            }
        }

        /// <summary>A steady tone that swells once a loop; it makes whole swings, so it has no seam.</summary>
        public void Hum(float freq, float amp)
        {
            double swings = Math.Round(freq * length / Rate);
            float shift = Dice();
            for (int i = 0; i < length; i++)
            {
                double at = i / (double)length;
                float v = amp * 0.1f * (float)(Math.Sin(Math.Tau * swings * at) * (0.6 + 0.4 * Math.Sin(Math.Tau * (at + shift))));
                _l[i] += v;
                _r[i] += v;
            }
        }

        public void Drip(float at, float freq, float amp, float pan)
        {
            float phase = 0f;
            Add(at, 0.22f, pan, x =>
            {
                phase += freq * (0.82f + 0.18f * MathF.Exp(-40f * x)) / Rate;
                return amp * 0.3f * MathF.Sin(MathF.Tau * phase) * MathF.Exp(-30f * x) * Math.Min(1f, x / 0.004f) * Math.Min(1f, (0.22f - x) / 0.03f);
            });
        }

        public void Snap(float at, float amp, float pan)
        {
            float low = 0f, decay = 250f + 500f * Dice();
            Add(at, 0.03f, pan, x => { low += 0.4f * (Noise() - low); return amp * low * MathF.Exp(-decay * x) * Math.Min(1f, x / 0.001f); });
        }

        /// <summary>The hall (four echoes that feed themselves, darker each time), the loudness, and 16 bits.</summary>
        public byte[] Finish(float hall, float level, bool mono = false)
        {
            Echo(_l, hall, 1557, 1617, 1491, 1422);
            Echo(_r, hall, 1580, 1640, 1514, 1445);
            if (mono) for (int i = 0; i < length; i++) _l[i] = _r[i] = (_l[i] + _r[i]) / 2f;
            double power = 0;
            for (int i = 0; i < length; i++) power += _l[i] * _l[i] + _r[i] * _r[i];
            float gain = (float)(Math.Pow(10.0, level / 20.0) / Math.Sqrt(Math.Max(1e-12, power / length / 2.0)));
            int frame = mono ? 2 : 4;
            var pcm = new byte[length * frame];
            for (int i = 0; i < length; i++)
            {
                Put(pcm, i * frame, _l[i] * gain);
                if (!mono) Put(pcm, i * frame + 2, _r[i] * gain);
            }
            return pcm;
        }

        private static void Put(byte[] pcm, int at, float v)
        {
            short s = (short)Math.Round(Math.Clamp(v, -0.98f, 0.98f) * short.MaxValue);
            pcm[at] = (byte)(s & 0xFF);
            pcm[at + 1] = (byte)((s >> 8) & 0xFF);
        }

        private void Echo(float[] ch, float amount, params int[] times)
        {
            var wet = new float[length];
            foreach (int time in times)
            {
                var ring = new float[(int)Math.Round(time * (double)Rate / 44100 * 2.1)];
                float low = 0f;
                int j = 0;
                for (int pass = 0; pass < 2; pass++)   // twice, so the start already has the tail of the end
                    for (int i = 0; i < length; i++)
                    {
                        float o = ring[j];
                        low += 0.38f * (o - low);
                        ring[j] = ch[i] + low * 0.84f;
                        if (++j == ring.Length) j = 0;
                        if (pass == 1) wet[i] += o * 0.25f;
                    }
            }
            for (int i = 0; i < length; i++) ch[i] += wet[i] * amount;
        }
    }
}
