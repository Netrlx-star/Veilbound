using Godot;
using System.Collections.Generic;

namespace Veilbound.Systems;

/// <summary>A hero's power going off, announced through <see cref="GameEvents.PowerStruck"/>. Only for looks and sound.</summary>
public readonly record struct PowerHit(HeroElement Element, Vector2 At, Vector2 Way = default)
{
    /// <summary>Half the width of the foe that is hit: the sign grows with it.</summary>
    public float HalfWidth { get; init; }
    /// <summary>The radius of an area that is hurt (the fireball). 0: none.</summary>
    public float Reach { get; init; }
    /// <summary>It only sets off: a small, silent sign that doesn't use up the next full one.</summary>
    public bool Launch { get; init; }
    /// <summary>Where a bolt comes from, if not from the sky.</summary>
    public Vector2? From { get; init; }
    /// <summary>The same number for hits that belong together (three coins): all get the full sign, each a little lower. 0: alone.</summary>
    public int Volley { get; init; }
}

public enum SignKind { Power, ToBody, ToSoul }

/// <summary>One short picture of a power. It stands still where the hit was, unless it follows somebody.</summary>
public struct PowerSign
{
    public SignKind Kind;
    public HeroElement Element;
    public Vector2 At;
    public float Angle, Size, Age, Life;
    public bool Small;
    public int Seed;
    /// <summary>The frame it was made in: it doesn't age before that frame is on screen.</summary>
    public ulong Born;
    public float Reach;
    public Vector2? From;
}

/// <summary>
/// Shows and sounds the heroes' powers. Powers go off about once a second, so a sign is small and short, and there is at
/// most one full one every <see cref="Gap"/> seconds; those in between are small and silent. Everything here is a picture:
/// it changes no hit, no count and no random number of the game.
/// </summary>
public partial class PowerSigns : Node2D
{
    public const float Gap = 0.5f, FullLife = 0.28f, SmallLife = 0.18f;
    private const int Max = 24;
    /// <summary>The words over a foe and the sizes of the signs are made for a foe this wide (half).</summary>
    private const float CommonHalfWidth = 14f;

    private readonly List<PowerSign> _signs = new();
    private bool _drawn;
    private float _clock, _nextFull;
    private int _made;
    private int _volley, _coins;

    public override void _EnterTree()
    {
        GameEvents.PowerStruck += OnPower;
        GameEvents.RoomEntered += OnRoomEntered;
    }

    public override void _ExitTree()
    {
        GameEvents.PowerStruck -= OnPower;
        GameEvents.RoomEntered -= OnRoomEntered;
    }

    public override void _Ready()
    {
        AddToGroup("power_signs");
        ZIndex = 6;   // over figures and hits, under enemy bullets (10) and warnings (14 and up)
        Material = RoomLighting.Unlit;
    }

    private void OnRoomEntered(int x, int y, int type)
    {
        _signs.Clear();
        QueueRedraw();
    }

    private void OnPower(PowerHit hit)
    {
        if (hit.Element?.PowerSfx is not { } sound) return;
        bool full = _clock >= _nextFull;
        full &= !hit.Launch;
        bool together = hit.Volley != 0 && hit.Volley == _volley;
        full |= together;
        float pitch = 1f;
        if (full)
        {
            if (!together) { _nextFull = _clock + Gap; _volley = hit.Volley; _coins = 0; }
            pitch = 1f - 0.06f * Mathf.Min(_coins++, 4);
            AudioManager.Instance?.PlayPower(sound, pitch);
        }
        Count(hit.Element.Id, full);
        Add(new PowerSign
        {
            Element = hit.Element, At = hit.At, Angle = hit.Way.Angle(), Small = !full, Life = full ? FullLife : SmallLife,
            Size = Mathf.Clamp(hit.HalfWidth / CommonHalfWidth, 1f, 1.6f) * (full ? 1f : 0.55f),
            Reach = hit.Reach * (full ? 1f : 0.55f),
            From = hit.From,
        });
    }


    private void Add(PowerSign sign)
    {
        if (_signs.Count >= Max) _signs.RemoveAt(0);
        sign.Born = Engine.GetProcessFrames();
        sign.Seed = _made++;
        _signs.Add(sign);
        QueueRedraw();   // seen in the frame it happens
    }

    public override void _Process(double delta)
    {
        _clock += (float)delta;
        if (_signs.Count == 0 && !_drawn) return;
        for (int i = _signs.Count - 1; i >= 0; i--)
        {
            var s = _signs[i];
            if (s.Born != Engine.GetProcessFrames()) s.Age += (float)delta;
            if (s.Age >= s.Life) _signs.RemoveAt(i);
            else _signs[i] = s;
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        _drawn = _signs.Count > 0;
        foreach (var s in _signs) Player.SignatureArt.Draw(this, s);
    }


    // ── Debug/test helpers ──

    private readonly Dictionary<string, (int full, int small)> _counts = new();
    private void Count(string element, bool full)
    {
        var (f, s) = _counts.GetValueOrDefault(element);
        _counts[element] = full ? (f + 1, s) : (f, s + 1);
    }

    /// <summary>Full and small signs so far: element id → (full, small).</summary>
    public Godot.Collections.Dictionary DebugCounts()
    {
        var all = new Godot.Collections.Dictionary();
        foreach (var (id, (full, small)) in _counts) all[id] = new Vector2I(full, small);
        return all;
    }

    /// <summary>The signs on screen now.</summary>
    public Godot.Collections.Array<Godot.Collections.Dictionary> DebugSigns()
    {
        var all = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        foreach (var s in _signs)
            all.Add(new() { ["kind"] = (int)s.Kind, ["element"] = s.Element?.Id ?? "", ["at"] = s.At, ["small"] = s.Small, ["size"] = s.Size, ["age"] = s.Age, ["angle"] = s.Angle });
        return all;
    }
}
