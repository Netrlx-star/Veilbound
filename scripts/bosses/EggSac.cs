using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// An egg sac the Shadow Weaver throws on the floor. It lands after a short arc, pulses faster and
/// faster, and hatches into a Fly after <see cref="HatchTime"/>. Any tear, blade or bomb pops it first,
/// which feeds the Weaver's Break meter. It never hurts the hero itself.
/// </summary>
public partial class EggSac : Area2D, IBreakable
{
    public const float FlightTime = 0.3f;
    /// <summary>Seconds from landing to hatching.</summary>
    public const float HatchTime = 4.0f;
    public const float HitRadius = 15f;

    /// <summary>The Weaver that laid it (told when it pops or hatches).</summary>
    public ShadowWeaverBoss Mother { get; set; }
    /// <summary>Where it was thrown from (global).</summary>
    public Vector2 From { get; set; }

    private static readonly Color Shell = new(0.74f, 0.50f, 1.0f), Rim = new(0.25f, 0.10f, 0.40f),
        Shine = new(0.95f, 0.88f, 1.0f), Hot = new(0.55f, 1.0f, 0.95f);

    private float _age;
    private bool _done;

    /// <summary>0 when it lands, 1 when it hatches.</summary>
    public float Ripeness => Mathf.Clamp((_age - FlightTime) / HatchTime, 0f, 1f);
    /// <summary>Popped, hatched or withered.</summary>
    public bool IsDone => _done;
    public float BreakRadius => HitRadius;
    public bool Landed => _age >= FlightTime;

    public override void _Ready()
    {
        ZIndex = 1;
        Material = Systems.RoomLighting.Unlit;
        AddToGroup("boss_sacs");
        AddToGroup(Breakables.Group);
        CollisionLayer = 16u;   // enemy bullets: what a blade's sweep looks for
        CollisionMask = 8u;     // player tears
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = HitRadius } });
        AreaEntered += area => { if (area is Player.Projectile { Hangs: false }) Break(); };
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done) return;
        _age += (float)delta;
        if (_age >= FlightTime + HatchTime)
        {
            _done = true;
            SilkFx.Puff(this, GlobalPosition, 12, 6f, Hot);
            if (Mother != null && IsInstanceValid(Mother)) Mother.OnSacHatched(this);
            QueueFree();
            return;
        }
        QueueRedraw();
    }

    public void Break()
    {
        if (_done) return;
        _done = true;
        SilkFx.Puff(this, GlobalPosition, 14, 6f, Shell);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.EggBreak);
        if (Mother != null && IsInstanceValid(Mother)) Mother.OnSacPopped(this);
        QueueFree();
    }

    /// <summary>Shrivels away without hatching or feeding the meter (phase change, the Weaver's death).</summary>
    public void Wither()
    {
        if (_done) return;
        _done = true;
        SetDeferred(Area2D.PropertyName.Monitoring, false);
        SetDeferred(Area2D.PropertyName.Monitorable, false);
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, 0.25);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        // In the air: drawn along an arc from the Weaver to where it lands (its hitbox waits at the spot)
        Vector2 at = Vector2.Zero;
        if (!Landed)
        {
            float t = _age / FlightTime;
            at = (From - GlobalPosition) * (1f - t) + new Vector2(0, -46f * Mathf.Sin(t * Mathf.Pi));
            DrawArc(Vector2.Zero, HitRadius, 0f, Mathf.Tau, 20, new Color(Shell, 0.5f), 2f);
        }
        float ripe = Ripeness;
        // Two beats a second at first, seven just before it hatches
        float beat = Mathf.Max(0f, Mathf.Sin(_age * Mathf.Lerp(6f, 22f, ripe * ripe)));
        float r = 10f + beat * (1f + 2f * ripe);
        DrawCircle(at + new Vector2(0, 9), 8f, new Color(0, 0, 0, 0.25f));
        PixelBall(at, r + 2f, Rim);
        PixelBall(at, r, Shell.Lerp(Hot, ripe * (0.35f + 0.65f * beat)));
        DrawRect(new Rect2(at.Round() + new Vector2(-5, -6), new Vector2(4, 4)), Shine);
        // The cracked rim that means "break me"
        DrawRect(new Rect2(at.Round() + new Vector2(0, -r), new Vector2(2, 6)), Rim);
        DrawRect(new Rect2(at.Round() + new Vector2(2, -r + 5), new Vector2(4, 2)), Rim);
    }

    /// <summary>A round shape made of 2 px blocks, like the rest of the art.</summary>
    private void PixelBall(Vector2 at, float r, Color c)
    {
        at = at.Round();
        for (float y = -r; y < r; y += 2f)
        {
            float half = Mathf.Round(Mathf.Sqrt(Mathf.Max(0f, r * r - (y + 1f) * (y + 1f))) / 2f) * 2f;
            if (half > 0f) DrawRect(new Rect2(at + new Vector2(-half, Mathf.Round(y)), new Vector2(half * 2f, 2f)), c);
        }
    }
}
