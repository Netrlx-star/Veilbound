using Godot;
using System;

namespace Veilbound.Systems;

/// <summary>What a hit body is made of: the second layer of its hit sound, and how it falls.</summary>
public enum HitMaterial { Flesh, Slime, Wings, Stone, Shell, Metal }

/// <summary>How much a sound matters (1 = a cue the player must hear, 6 = a menu tick) and the bus it plays on.</summary>
public readonly record struct SoundInfo(int Priority, string Bus);

/// <summary>The mix: which sound gives way to which, the buses, and the dip under a cue.</summary>
public static class SoundMix
{
    public const int Cue = 1;
    public const string Hero = "Hero", Hits = "Hits", Enemies = "Enemies", Interface = "Interface", Cues = "Cues", Bed = "Bed", Score = "Score";

    public static SoundInfo Of(SfxType type) => type switch
    {
        >= SfxType.WarnBlade and <= SfxType.BossDeath => new(Cue, Cues),
        SfxType.Parry or SfxType.PlayerHurt or SfxType.ChargerWarn or SfxType.GuardWarn or SfxType.WarnHusk or SfxType.WarnHeave or SfxType.BossIntro => new(Cue, Cues),

        SfxType.KillWet or SfxType.KillHeavy or SfxType.KillBrittle or SfxType.HitHeavy
            or SfxType.BombExplosion or SfxType.Fireball or SfxType.Censer => new(2, Hits),
        SfxType.BossBurst or SfxType.ShooterWarn or SfxType.GuardBlow or (>= SfxType.StoneSwing and <= SfxType.WingBeat) => new(2, Enemies),
        SfxType.BossCrack => new(3, Enemies),
        >= SfxType.BurstFan and <= SfxType.BurstSpiral => new(6, Enemies),   // the first to be dropped
        SfxType.Defeat or SfxType.Victory => new(2, Interface),

        SfxType.HitLight or SfxType.HitMedium or (>= SfxType.MatFlesh and <= SfxType.MatMetal)
            or SfxType.WardBreak or SfxType.CoinHit or SfxType.WallHit or SfxType.PotBreak or SfxType.RockBreak
            or SfxType.OrbPop or SfxType.WebBreak or SfxType.EggBreak or SfxType.ShellBreak => new(3, Hits),
        >= SfxType.SteelPower and <= SfxType.ShadowPower => new(3, Hero),

        SfxType.RoomClear or SfxType.RoomSwell or SfxType.NextFloor or SfxType.ItemFanfare or SfxType.FanfareCommon or SfxType.FanfareRare => new(4, Interface),
        SfxType.Shoot or SfxType.Slash or SfxType.SlimeLeap or SfxType.SlimeLand or SfxType.EnemyDash or SfxType.ChargerCrash
            or SfxType.BossRush or SfxType.BossImpact or SfxType.EggLay => new(5, Enemies),

        SfxType.HitTick or SfxType.Heartbeat => new(6, Hits),   // the heartbeat gives way to every warning
        SfxType.PowerReady => new(6, Hero),
        SfxType.Coin or SfxType.Pickup or SfxType.HeartPickup or SfxType.BombPickup or SfxType.KeyPickup or SfxType.DoorUnlock or SfxType.DoorOpen or SfxType.DoorClose
            or SfxType.UiClick or SfxType.UiHover or SfxType.NotPossible => new(6, Interface),

        _ => new(4, Hero)   // hero attacks, dashes and the change of form, relics, bomb placed and fuse
    };

    /// <summary>
    /// The buses of the mix hang under SFX and Music, whose volume belongs to the player's sliders. Hits and enemies have a
    /// limiter of their own, so a big explosion never pushes a warning down; the last one keeps everything under -1 dB.
    /// </summary>
    public static void EnsureBuses()
    {
        AudioServer.Lock();   // the sound thread already mixes, and Godot adds a bus to the list it reads without waiting for it
        try
        {
            Ensure("SFX", "Master");
            Ensure("Music", "Master");
            foreach (var name in new[] { Hero, Hits, Enemies, Interface, Cues }) Ensure(name, "SFX");
            Ensure(Bed, "Music");
            // The music itself: the dip under a cue owns Bed, the slider owns Music, so dulling and fanfares work here
            Ensure(Score, Bed);
            int score = AudioServer.GetBusIndex(Score);
            if (AudioServer.GetBusEffectCount(score) == 0)
            {
                AudioServer.AddBusEffect(score, new AudioEffectLowPassFilter { CutoffHz = 20000f });
                AudioServer.SetBusEffectEnabled(score, 0, false);
            }
            Limit(Hits, -7f);
            Limit(Enemies, -9f);
            Limit("Master", -1f);
        }
        finally { AudioServer.Unlock(); }
    }

    private static void Ensure(string bus, string sendTo)
    {
        if (AudioServer.GetBusIndex(bus) >= 0) return;
        int idx = AudioServer.BusCount;
        AudioServer.AddBus(idx);
        AudioServer.SetBusName(idx, bus);
        AudioServer.SetBusSend(idx, sendTo);
    }

    private static void Limit(string bus, float ceiling)
    {
        int idx = AudioServer.GetBusIndex(bus);
        if (AudioServer.GetBusEffectCount(idx) == 0) AudioServer.AddBusEffect(idx, new AudioEffectHardLimiter { CeilingDb = ceiling });
    }

    public static void ApplyDip(float dip)
    {
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.BedBus), -6f * dip);
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.HitsBus), -4f * dip);
        AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(Names.EnemiesBus), -4f * dip);
    }

    /// <summary>How far the rest is lowered (0 to 1): down within 30 ms of a cue, back within 250 ms of its end.</summary>
    public static float Dip(float now, bool cuePlaying, float seconds) =>
        Mathf.MoveToward(now, cuePlaying ? 1f : 0f, seconds / (cuePlaying ? 0.030f : 0.250f));
}

/// <summary>
/// Who may play when there are more sounds than voices. Some voices are kept free for cues; when the rest is full, the
/// least important and then oldest sound gives way. Only a cue can stop a cue. Pure logic: it knows no audio players.
/// </summary>
public sealed class VoicePool
{
    private readonly int[] _priority;   // 0 = free
    private readonly long[] _since;
    private readonly int _reserved;
    private long _turn;

    public VoicePool(int voices, int reserved)
    {
        _priority = new int[voices];
        _since = new long[voices];
        _reserved = reserved;
    }

    public int Playing(int voice) => _priority[voice];
    public void Release(int voice) => _priority[voice] = 0;

    /// <summary>The voice for a new sound, or -1 when everything that plays matters more.</summary>
    public int Take(int priority)
    {
        bool cue = priority == SoundMix.Cue;
        int free = -1, ordinary = 0, worst = -1, oldestCue = -1;
        for (int i = 0; i < _priority.Length; i++)
        {
            int p = _priority[i];
            if (p == 0) { if (free < 0) free = i; continue; }
            if (p == SoundMix.Cue) { if (oldestCue < 0 || _since[i] < _since[oldestCue]) oldestCue = i; continue; }
            ordinary++;
            if (worst < 0 || p > _priority[worst] || (p == _priority[worst] && _since[i] < _since[worst])) worst = i;
        }
        int voice = free >= 0 && (cue || ordinary < _priority.Length - _reserved) ? free
            : cue ? (worst >= 0 ? worst : oldestCue)
            : worst >= 0 && _priority[worst] >= priority ? worst : -1;
        if (voice < 0) return -1;
        _priority[voice] = priority;
        _since[voice] = ++_turn;
        return voice;
    }
}

/// <summary>
/// Many hits at once: within 40 ms one body sound (the strongest), at most two materials and one kill are heard, so a
/// bomb on eight foes is four voices. Burn and poison tick at most twice a second in all.
/// </summary>
public sealed class HitCrowd
{
    public readonly record struct Sounds(bool Body, bool ReplacesBody, bool Material, bool Kill);

    private const long Window = 40, TickEvery = 500;
    private long _start = -1000, _lastTick = -1000;
    private HitWeight _strongest;
    private int _materials;   // one bit each
    private bool _killed;

    public Sounds Hit(long ms, HitWeight weight, HitMaterial material, bool killed)
    {
        if (ms - _start >= Window) { _start = ms; _strongest = HitWeight.Tick; _materials = 0; _killed = false; }
        bool kill = killed && !_killed;
        _killed |= killed;
        if (weight == HitWeight.Tick)
        {
            bool tick = ms - _lastTick >= TickEvery;
            if (tick) _lastTick = ms;
            return new(tick, false, false, kill);
        }
        bool body = weight > _strongest, replaces = body && _strongest != HitWeight.Tick;
        if (body) _strongest = weight;
        int bit = 1 << (int)material;
        bool heard = (_materials & bit) == 0 && System.Numerics.BitOperations.PopCount((uint)_materials) < 2;
        if (heard) _materials |= bit;
        return new(body, replaces, heard, kill);
    }
}
