using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// While a boss changes its phase and can't be hurt, the floor of its room is 20% darker. It lies over the floor and its
/// decorations and under everything that stands or is painted on it as a warning; the boss's own light is lifted by as
/// much, so it doesn't fade along. Back to normal within 0.3 s, and gone with the boss.
/// </summary>
public partial class FloorShade : Node2D
{
    private const float Dark = 0.2f, In = 0.12f, Out = 0.28f;
    private SpineBoss _boss;
    private PointLight2D _aura;
    private float _energy, _alpha;

    public static void Under(SpineBoss boss)
    {
        if (boss.GetParent() is not Node2D room) return;
        var aura = boss.GetNodeOrNull<PointLight2D>("BossAura");
        foreach (var old in boss.GetTree().GetNodesInGroup("boss_floor_shade")) if (!old.IsQueuedForDeletion()) return;   // still there: it goes on
        var shade = new FloorShade { Name = "FloorShade", ZIndex = -4, _boss = boss, _aura = aura, _energy = aura?.Energy ?? 0f };
        shade.AddToGroup("boss_floor_shade");
        room.CallDeferred(Node.MethodName.AddChild, shade);
    }

    /// <summary>How dark the floor is now, 0 to 0.2 (tests).</summary>
    public float DebugDark() => _alpha;

    public override void _Process(double delta)
    {
        bool alive = IsInstanceValid(_boss) && !_boss.Dead;
        bool on = alive && _boss.InTransition;
        _alpha = Mathf.MoveToward(_alpha, on ? Dark : 0f, Dark * (float)delta / (on ? In : Out));
        if (alive && IsInstanceValid(_aura)) _aura.Energy = _energy / (1f - _alpha);
        QueueRedraw();
        if (!on && _alpha <= 0f) QueueFree();
    }

    public override void _Draw() =>
        DrawRect(new Rect2(Vector2.Zero, new Vector2(Systems.Room.RoomWidth, Systems.Room.RoomHeight)), new Color(0f, 0f, 0f, _alpha));
}
