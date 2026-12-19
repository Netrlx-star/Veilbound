using Godot;
using System;
using System.Collections.Generic;

namespace Veilbound.Systems;

public enum SfxType
{
    Shoot,
    Slash,
    Parry,
    EnemyHit,
    EnemyCrit,
    EnemyDeath,
    PlayerHurt,
    Coin,
    Pickup,
    BombExplosion,
    ItemFanfare,
    RoomClear,
    DoorUnlock,
    BossIntro,
    Victory,
    UiClick,
    UiHover,
    Dash
}

/// <summary>
/// Zero-asset procedural audio synthesizer and bus manager autoload.
/// Generates 16-bit PCM waveforms in memory at startup for combat SFX and dark ambient dungeon music,
/// routing cleanly through Godot's Master / SFX / Music audio buses.
/// </summary>
public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    private enum WaveType { Sine, Square, Triangle, Noise }

    private const int SampleRate = 44100;
    private const int PoolSize = 14;

    private readonly Dictionary<SfxType, AudioStreamWav> _sfxLibrary = new();
    private readonly List<AudioStreamPlayer> _sfxPool = new();
    private AudioStreamPlayer _musicPlayer;
    private AudioStreamWav _musicStream;
    private int _poolIndex = 0;

    private int _coinStreak = 0;
    private double _coinStreakTimer = 0.0;
    private readonly Dictionary<SfxType, double> _lastPlayedTime = new();

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        EnsureAudioBuses();
        SettingsManager.Instance?.LoadSettings();

        BuildSfxLibrary();
        BuildPlayerPool();
        StartAmbientMusic();
    }

    public override void _ExitTree()
    {
        if (_musicPlayer != null)
        {
            _musicPlayer.Stop();
            _musicPlayer.Stream = null;
        }
        foreach (var player in _sfxPool)
        {
            player.Stop();
            player.Stream = null;
        }
        _sfxPool.Clear();
        foreach (var kv in _sfxLibrary)
        {
            kv.Value?.Dispose();
        }
        _sfxLibrary.Clear();
        _musicStream?.Dispose();
        _musicStream = null;
        if (Instance == this) Instance = null;
    }

    public override void _Process(double delta)
    {
        if (_coinStreakTimer > 0.0)
        {
            _coinStreakTimer -= delta;
            if (_coinStreakTimer <= 0.0)
            {
                _coinStreak = 0;
            }
        }
    }

    private static void EnsureAudioBuses()
    {
        EnsureBus("SFX", "Master");
        EnsureBus("Music", "Master");
    }

    private static void EnsureBus(string busName, string sendTo)
    {
        if (AudioServer.GetBusIndex(busName) >= 0) return;
        int idx = AudioServer.BusCount;
        AudioServer.AddBus(idx);
        AudioServer.SetBusName(idx, busName);
        AudioServer.SetBusSend(idx, sendTo);
    }

    private void BuildPlayerPool()
    {
        for (int i = 0; i < PoolSize; i++)
        {
            var player = new AudioStreamPlayer
            {
                Name = $"SfxPlayer_{i}",
                Bus = "SFX"
            };
            AddChild(player);
            _sfxPool.Add(player);
        }

        _musicPlayer = new AudioStreamPlayer
        {
            Name = "AmbientMusicPlayer",
            Bus = "Music",
            VolumeDb = -7.0f
        };
        AddChild(_musicPlayer);
    }

    private void BuildSfxLibrary()
    {
        _sfxLibrary[SfxType.Shoot] = SynthesizeSweep(WaveType.Triangle, 500f, 190f, 0.085f, 0.28f, expDecay: 14f);
        _sfxLibrary[SfxType.Slash] = SynthesizeLayered(
            (WaveType.Noise, 0f, 0f, 0.14f, 0.20f, 16f),
            (WaveType.Triangle, 280f, 95f, 0.13f, 0.28f, 12f)
        );
        _sfxLibrary[SfxType.Parry] = SynthesizeLayered(
            (WaveType.Square, 1080f, 1680f, 0.20f, 0.18f, 11f),
            (WaveType.Sine, 1620f, 2160f, 0.22f, 0.22f, 9f)
        );
        _sfxLibrary[SfxType.EnemyHit] = SynthesizeSweep(WaveType.Square, 250f, 95f, 0.075f, 0.20f, expDecay: 18f);
        _sfxLibrary[SfxType.EnemyCrit] = SynthesizeLayered(
            (WaveType.Square, 360f, 140f, 0.11f, 0.22f, 12f),
            (WaveType.Sine, 880f, 1180f, 0.14f, 0.22f, 10f)
        );
        _sfxLibrary[SfxType.EnemyDeath] = SynthesizeLayered(
            (WaveType.Triangle, 190f, 52f, 0.18f, 0.30f, 9f),
            (WaveType.Noise, 0f, 0f, 0.11f, 0.14f, 16f)
        );
        _sfxLibrary[SfxType.PlayerHurt] = SynthesizeLayered(
            (WaveType.Square, 155f, 58f, 0.20f, 0.28f, 10f),
            (WaveType.Noise, 0f, 0f, 0.12f, 0.16f, 15f)
        );
        _sfxLibrary[SfxType.Coin] = SynthesizeSequence(WaveType.Sine, new[] { (987.77f, 0.055f), (1318.51f, 0.13f) }, 0.30f);
        _sfxLibrary[SfxType.Pickup] = SynthesizeSequence(WaveType.Triangle, new[] { (523.25f, 0.06f), (783.99f, 0.12f) }, 0.30f);
        _sfxLibrary[SfxType.BombExplosion] = SynthesizeLayered(
            (WaveType.Sine, 85f, 28f, 0.45f, 0.46f, 5.5f),
            (WaveType.Noise, 0f, 0f, 0.48f, 0.32f, 6.0f)
        );
        _sfxLibrary[SfxType.ItemFanfare] = SynthesizeSequence(WaveType.Triangle, new[]
        {
            (523.25f, 0.08f), (659.25f, 0.08f), (783.99f, 0.08f), (1046.50f, 0.24f)
        }, 0.34f);
        _sfxLibrary[SfxType.RoomClear] = SynthesizeSequence(WaveType.Sine, new[]
        {
            (440.0f, 0.09f), (554.37f, 0.09f), (659.25f, 0.20f)
        }, 0.30f);
        _sfxLibrary[SfxType.DoorUnlock] = SynthesizeSequence(WaveType.Square, new[]
        {
            (320f, 0.045f), (640f, 0.08f)
        }, 0.18f);
        _sfxLibrary[SfxType.BossIntro] = SynthesizeLayered(
            (WaveType.Triangle, 110.0f, 82.4f, 0.72f, 0.38f, 2.8f),
            (WaveType.Square, 164.8f, 123.5f, 0.72f, 0.16f, 3.2f)
        );
        _sfxLibrary[SfxType.Victory] = SynthesizeSequence(WaveType.Triangle, new[]
        {
            (587.33f, 0.10f), (739.99f, 0.10f), (880.00f, 0.12f), (1174.66f, 0.35f)
        }, 0.36f);
        _sfxLibrary[SfxType.UiClick] = SynthesizeSweep(WaveType.Sine, 720f, 480f, 0.04f, 0.18f, expDecay: 24f);
        _sfxLibrary[SfxType.UiHover] = SynthesizeSweep(WaveType.Triangle, 1180f, 980f, 0.022f, 0.10f, expDecay: 42f); // soft tick
        _sfxLibrary[SfxType.Dash] = SynthesizeLayered(
            (WaveType.Noise, 0f, 0f, 0.16f, 0.20f, 11f),
            (WaveType.Sine, 640f, 190f, 0.14f, 0.14f, 13f)
        );
    }

    private void StartAmbientMusic()
    {
        if (_musicPlayer == null) return;
        _musicStream = SynthesizeDarkDungeonLoop();
        _musicPlayer.Stream = _musicStream;
        _musicPlayer.Play();
    }

    // ══════════════════════════════════════════════
    //  PUBLIC PLAYBACK TRIGGERS
    // ══════════════════════════════════════════════

    public void PlaySfx(SfxType type, float pitchVariance = 0.05f, float volumeDb = 0.0f, double minIntervalSec = 0.025)
    {
        if (!_sfxLibrary.TryGetValue(type, out var stream) || _sfxPool.Count == 0) return;

        double now = Time.GetTicksMsec() / 1000.0;
        if (_lastPlayedTime.TryGetValue(type, out double last) && (now - last) < minIntervalSec)
            return;
        _lastPlayedTime[type] = now;

        float pitch = pitchVariance > 0.0f
            ? (float)GD.RandRange(1.0 - pitchVariance, 1.0 + pitchVariance)
            : 1.0f;

        PlayStreamInternal(stream, pitch, volumeDb);
    }

    public void PlayCoin()
    {
        if (!_sfxLibrary.TryGetValue(SfxType.Coin, out var stream) || _sfxPool.Count == 0) return;
        float pitch = 1.0f + Mathf.Min(6, _coinStreak) * 0.035f;
        _coinStreak++;
        _coinStreakTimer = 1.2;
        PlayStreamInternal(stream, pitch, -1.0f);
    }

    private void PlayStreamInternal(AudioStreamWav stream, float pitchScale, float volumeDb)
    {
        var player = _sfxPool[_poolIndex];
        _poolIndex = (_poolIndex + 1) % _sfxPool.Count;
        player.Stop();
        player.Stream = stream;
        player.PitchScale = pitchScale;
        player.VolumeDb = volumeDb;
        player.Play();
    }

    // ══════════════════════════════════════════════
    //  PROCEDURAL WAVEFORM SYNTHESIS (16-BIT PCM)
    // ══════════════════════════════════════════════

    private static AudioStreamWav SynthesizeSweep(WaveType wave, float startFreq, float endFreq, float duration, float amplitude, float expDecay)
    {
        int totalSamples = Mathf.Max(1, (int)(SampleRate * duration));
        float[] samples = new float[totalSamples];
        float phase = 0.0f;

        for (int i = 0; i < totalSamples; i++)
        {
            float progress = i / (float)totalSamples;
            float t = i / (float)SampleRate;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            phase += freq / SampleRate;
            float env = Mathf.Exp(-expDecay * t) * Mathf.Min(1.0f, i / (SampleRate * 0.004f));
            samples[i] = SampleWave(wave, phase) * env * amplitude;
        }

        return CreateWav(samples);
    }

    private static AudioStreamWav SynthesizeLayered(params (WaveType wave, float startFreq, float endFreq, float dur, float amp, float decay)[] layers)
    {
        float maxDur = 0.05f;
        foreach (var l in layers) maxDur = Mathf.Max(maxDur, l.dur);
        int totalSamples = Mathf.Max(1, (int)(SampleRate * maxDur));
        float[] mix = new float[totalSamples];

        foreach (var (wave, startFreq, endFreq, dur, amp, decay) in layers)
        {
            int count = Mathf.Min(totalSamples, Mathf.Max(1, (int)(SampleRate * dur)));
            float phase = 0.0f;
            for (int i = 0; i < count; i++)
            {
                float progress = i / (float)count;
                float t = i / (float)SampleRate;
                float freq = Mathf.Lerp(startFreq, endFreq, progress);
                phase += freq / SampleRate;
                float env = Mathf.Exp(-decay * t) * Mathf.Min(1.0f, i / (SampleRate * 0.004f));
                mix[i] += SampleWave(wave, phase) * env * amp;
            }
        }

        return CreateWav(mix);
    }

    private static AudioStreamWav SynthesizeSequence(WaveType wave, (float freq, float dur)[] notes, float amplitude)
    {
        float totalDur = 0.0f;
        foreach (var n in notes) totalDur += n.dur;
        int totalSamples = Mathf.Max(1, (int)(SampleRate * totalDur));
        float[] samples = new float[totalSamples];

        int cursor = 0;
        foreach (var (freq, dur) in notes)
        {
            int count = Mathf.Min(totalSamples - cursor, Mathf.Max(1, (int)(SampleRate * dur)));
            float phase = 0.0f;
            for (int i = 0; i < count; i++)
            {
                float progress = i / (float)count;
                phase += freq / SampleRate;
                float attack = Mathf.Min(1.0f, i / (SampleRate * 0.005f));
                float env = (1.0f - progress * 0.85f) * attack;
                samples[cursor + i] = SampleWave(wave, phase) * env * amplitude;
            }
            cursor += count;
        }

        return CreateWav(samples);
    }

    /// <summary>
    /// Generates a seamless 8-second dark-fantasy minor drone with harmonic shimmer & subtle heartbeat pulse.
    /// Integer harmonic cycles across 8 seconds guarantee zero seam click on loop wrap.
    /// </summary>
    private static AudioStreamWav SynthesizeDarkDungeonLoop()
    {
        const float loopSeconds = 8.0f;
        int totalSamples = (int)(SampleRate * loopSeconds);
        float[] mix = new float[totalSamples];

        // Exact integer cycle counts over 8s -> ~73.5 Hz (D2), ~110 Hz (A2), ~175 Hz (F3)
        float fRoot = 588.0f / loopSeconds;   // 73.5 Hz
        float fFifth = 880.0f / loopSeconds;  // 110.0 Hz
        float fMinor3 = 1398.0f / loopSeconds; // 174.75 Hz
        float fPad = 2352.0f / loopSeconds;    // 294.0 Hz (D4)

        for (int i = 0; i < totalSamples; i++)
        {
            float t = i / (float)SampleRate;
            float lfoSlow = 0.5f + 0.5f * Mathf.Sin(Mathf.Tau * (2.0f / loopSeconds) * t);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Mathf.Tau * (8.0f / loopSeconds) * t);

            float root = Mathf.Sin(Mathf.Tau * fRoot * t) * 0.16f * pulse;
            float subFifth = SampleWave(WaveType.Triangle, fFifth * t) * 0.09f;
            float minorPad = Mathf.Sin(Mathf.Tau * fMinor3 * t) * (0.04f + 0.03f * lfoSlow);
            float highShimmer = Mathf.Sin(Mathf.Tau * fPad * t) * (0.025f * (1.0f - lfoSlow));

            mix[i] = root + subFifth + minorPad + highShimmer;
        }

        var wav = CreateWav(mix);
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0;
        wav.LoopEnd = totalSamples;
        return wav;
    }

    private static float SampleWave(WaveType wave, float cycles)
    {
        float frac = cycles - Mathf.Floor(cycles);
        return wave switch
        {
            WaveType.Sine => Mathf.Sin(frac * Mathf.Tau),
            WaveType.Square => frac < 0.5f ? 1.0f : -1.0f,
            WaveType.Triangle => 1.0f - 4.0f * Mathf.Abs(frac - 0.5f),
            WaveType.Noise => (float)GD.RandRange(-1.0, 1.0),
            _ => 0.0f
        };
    }

    private static AudioStreamWav CreateWav(float[] samples)
    {
        byte[] pcmBytes = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            float clamped = Mathf.Clamp(samples[i], -0.95f, 0.95f);
            short val = (short)(clamped * short.MaxValue);
            pcmBytes[i * 2] = (byte)(val & 0xFF);
            pcmBytes[i * 2 + 1] = (byte)((val >> 8) & 0xFF);
        }

        return new AudioStreamWav
        {
            Data = pcmBytes,
            Format = AudioStreamWav.FormatEnum.Format16Bits,
            MixRate = SampleRate,
            Stereo = false
        };
    }
}
