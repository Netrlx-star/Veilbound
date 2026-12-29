using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Sticky shadow web cast by the Shadow Weaver.
/// Shows a faint telegraph first, then becomes active and slows the player while they stand in it.
/// The dodge dash still moves at full speed, so dashing out is always an escape. It can be destroyed:
/// one blade slash (or an explosion) cuts it, and three tears flying into it tear it apart. Tears only
/// count once it is active, one per <see cref="TearWindow"/> (a volley is one tear), and not while the
/// hero stands in it: shots fired from inside would clear it without anyone meaning to.
/// </summary>
public partial class WebZone : Area2D, IBreakable
{
    /// <summary>Tears that must cross a web to tear it apart.</summary>
    public const int TearsToBreak = 3;
    /// <summary>Tears closer together than this count as one (volleys, multishot items).</summary>
    public const double TearWindow = 0.12;

    public float Radius { get; set; } = 70.0f;
    public float BreakRadius => Radius;
    public float SlowFactor { get; set; } = 0.45f;
    public double TelegraphTime { get; set; } = 0.55;
    public double ActiveTime { get; set; } = 5.5;

    private const double FadeOutTime = 0.6;
    private const double BreakFadeTime = 0.2;
    private static readonly Color WebColor = new(0.72f, 0.55f, 1.0f);

    private double _age = 0.0;
    private double _fadeTime = FadeOutTime;
    private int _tornBy;
    private double _lastTear = -1.0;
    private float _fadeFrom = 0.62f, _fadeScale = 1f;   // how it looked when it began to fade
    private readonly System.Collections.Generic.HashSet<ulong> _counted = new();
    private float _spin;
    /// <summary>Rotation of the web's spokes (cosmetic; set from the boss's fx stream).</summary>
    public float Spin { set => _spin = value; }

    public bool IsActive => _age >= TelegraphTime && _age < TelegraphTime + ActiveTime;
    /// <summary>Fading out: it no longer slows, counts or blocks anything.</summary>
    public bool IsGone => _age >= TelegraphTime + ActiveTime;

    public override void _Ready()
    {
        ZIndex = -1; // On the floor, under characters
        AddToGroup("boss_webs");
        AddToGroup(Breakables.Group);
        CollisionLayer = 16u;   // enemy bullets: what a blade's sweep looks for
        CollisionMask = 8u;     // player tears
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = Radius } });
        AreaEntered += OnAreaEntered;
    }

    private void OnAreaEntered(Area2D area)
    {
        if (!IsActive || area is not Player.Projectile { Hangs: false } || HeroInside()) return;
        if (_age - _lastTear < TearWindow || !_counted.Add(area.GetInstanceId())) return;   // a returning tear counts once
        _lastTear = _age;
        _tornBy++;
        if (_tornBy >= TearsToBreak) Break();
    }

    /// <summary>Cut or torn: it snaps with a puff of silk.</summary>
    public void Break()
    {
        if (IsGone) return;
        _fadeTime = BreakFadeTime;
        Dissolve();
        SilkFx.Puff(this, GlobalPosition, 16, Radius * 0.6f);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.WebBreak);
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += delta;

        if (IsActive && HeroInside()) Player.PlayerController.Instance.ApplySlow(SlowFactor, 0.12);

        if (_age >= TelegraphTime + ActiveTime + _fadeTime)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    private bool HeroInside()
    {
        var player = Player.PlayerController.Instance;
        return player != null && GodotObject.IsInstanceValid(player) && player.GlobalPosition.DistanceTo(GlobalPosition) <= Radius;
    }

    /// <summary>Removes the web early with a quick fade (e.g. when the boss dies).</summary>
    public void Dissolve()
    {
        double end = TelegraphTime + ActiveTime;
        if (_age >= end) return;
        if (_age < TelegraphTime)
        {
            _fadeFrom = 0.18f;   // it never opened: fade from what was showing
            _fadeScale = Mathf.Lerp(0.35f, 1.0f, (float)(_age / TelegraphTime));
        }
        _age = end;
    }

    /// <summary>Tears that have crossed it so far (debug/test helper).</summary>
    public int DebugTornBy() => _tornBy;

    public override void _Draw()
    {
        float alpha;
        float scale = 1.0f;

        if (_age < TelegraphTime)
        {
            // Telegraph: a faint ring that pulses, then grows into the web
            float t = (float)(_age / TelegraphTime);
            alpha = 0.18f + 0.12f * Mathf.Sin(t * Mathf.Pi * 4.0f);
            DrawArc(Vector2.Zero, Radius, 0, Mathf.Tau, 40, new Color(WebColor, 0.55f), 2.0f);
            scale = Mathf.Lerp(0.35f, 1.0f, t);
        }
        else if (!IsGone)
        {
            alpha = 0.62f;
        }
        else
        {
            float t = (float)((_age - TelegraphTime - ActiveTime) / _fadeTime);
            alpha = Mathf.Lerp(_fadeFrom, 0.0f, Mathf.Clamp(t, 0.0f, 1.0f));
            scale = _fadeScale;
        }

        float r = Radius * scale;

        // Dark sticky pool
        DrawCircle(Vector2.Zero, r, new Color(0.10f, 0.04f, 0.18f, alpha * 0.45f));

        // Radial spokes; every tear that crossed it leaves two of them snapped short
        const int spokes = 8;
        var strand = new Color(WebColor, alpha);
        for (int i = 0; i < spokes; i++)
        {
            float a = _spin + i * Mathf.Tau / spokes;
            float reach = (i * 3) % spokes < _tornBy * 2 ? 0.45f : 1f;
            DrawLine(Vector2.Zero, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * reach, strand, 1.5f);
        }

        // Concentric rings, slightly polygonal like real webs (torn ones lose their outer rings)
        for (int ring = 1; ring <= 3 - Mathf.Min(_tornBy, 2); ring++)
        {
            float rr = r * ring / 3.5f;
            var pts = new Vector2[spokes + 1];
            for (int i = 0; i <= spokes; i++)
            {
                float a = _spin + i * Mathf.Tau / spokes;
                pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rr;
            }
            DrawPolyline(pts, new Color(WebColor, alpha * 0.85f), 1.2f);
        }
    }
}
