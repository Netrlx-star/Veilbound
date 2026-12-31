using Godot;
using Veilbound.Bosses.Rig;

namespace Veilbound.Bosses;

/// <summary>
/// The skin the Moulted Weaver leaves where she vanished. At first it is only a shadow: blows and tears go through it. Once its warning begins it
/// lights up, and one slash, explosion or tear breaks it, which feeds her Break meter; then its attack doesn't come. She times it and fires for it
/// (<see cref="ShadowWeaverBoss"/>), so Freeze and a Break work on it as on her other moves. It never touches the hero.
/// </summary>
public partial class WeaverHusk : Area2D, IBreakable
{
    public const float HitRadius = 24f;
    private static readonly Color Bone = new(0.96f, 0.90f, 0.76f), Line = new(0.55f, 0.48f, 0.42f), Leg = new(0.30f, 0.26f, 0.25f);

    /// <summary>Whose skin it is.</summary>
    public ShadowWeaverBoss Mother { get; set; }
    /// <summary>How she stood when she left it: her legs (hip, knee, foot), her side and the damage of her abdomen.</summary>
    public (Vector2 Hip, Vector2 Knee, Vector2 Foot)[] Legs { get; set; } = [];
    public bool Flipped { get; set; }
    public int Damage { get; set; }

    public float BreakRadius => HitRadius;
    public const string Group = "boss_husks";

    /// <summary>Its warning runs: it can be broken.</summary>
    public bool Awake { get; private set; }
    /// <summary>Broken, or its attack is over.</summary>
    public bool IsGone { get; private set; }

    private float _light;   // 0 a shadow, 1 lit

    public override void _Ready()
    {
        ZIndex = 0;
        Material = Systems.RoomLighting.Unlit;   // its attack is announced by its light
        AddToGroup(Group);
        AddToGroup(Breakables.Group);
        CollisionLayer = 16u;   // enemy bullets: what a blade's sweep looks for
        CollisionMask = 8u;     // player tears
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = HitRadius } });
        AreaEntered += area => { if (area is Player.Projectile { Hangs: false }) Break(); };
    }

    /// <summary>Its warning begins.</summary>
    public void Wake() => Awake = true;

    public void Break()
    {
        if (!Awake || IsGone) return;
        SilkFx.Puff(this, GlobalPosition, 20, 18f, Bone);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.ShellBreak);
        Fade(0.12f);
        if (Mother != null && IsInstanceValid(Mother)) Mother.OnHuskBroken();
    }

    /// <summary>It falls to dust, without feeding the meter.</summary>
    public void Fade(float seconds = 0.35f)
    {
        if (IsGone) return;
        IsGone = true;
        SetDeferred(Area2D.PropertyName.Monitoring, false);
        SetDeferred(Area2D.PropertyName.Monitorable, false);
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, seconds);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _PhysicsProcess(double delta)
    {
        _light = Mathf.MoveToward(_light, Awake ? 1f : 0f, (float)delta * 6f);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // The thread she holds it by
        if (!IsGone && Mother != null && IsInstanceValid(Mother) && !Mother.DebugVeiled())
        {
            Vector2 to = Mother.GlobalPosition - GlobalPosition;
            Vector2 mid = to / 2f + new Vector2(0, 14f * (1f - _light));   // taut once it wakes
            DrawPolyline([Vector2.Zero, mid, to], new Color(Bone, 0.25f + 0.55f * _light), 1.5f);
        }
        float v = 0.5f + 0.5f * _light;
        var seen = new Color(v, v, v, 0.55f + 0.45f * _light);
        foreach (var (hip, knee, foot) in Legs)
        {
            PixelSnap.Line(this, hip, knee, Line * seen, 4);
            PixelSnap.Line(this, knee, foot, Line * seen, 4);
            PixelSnap.Line(this, hip, knee, Leg * seen, 2);
            PixelSnap.Line(this, knee, foot, Leg * seen, 2);
        }
        var place = new Rect2(-32, -32, Flipped ? -64 : 64, 64);
        DrawTextureRect(Systems.AssetGenerator.WeaverAbdomenTexture(Damage, moulted: true), place, false, seen);
        DrawTextureRect(Systems.AssetGenerator.WeaverTorsoTexture(moulted: true), place, false, seen);
        // A hollow skin: dark where her eyes were, then a pale light in it
        DrawRect(new Rect2(-5, -13, 10, 5), new Color(0.08f, 0.06f, 0.08f, seen.A).Lerp(new Color(1f, 0.97f, 0.86f), _light));
    }
}
