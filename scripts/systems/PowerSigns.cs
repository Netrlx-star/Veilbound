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
    public Node2D Follows;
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
        GameEvents.FormChanged += OnForm;
    }

    public override void _ExitTree()
    {
        GameEvents.PowerStruck -= OnPower;
        GameEvents.RoomEntered -= OnRoomEntered;
        GameEvents.FormChanged -= OnForm;
    }

    public override void _Ready()
    {
        AddToGroup("power_signs");
        ZIndex = 6;   // over figures and hits, under enemy bullets (10) and warnings (14 and up)
        Material = RoomLighting.Unlit;
        AddChild(_ready = new ReadyMarks());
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

    private void OnForm(Node2D hero, bool toBody)
    {
        AudioManager.Instance?.PlayPower(toBody ? SfxType.FormBody : SfxType.FormSoul);
        Add(new PowerSign { Kind = toBody ? SignKind.ToBody : SignKind.ToSoul, At = hero.GlobalPosition, Follows = hero, Size = 1f, Life = 0.25f });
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
        WatchReady();
        if (_signs.Count == 0 && !_drawn) return;
        for (int i = _signs.Count - 1; i >= 0; i--)
        {
            var s = _signs[i];
            if (s.Follows != null && IsInstanceValid(s.Follows)) s.At = s.Follows.GlobalPosition;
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

    // ── "The next one counts" ──

    /// <summary>At least this long between two ticks; one that comes sooner stays silent.</summary>
    private const float TickGap = 1f;
    private const int MostMarked = 4;

    private ReadyMarks _ready;
    private readonly List<Enemies.BaseEnemy> _marked = new();
    private HashSet<ulong> _before = new(), _now = new();
    private float _nextTick;
    private bool _wasReady, _watching;

    private void WatchReady()
    {
        var hero = Player.PlayerController.Instance;
        var element = hero?.Hero?.Element;
        if (element == null) return;

        _marked.Clear();
        _now.Clear();
        if (Player.HeroPowers.CountsOnFoes(element.Power))
        {
            foreach (Node n in GetTree().GetNodesInGroup(Names.Foes))
                if (n is Enemies.BaseEnemy e && !e.Dead && !e.IsQueuedForDeletion() && hero.Powers.ReadyOn(e))
                {
                    _now.Add(e.GetInstanceId());   // all of them, or one that only comes nearer would tick
                    if (!e.IsInvulnerable) _marked.Add(e);
                }
            Vector2 at = hero.GlobalPosition;
            if (_marked.Count > MostMarked)
            {
                _marked.Sort((a, b) => a.GlobalPosition.DistanceSquaredTo(at).CompareTo(b.GlobalPosition.DistanceSquaredTo(at)));
                _marked.RemoveRange(MostMarked, _marked.Count - MostMarked);
            }
        }
        bool ready = hero.Powers.Ready || hero.ChargeRatio >= 1f, news = ready && !_wasReady;
        foreach (ulong id in _now) news |= !_before.Contains(id);

        // A loaded run can start with a power ready: seen, but nothing has just happened
        if (news && _watching && _clock >= _nextTick)
        {
            _nextTick = _clock + TickGap;
            AudioManager.Instance?.PlayPower(SfxType.PowerReady, element.ReadyPitch);
        }
        _wasReady = ready;
        (_before, _now) = (_now, _before);
        _watching = true;
        _ready.Show(element, _marked);
    }

    /// <summary>The foes that carry the sign, by instance id (debug/test helper).</summary>
    public Godot.Collections.Array<ulong> DebugMarked()
    {
        var ids = new Godot.Collections.Array<ulong>();
        foreach (var e in _marked) if (IsInstanceValid(e)) ids.Add(e.GetInstanceId());
        return ids;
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

/// <summary>Two pieces of the element circling the feet of every foe whose next hit sets off the power.</summary>
public partial class ReadyMarks : Node2D
{
    private HeroElement _element;
    private List<Enemies.BaseEnemy> _foes;
    private bool _drawn;
    private float _t;

    public override void _Ready()
    {
        ZAsRelative = false;
        ZIndex = 1;   // like the hero's own glow
        Material = RoomLighting.Unlit;
    }

    public void Show(HeroElement element, List<Enemies.BaseEnemy> foes)
    {
        (_element, _foes) = (element, foes);
        if (foes.Count > 0 || _drawn) QueueRedraw();
    }

    public override void _Process(double delta) => _t += (float)delta;

    public override void _Draw()
    {
        _drawn = false;
        if (_foes == null) return;
        foreach (var e in _foes)
        {
            if (!IsInstanceValid(e)) continue;
            _drawn = true;
            float wide = e.HalfWidth + 10f;
            for (int i = 0; i < 2; i++)
            {
                float a = _t * 5f + i * Mathf.Pi;
                Player.ElementArt.Piece(this, _element, e.Feet + new Vector2(Mathf.Cos(a) * wide, Mathf.Sin(a) * wide * 0.4f), a, 6.5f, 1f);
            }
        }
    }
}
