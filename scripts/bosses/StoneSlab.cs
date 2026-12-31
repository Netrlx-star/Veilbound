using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// The slab of Slab Heave. The Goliath holds it over his head while its lane is marked and then throws it: as wide as the lane, too heavy to be cut or
/// sent back. It hurts once, and ends at a wall or at a stone, which breaks.
/// </summary>
public partial class StoneSlab : Node2D
{
    public const string Group = "boss_slabs";
    public const float HalfWidth = 24f, HalfDepth = 10f;
    private static readonly Color Edge = new(0.07f, 0.08f, 0.12f), Face = new(0.45f, 0.50f, 0.59f), Dark = new(0.31f, 0.35f, 0.43f), Rim = new(0.95f, 0.97f, 1.0f);

    public int Damage { get; set; } = 1;
    public Player.HurtCause Cause { get; set; } = Player.HurtCause.Unknown;
    /// <summary>Where it was torn out.</summary>
    public Vector2 From { get; set; }
    public bool Flying { get; private set; }
    public bool IsGone { get; private set; }

    private Vector2 _direction = Vector2.Down;
    private float _speed, _left;

    public override void _Ready()
    {
        AddToGroup(Group);
        ZIndex = 10;   // like a tear: above the heroes' effects
        Material = Systems.RoomLighting.Unlit;
        QueueRedraw();
    }

    /// <summary>In his hands: turned along the lane.</summary>
    public void Hold(Vector2 at, Vector2 direction)
    {
        GlobalPosition = at;
        Rotation = direction.Angle();
    }

    /// <summary>Off it goes, down the lane from <paramref name="from"/> for at most <paramref name="length"/> px.</summary>
    public void Throw(Vector2 from, Vector2 direction, float speed, float length)
    {
        Flying = true;
        _direction = direction;
        _speed = speed;
        _left = length;
        Hold(from, direction);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!Flying || IsGone) return;
        float step = _speed * (float)delta;
        GlobalPosition += _direction * step;
        _left -= step;
        foreach (var stone in StoneBlock.All(GetTree()))
            if (stone.Solid && Meets(GlobalPosition, _direction, stone.GlobalPosition, StoneBlock.Radius))
            {
                stone.Crumble();
                Shatter();
                return;
            }
        if (GetTree().GetFirstNodeInGroup("player") is Player.PlayerController pc && Meets(GlobalPosition, _direction, pc.GlobalPosition, GoliathShockwave.HeroHalfSize))
            pc.HurtBy(Damage, Cause);   // once: the hero is safe for a second after it
        if (_left <= 0f) Shatter();
    }

    /// <summary>Whether a slab at <paramref name="slab"/> touches something round.</summary>
    public static bool Meets(Vector2 slab, Vector2 direction, Vector2 other, float radius)
    {
        Vector2 to = other - slab;
        return Mathf.Abs(to.Dot(direction)) <= HalfDepth + radius && Mathf.Abs(to.Dot(direction.Orthogonal())) <= HalfWidth + radius;
    }

    private void Shatter()
    {
        SilkFx.Puff(this, GlobalPosition, 14, 18f, Face);
        Systems.AudioManager.Instance?.PlaySfx(Systems.SfxType.RockBreak, 0.04f, -2f);
        Systems.CameraShaker.Shake(0.15f);
        Fade(0.08f);
    }

    public void Fade(float seconds)
    {
        if (IsGone) return;
        IsGone = true;
        var t = CreateTween();
        t.TweenProperty(this, "modulate:a", 0f, seconds);
        t.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        // Across the direction it flies in; the white edge goes first
        DrawRect(new Rect2(-HalfDepth - 2, -HalfWidth, 2 * HalfDepth + 4, 2 * HalfWidth), Edge);
        DrawRect(new Rect2(-HalfDepth, -HalfWidth + 2, 2 * HalfDepth, 2 * HalfWidth - 4), Face);
        DrawRect(new Rect2(-HalfDepth, -HalfWidth + 2, 6, 2 * HalfWidth - 4), Dark);
        DrawRect(new Rect2(HalfDepth - 4, -HalfWidth, 4, 2 * HalfWidth), Rim);
        for (int k = 0; k < 4; k++) DrawRect(new Rect2(-4 + k % 2 * 4, -14 + k * 8, 2, 6), Dark);
    }
}
