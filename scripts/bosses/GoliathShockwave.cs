using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// The Goliath's landing shockwave. First a warning: the edge of the crater glows for
/// <see cref="Gather"/> seconds and a thin ring shows how far the wave will reach. Then a band
/// <see cref="Thickness"/> px thick grows from <see cref="StartRadius"/> to <see cref="EndRadius"/> over
/// <see cref="Duration"/> seconds. It hurts the hero once, only while the band passes over them, so it can
/// be dashed through (the dash's invulnerability), outrun, or avoided by standing close to the Goliath.
/// Drawn as a stepped pixel ring, hot at the front edge.
/// </summary>
public partial class GoliathShockwave : Node2D
{
    private const string Group = "boss_shockwaves";

    /// <summary>Warning time before the band moves or hurts. A hero waiting at the crater's edge has seen nothing about it yet.</summary>
    public const float Gather = 0.35f;
    /// <summary>Half the hero's hurtbox, added to the band when testing a hit.</summary>
    public const float HeroHalfSize = 10f;

    public float StartRadius { get; set; } = 56f;
    public float EndRadius { get; set; } = 140f;
    public float Duration { get; set; } = 0.45f;
    public float Thickness { get; set; } = 12f;
    public int Damage { get; set; } = 1;

    /// <summary>True once the band rolls (and can hurt).</summary>
    public bool Rolling => _t >= Gather;
    public float Radius => Mathf.Lerp(StartRadius, EndRadius, RollProgress);
    public bool HitHero { get; private set; }

    private float RollProgress => Mathf.Clamp((_t - Gather) / Duration, 0f, 1f);
    private float _t;

    public Color Hot { get; set; } = new(1.0f, 0.62f, 0.25f);
    public Color Dim { get; set; } = new(0.75f, 0.25f, 0.12f);
    public Player.HurtCause Cause { get; set; } = Player.HurtCause.Unknown;

    public static GoliathShockwave Spawn(Node owner, Vector2 at, int damage)
    {
        var w = new GoliathShockwave { Damage = damage, ZIndex = 2 };
        w.AddToGroup(Group);
        owner.GetTree().CurrentScene?.AddChild(w);
        w.GlobalPosition = at;
        return w;
    }

    /// <summary>Removes every shockwave at once (its boss died, broke or changed phase).</summary>
    public static void ClearAll(SceneTree tree)
    {
        if (tree == null) return;
        foreach (Node n in tree.GetNodesInGroup(Group))
            if (n is GoliathShockwave w)
            {
                w.HitHero = true;   // no hit in the rest of this frame either
                w.Visible = false;
                w.QueueFree();
            }
    }

    public override void _PhysicsProcess(double delta)
    {
        _t += (float)delta;
        if (Rolling && !HitHero && GetTree().GetFirstNodeInGroup("player") is Player.PlayerController pc)
        {
            float d = pc.GlobalPosition.DistanceTo(GlobalPosition);
            if (Mathf.Abs(d - Radius) <= Thickness / 2f + HeroHalfSize)
            {
                HitHero = true;
                pc.HurtBy(Damage, Cause);
            }
        }
        if (_t >= Gather + Duration) QueueFree();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!Rolling)
        {
            // Warning: the crater's edge heats up, and a dotted ring marks the reach
            float g = _t / Gather;
            Ring(StartRadius, 4f, new Color(Dim.Lerp(Hot, g), 0.35f + 0.55f * g), 7f);
            Ring(EndRadius, 3f, new Color(Hot, 0.6f), 12f);
            return;
        }
        float a = 1f - RollProgress * 0.6f;
        // A solid band as wide as what it hits: hot front edge, dimmer body
        Ring(Radius - 2f, 8f, new Color(Dim, a * 0.55f), 7f);
        Ring(Radius + Thickness / 2f - 2f, 4f, new Color(Hot, a), 4f);
    }

    /// <summary>A ring of square pixels, one every <paramref name="spacing"/> px (wider than the pixel: a dotted line).</summary>
    private void Ring(float radius, float pixel, Color color, float spacing)
    {
        int segments = Mathf.Max(24, Mathf.CeilToInt(Mathf.Tau * radius / spacing));
        for (int i = 0; i < segments; i++)
        {
            Vector2 at = (Vector2.FromAngle(Mathf.Tau * i / segments) * radius).Round();
            DrawRect(new Rect2(at - new Vector2(pixel, pixel) / 2f, new Vector2(pixel, pixel)), color);
        }
    }
}
