using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static Veilbound.Systems.SoundSynth;

namespace Veilbound.Systems;

public enum SfxType
{
    Shoot,
    Slash,
    Parry,        // a real one: a boss's strike or a bullet turned back by the blade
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
    Dash,
    // Boss warnings: one per attack family, always the same, so fights can be learnt by ear
    WarnBlade,    // sweeps
    WarnCharge,   // charges
    WarnSlam,     // leaps
    WarnVolley,   // aimed fans
    WarnRing,     // rings of tears
    WarnSpin,     // spirals
    WarnSky,      // things that fall on you
    WarnSilk,     // webs, eggs, threads
    WarnVanish,   // teleports
    WarnWall,     // Verdict Wall
    GoldCue,      // the "ting" before a strike that can be parried
    AimLock,      // an aimed warning stops following
    PhaseShift,
    VeilBreak,
    BossDeath,
    // One attack and one dash sound per element (recipes in HeroSounds.cs)
    StarAttack, StarDash,
    SteelAttack, SteelDash,
    FlameAttack, FlameDash,
    FrostAttack, FrostDash,
    FoxfireAttack, FoxfireDash,
    BoltAttack, BoltDash,
    CoinAttack, CoinDash,
    SpiritAttack, SpiritDash,
    ShadowAttack, ShadowDash,
    // Hits in layers, and events of their own (recipes in HitSounds.cs)
    HitTick, HitLight, HitMedium, HitHeavy,
    MatFlesh, MatSlime, MatWings, MatStone, MatShell, MatMetal,   // the order of HitMaterial
    KillWet, KillHeavy, KillBrittle,
    WallHit, PotBreak, RockBreak, OrbPop, WebBreak, EggBreak, EggLay,
    WardBreak, CoinHit, BombPlace, BombFuse, NotPossible,
    Bell, Bellshatter, Horn, Fireball, Censer,
    SlimeLeap, SlimeLand, ChargerWarn, EnemyDash, ChargerCrash,
    BossRush, BossImpact, BossBurst,
    DoorClose, DoorOpen, NextFloor, Defeat,
    ShooterWarn,
    // One sound per power (recipes in HeroSounds.cs)
    SteelPower,
    StarPower,
    FlamePower,
    FrostPower,
    FoxfirePower,
    BoltPower,
    CoinPower,
    ShadowPower,
    PowerReady,   // "the next one counts"
    FormBody, FormSoul,
    RoomSwell,    // the last kill of a room, just before the chime
    Heartbeat,    // low health
    HeartPickup, BombPickup, KeyPickup,
    FanfareCommon, FanfareRare,   // from a pedestal; ItemFanfare is the uncommon one
    // Bosses, each blow its own, and the bullet patterns (recipes in HitSounds.cs)
    StoneSwing, CinderBlast,
    SilkSnap, NeedleSting,
    GreatBlade, WallCrash, WingBeat,
    BurstFan, BurstRing, BurstSpiral,
    BossCrack,    // a part comes off a beaten boss
    GuardWarn, GuardBlow,
    AnvilCut,   // the held cut of a Path (HeroSounds.cs)
    StarsHome,  // the hanging stars of a Path fly back
    BoneStrike, // the form left behind strikes
    WarnHusk, ShellBreak, WarnHeave,   // the Weaver's empty skin lights up, and breaks; the Goliath tears up a slab
    // New ones at the end: the noise of a recording depends on its place in this list
}

/// <summary>
/// Zero-asset procedural audio synthesizer and bus manager autoload.
/// Generates 16-bit PCM waveforms in memory at startup for combat SFX and dark ambient dungeon music,
/// routing cleanly through Godot's Master / SFX / Music audio buses.
/// </summary>
public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    private const int Voices = 24, CueVoices = 6;

    private readonly Dictionary<SfxType, AudioStreamWav[]> _sfxLibrary = new();   // the takes of every sound
    private readonly VoicePool _voices = new(Voices, CueVoices);
    private readonly SfxType[] _voiceType = new SfxType[Voices];
    private readonly List<AudioStreamPlayer> _sfxPool = new();
    private AudioStreamPlayer _musicPlayer;
    private AudioStreamWav _musicStream;

    private int _coinStreak = 0;
    private double _coinStreakTimer = 0.0;
    private readonly Dictionary<SfxType, double> _lastPlayedTime = new();

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        SoundMix.EnsureBuses();
        SettingsManager.Instance?.LoadSettings();

        BuildSfxLibrary();
        BuildBossSfx();
        BuildHeroSfx();
        BuildHitSfx();
        BuildAll();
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
            foreach (var wav in kv.Value) wav.Dispose();
        }
        _sfxLibrary.Clear();
        _musicStream?.Dispose();
        _musicStream = null;
        if (Instance == this) Instance = null;
    }

    private float _dip;
    private ulong _dipTime;

    public override void _Process(double delta)
    {
        // The rest steps back while a cue plays. In real time: a hit pause must not stretch it
        ulong now = Time.GetTicksUsec();
        float seconds = Mathf.Min(0.1f, (now - _dipTime) / 1e6f);
        _dipTime = now;
        FreeFinishedVoices();
        bool cue = false;
        for (int i = 0; i < Voices; i++) cue |= _voices.Playing(i) == SoundMix.Cue;
        float dip = SoundMix.Dip(_dip, cue, seconds);
        if (dip != _dip) SoundMix.ApplyDip(_dip = dip);

        if (_coinStreakTimer > 0.0)
        {
            _coinStreakTimer -= delta;
            if (_coinStreakTimer <= 0.0)
            {
                _coinStreak = 0;
            }
        }
    }

    private void BuildPlayerPool()
    {
        for (int i = 0; i < Voices; i++)
        {
            var player = new AudioStreamPlayer
            {
                Name = $"SfxPlayer_{i}"
            };
            AddChild(player);
            _sfxPool.Add(player);
        }

        _musicPlayer = new AudioStreamPlayer
        {
            Name = "AmbientMusicPlayer",
            Bus = SoundMix.Score,
            VolumeDb = -7.0f
        };
        AddChild(_musicPlayer);
    }

    // ── Recipes: collected first, then built side by side ──

    private readonly List<(SfxType type, int take, Func<Random, float[]> make)> _recipes = new();

    /// <summary>A sound that keeps its old recipe.</summary>
    private void Old(SfxType type, Func<Random, float[]> make) => _recipes.Add((type, 0, make));

    /// <summary>A sound from layers, in one or more takes.</summary>
    private void Sound(SfxType type, int takes, float seconds, float loudness, params Layer[] layers)
    {
        for (int i = 0; i < takes; i++)
        {
            int take = i;
            _recipes.Add((type, take, noise => Build(noise, seconds, loudness, Take(layers, take, noise))));
        }
    }

    private void BuildAll()
    {
        var made = new float[_recipes.Count + 1][];
        // Each sound has its own fixed seed: the same sounds every start, in any order
        Parallel.For(0, made.Length, i => made[i] = i == _recipes.Count ? SynthesizeDarkDungeonLoop()
            : _recipes[i].make(new Random(20261222 + (int)_recipes[i].type * 101 + _recipes[i].take)));
        foreach (var group in _recipes.Select((r, i) => (r.type, i)).GroupBy(x => x.type))
            _sfxLibrary[group.Key] = group.Select(x => CreateWav(made[x.i])).ToArray();
        _musicStream = CreateWav(made[^1]);
        _musicStream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        _musicStream.LoopBegin = 0;
        _musicStream.LoopEnd = made[^1].Length;
        _recipes.Clear();
    }

    private void BuildSfxLibrary()
    {
        Old(SfxType.Shoot, noise => SynthesizeSweep(noise, WaveType.Triangle, 500f, 190f, 0.085f, 0.28f, expDecay: 14f));
        Old(SfxType.Slash, noise => SynthesizeLayered(noise, (WaveType.Noise, 0f, 0f, 0.14f, 0.20f, 16f),
            (WaveType.Triangle, 280f, 95f, 0.13f, 0.28f, 12f)
        ));
        Old(SfxType.Parry, noise => SynthesizeLayered(noise, (WaveType.Square, 1080f, 1680f, 0.20f, 0.18f, 11f),
            (WaveType.Sine, 1620f, 2160f, 0.22f, 0.22f, 9f)
        ));
        Old(SfxType.PlayerHurt, noise => SynthesizeLayered(noise, (WaveType.Square, 155f, 58f, 0.20f, 0.28f, 10f),
            (WaveType.Noise, 0f, 0f, 0.12f, 0.16f, 15f)
        ));
        Old(SfxType.Coin, noise => SynthesizeSequence(noise, WaveType.Sine, new[] { (987.77f, 0.055f), (1318.51f, 0.13f) }, 0.30f));
        Old(SfxType.Pickup, noise => SynthesizeSequence(noise, WaveType.Triangle, new[] { (523.25f, 0.06f), (783.99f, 0.12f) }, 0.30f));
        Old(SfxType.BombExplosion, noise => SynthesizeLayered(noise, (WaveType.Sine, 85f, 28f, 0.45f, 0.46f, 5.5f),
            (WaveType.Noise, 0f, 0f, 0.48f, 0.32f, 6.0f)
        ));
        Old(SfxType.ItemFanfare, noise => SynthesizeSequence(noise, WaveType.Triangle, new[]
        {
            (523.25f, 0.08f), (659.25f, 0.08f), (783.99f, 0.08f), (1046.50f, 0.24f)
        }, 0.34f));
        Old(SfxType.FanfareCommon, noise => SynthesizeSequence(noise, WaveType.Triangle, new[] { (783.99f, 0.08f), (1046.50f, 0.18f) }, 0.30f));
        Old(SfxType.FanfareRare, noise =>
        {
            var tune = SynthesizeSequence(noise, WaveType.Triangle, new[] { (523.25f, 0.09f), (659.25f, 0.09f), (783.99f, 0.09f), (1046.50f, 0.16f), (783.99f, 0.10f), (1046.50f, 0.42f) }, 0.32f);
            var low = SynthesizeLayered(noise, (WaveType.Sine, 130.81f, 130.81f, 0.95f, 0.30f, 2.2f), (WaveType.Triangle, 261.63f, 261.63f, 0.95f, 0.10f, 2.8f));
            for (int i = 0; i < Math.Min(tune.Length, low.Length); i++) tune[i] += low[i];
            return tune;
        });
        Old(SfxType.RoomClear, noise => SynthesizeSequence(noise, WaveType.Sine, new[]
        {
            (440.0f, 0.09f), (554.37f, 0.09f), (659.25f, 0.20f)
        }, 0.30f));
        Old(SfxType.DoorUnlock, noise => SynthesizeSequence(noise, WaveType.Square, new[]
        {
            (320f, 0.045f), (640f, 0.08f)
        }, 0.18f));
        Old(SfxType.BossIntro, noise => SynthesizeLayered(noise, (WaveType.Triangle, 110.0f, 82.4f, 0.72f, 0.38f, 2.8f),
            (WaveType.Square, 164.8f, 123.5f, 0.72f, 0.16f, 3.2f)
        ));
        Old(SfxType.Victory, noise => SynthesizeSequence(noise, WaveType.Triangle, new[]
        {
            (587.33f, 0.10f), (739.99f, 0.10f), (880.00f, 0.12f), (1174.66f, 0.35f)
        }, 0.36f));
        Old(SfxType.UiClick, noise => SynthesizeSweep(noise, WaveType.Sine, 720f, 480f, 0.04f, 0.18f, expDecay: 24f));
        Old(SfxType.UiHover, noise => SynthesizeSweep(noise, WaveType.Triangle, 1180f, 980f, 0.022f, 0.10f, expDecay: 42f)); // soft tick
        Old(SfxType.Dash, noise => SynthesizeLayered(noise, (WaveType.Noise, 0f, 0f, 0.16f, 0.20f, 11f),
            (WaveType.Sine, 640f, 190f, 0.14f, 0.14f, 13f)
        ));
    }

    /// <summary>Boss warnings and big moments. Rising pitch means "coming"; each family has its own voice.</summary>
    private void BuildBossSfx()
    {
        Old(SfxType.WarnBlade, noise => SynthesizeLayered(noise, (WaveType.Triangle, 320f, 980f, 0.32f, 0.24f, 2.5f),
            (WaveType.Noise, 0f, 0f, 0.30f, 0.05f, 3f)));
        Old(SfxType.WarnCharge, noise => SynthesizeLayered(noise, (WaveType.Square, 70f, 210f, 0.50f, 0.13f, 1.5f),
            (WaveType.Triangle, 140f, 420f, 0.50f, 0.18f, 1.5f)));
        Old(SfxType.WarnSlam, noise => SynthesizeLayered(noise, (WaveType.Sine, 150f, 48f, 0.45f, 0.42f, 3f),
            (WaveType.Square, 75f, 40f, 0.40f, 0.10f, 4f)));
        Old(SfxType.WarnVolley, noise => SynthesizeSequence(noise, WaveType.Triangle, new[] { (440f, 0.07f), (587.33f, 0.07f), (783.99f, 0.12f) }, 0.24f));
        Old(SfxType.WarnRing, noise => SynthesizeLayered(noise, (WaveType.Sine, 294f, 587f, 0.42f, 0.24f, 2f),
            (WaveType.Sine, 441f, 880f, 0.42f, 0.12f, 2f)));
        Old(SfxType.WarnSpin, noise => SynthesizeSequence(noise, WaveType.Triangle, new[]
        {
            (392f, 0.05f), (466.16f, 0.05f), (392f, 0.05f), (466.16f, 0.05f), (392f, 0.05f), (466.16f, 0.09f)
        }, 0.22f));
        Old(SfxType.WarnSky, noise => SynthesizeSequence(noise, WaveType.Sine, new[] { (1174.66f, 0.10f), (880f, 0.10f), (659.25f, 0.16f) }, 0.26f));
        Old(SfxType.WarnSilk, noise => SynthesizeSequence(noise, WaveType.Square, new[] { (1318.51f, 0.03f), (1567.98f, 0.03f), (1864.66f, 0.06f) }, 0.09f));
        Old(SfxType.WarnVanish, noise => SynthesizeLayered(noise, (WaveType.Sine, 880f, 165f, 0.35f, 0.24f, 3f),
            (WaveType.Noise, 0f, 0f, 0.30f, 0.07f, 4f)));
        Old(SfxType.WarnWall, noise => SynthesizeLayered(noise, (WaveType.Triangle, 98f, 196f, 0.75f, 0.30f, 1f),
            (WaveType.Triangle, 146.83f, 293.66f, 0.75f, 0.18f, 1f)));
        Old(SfxType.GoldCue, noise => SynthesizeLayered(noise, (WaveType.Sine, 2093f, 2093f, 0.24f, 0.26f, 10f),
            (WaveType.Sine, 3136f, 3136f, 0.18f, 0.14f, 14f)));
        Old(SfxType.AimLock, noise => SynthesizeSweep(noise, WaveType.Square, 1400f, 1400f, 0.03f, 0.16f, expDecay: 40f));
        Old(SfxType.PhaseShift, noise => SynthesizeLayered(noise, (WaveType.Triangle, 82.4f, 164.8f, 0.90f, 0.36f, 1.5f),
            (WaveType.Sine, 247f, 494f, 0.90f, 0.14f, 2f),
            (WaveType.Noise, 0f, 0f, 0.40f, 0.14f, 6f)));
        Old(SfxType.VeilBreak, noise => SynthesizeLayered(noise, (WaveType.Sine, 1760f, 440f, 0.45f, 0.24f, 5f),
            (WaveType.Noise, 0f, 0f, 0.35f, 0.24f, 9f),
            (WaveType.Triangle, 110f, 55f, 0.45f, 0.30f, 4f)));
        Old(SfxType.BossDeath, noise => SynthesizeLayered(noise, (WaveType.Sine, 110f, 27f, 1.10f, 0.44f, 2f),
            (WaveType.Triangle, 220f, 55f, 1.00f, 0.20f, 2.5f),
            (WaveType.Noise, 0f, 0f, 0.80f, 0.18f, 4f)));
    }

    private void StartAmbientMusic()
    {
        if (_musicPlayer == null) return;
        _musicPlayer.Stream = _musicStream;
        _musicPlayer.Play();
        Music = new MusicDirector { Name = "MusicDirector", Drone = _musicPlayer };
        AddChild(Music);
    }

    /// <summary>Conducts the music; the drone above sounds until its parts are calculated.</summary>
    public MusicDirector Music { get; private set; }

    /// <summary>The fanfare for something taken from a pedestal, by its rarity. The music steps back for it.</summary>
    public void PlayFanfare(Items.ItemQuality rarity)
    {
        var type = rarity switch
        {
            Items.ItemQuality.Common => SfxType.FanfareCommon,
            Items.ItemQuality.Rare => SfxType.FanfareRare,
            _ => SfxType.ItemFanfare
        };
        PlaySfx(type, 0f);
        Music?.Duck((float)_sfxLibrary[type][0].GetLength());
    }

    // ══════════════════════════════════════════════
    //  PUBLIC PLAYBACK TRIGGERS
    // ══════════════════════════════════════════════

    // Its own stream: a sound must never change the random numbers the enemies get
    private readonly RandomNumberGenerator _pitchRng = new();

    public void PlaySfx(SfxType type, float pitchVariance = 0.05f, float volumeDb = 0.0f, double minIntervalSec = 0.025)
    {
        double now = Time.GetTicksMsec() / 1000.0;
        if (_lastPlayedTime.TryGetValue(type, out double last) && (now - last) < minIntervalSec)
            return;
        _lastPlayedTime[type] = now;
        PlayVoice(type, pitchVariance, volumeDb);
    }

    /// <summary>A hero's power. Without the 25 ms rule of PlaySfx: two coins of a Toll can land in the same frame.</summary>
    public void PlayPower(SfxType type, float pitch = 1f) => PlayVoice(type, 0.02f, 0f, pitch);

    private const float Semitone = 0.0595f;
    private readonly Dictionary<SfxType, int> _lastTake = new();

    /// <summary>Plays a sound if a voice is free or gives way; returns the voice, or -1.</summary>
    private int PlayVoice(SfxType type, float pitchVariance, float volumeDb, float pitch = 1f)
    {
        if (_sfxPool.Count == 0 || !_sfxLibrary.TryGetValue(type, out var takes)) return -1;
        _played[type] = _played.GetValueOrDefault(type) + 1;
        var info = SoundMix.Of(type);
        FreeFinishedVoices();
        int voice = _voices.Take(info.Priority);
        if (voice < 0) return -1;

        int take = 0;
        if (takes.Length > 1)
        {
            // Never the same take twice in a row, and a little louder or quieter
            int before = _lastTake.GetValueOrDefault(type, -1);
            take = _pitchRng.RandiRange(0, takes.Length - (before < 0 ? 1 : 2));
            if (before >= 0 && take >= before) take++;
            _lastTake[type] = take;
            volumeDb += _pitchRng.RandfRange(-1.5f, 1.5f);
        }
        // A cue always sounds the same, so it can be learnt
        float spread = info.Priority == SoundMix.Cue ? 0f : Mathf.Min(pitchVariance, Semitone);
        var player = _sfxPool[voice];
        player.Stop();
        player.Stream = takes[take];
        player.Bus = info.Bus;
        player.PitchScale = spread > 0f ? pitch * _pitchRng.RandfRange(1f - spread, 1f + spread) : pitch;
        player.VolumeDb = volumeDb;
        player.Play();
        _voiceType[voice] = type;
        return voice;
    }

    private void FreeFinishedVoices()
    {
        for (int i = 0; i < _sfxPool.Count; i++)
            if (_voices.Playing(i) != 0 && !_sfxPool[i].Playing) _voices.Release(i);
    }

    private readonly Dictionary<SfxType, int> _played = new();

    /// <summary>How often a sound has played, by its name (debug/test helper).</summary>
    public int DebugPlayed(string type) => Enum.TryParse<SfxType>(type, out var t) ? _played.GetValueOrDefault(t) : 0;

    /// <summary>Whether a sound is playing now, by its name (debug/test helper).</summary>
    public bool DebugPlaying(string type)
    {
        FreeFinishedVoices();
        for (int i = 0; i < Voices; i++) if (_voices.Playing(i) != 0 && _voiceType[i].ToString() == type) return true;
        return false;
    }

    /// <summary>The take a sound played last (debug/test helper).</summary>
    public int DebugLastTake(string type) => Enum.TryParse<SfxType>(type, out var t) ? _lastTake.GetValueOrDefault(t, -1) : -1;

    /// <summary>The first take of a sound, -1 to 1 (debug/test helper).</summary>
    public float[] DebugSamples(SfxType type)
    {
        var pcm = _sfxLibrary[type][0].Data;
        var s = new float[pcm.Length / 2];
        for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(pcm, i * 2) / 32768f;
        return s;
    }

    /// <summary>Plays a sound by its name / a hit by its numbers (debug/test helpers).</summary>
    public void DebugPlay(string type) { if (Enum.TryParse<SfxType>(type, out var t)) PlaySfx(t); }
    public void DebugBuses() => SoundMix.EnsureBuses();
    public void DebugPlayHit(int weight, int material, bool killed) => PlayHit((HitWeight)weight, (HitMaterial)material, killed);

    /// <summary>Two sounds that are the same recording, or a type without one; "" when all differ (debug/test helper).</summary>
    public string DebugSoundProblems()
    {
        var seen = new Dictionary<string, SfxType>();
        foreach (var type in Enum.GetValues<SfxType>())
        {
            if (!_sfxLibrary.TryGetValue(type, out var takes)) return $"{type} has no sound";
            foreach (var wav in takes)
            {
                string key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(wav.Data));
                if (!seen.TryAdd(key, type)) return $"{type} sounds like {seen[key]}";
            }
        }
        return "";
    }

    public void PlayCoin()
    {
        float pitch = 1.0f + Mathf.Min(6, _coinStreak) * 0.035f;
        _coinStreak++;
        _coinStreakTimer = 1.2;
        PlayVoice(SfxType.Coin, 0f, -1.0f, pitch);
    }

    // ══════════════════════════════════════════════
    //  PROCEDURAL WAVEFORM SYNTHESIS (16-BIT PCM)
    // ══════════════════════════════════════════════

    private static float[] SynthesizeSweep(Random noise, WaveType wave, float startFreq, float endFreq, float duration, float amplitude, float expDecay)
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
            samples[i] = Wave(wave, phase, noise) * env * amplitude;
        }

        return samples;
    }

    private static float[] SynthesizeLayered(Random noise, params (WaveType wave, float startFreq, float endFreq, float dur, float amp, float decay)[] layers)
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
                mix[i] += Wave(wave, phase, noise) * env * amp;
            }
        }

        return mix;
    }

    private static float[] SynthesizeSequence(Random noise, WaveType wave, (float freq, float dur)[] notes, float amplitude)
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
                samples[cursor + i] = Wave(wave, phase, noise) * env * amplitude;
            }
            cursor += count;
        }

        return samples;
    }

    /// <summary>
    /// Generates a seamless 8-second dark-fantasy minor drone with harmonic shimmer & subtle heartbeat pulse.
    /// Integer harmonic cycles across 8 seconds guarantee zero seam click on loop wrap.
    /// </summary>
    private static float[] SynthesizeDarkDungeonLoop()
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
            float subFifth = Wave(WaveType.Triangle, fFifth * t, null) * 0.09f;
            float minorPad = Mathf.Sin(Mathf.Tau * fMinor3 * t) * (0.04f + 0.03f * lfoSlow);
            float highShimmer = Mathf.Sin(Mathf.Tau * fPad * t) * (0.025f * (1.0f - lfoSlow));

            mix[i] = root + subFifth + minorPad + highShimmer;
        }

        return mix;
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
