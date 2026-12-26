using Godot;

namespace Veilbound.Enemies;

/// <summary>What a champion leaves where it died. It always shows itself first, and it goes when the room is won.</summary>
public abstract partial class DeathRemains : Node2D
{
    protected const string Group = "death_remains";
    protected float Age;

    public override void _Ready()
    {
        AddToGroup(Group);
        ZIndex = 3;   // on the floor: below bullets (10) and warnings (14 and up)
        Material = Systems.RoomLighting.Unlit;
    }

    public override void _EnterTree() => Systems.GameEvents.RoomCleared += OnRoomCleared;
    public override void _ExitTree() => Systems.GameEvents.RoomCleared -= OnRoomCleared;
    private void OnRoomCleared(int _) => QueueFree();

    public override void _PhysicsProcess(double delta)
    {
        Age += (float)delta;
        Step();
        QueueRedraw();
    }

    protected abstract void Step();
}

/// <summary>Plague: a green mark, then a poison cloud that hurts the hero once. Two at most; a third takes the oldest's place.</summary>
public partial class PoisonCloud : DeathRemains
{
    public const float MarkTime = 0.6f, CloudTime = 2.5f, Radius = 48f;
    private const int Most = 2;
    private static readonly Color Green = new(0.45f, 0.92f, 0.28f);
    private bool _spent;

    public override void _Ready()
    {
        base._Ready();
        int clouds = 0;
        var all = GetTree().GetNodesInGroup(Group);
        for (int i = all.Count - 1; i >= 0; i--)
            if (all[i] is PoisonCloud c && c != this && !c.IsQueuedForDeletion() && ++clouds >= Most) c.QueueFree();
    }

    protected override void Step()
    {
        if (Age >= MarkTime + CloudTime) { QueueFree(); return; }
        if (_spent || Age < MarkTime) return;
        if (Player.PlayerController.Instance is not { } hero || !IsInstanceValid(hero) || !hero.CanBeHurt) return;
        if (hero.GlobalPosition.DistanceTo(GlobalPosition) > Radius) return;
        _spent = true;
        hero.HurtBy(1, Player.HurtCause.Plague);
    }

    public override void _Draw()
    {
        if (Age < MarkTime)
        {
            float t = Age / MarkTime;
            DrawCircle(Vector2.Zero, Radius * t, new Color(Green, 0.10f));
            DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 40, new Color(Green, 0.45f + 0.35f * t), 2f);
            return;
        }
        float left = Mathf.Min(1f, (MarkTime + CloudTime - Age) / 0.4f) * (_spent ? 0.45f : 1f);   // spent: it still fades, but looks harmless
        DrawCircle(Vector2.Zero, Radius, new Color(0.20f, 0.45f, 0.12f, 0.32f * left));
        for (int i = 0; i < 9; i++)
        {
            float a = i * 2.4f + Age * (i % 2 == 0 ? 0.5f : -0.4f), r = Radius * (0.25f + 0.075f * i);
            float size = 9f + 3f * Mathf.Sin(Age * 3f + i);
            DrawCircle(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mathf.Min(r, Radius - size), size, new Color(Green, 0.20f * left));
        }
        DrawArc(Vector2.Zero, Radius, 0f, Mathf.Tau, 40, new Color(Green, 0.7f * left), 2f);
    }
}

/// <summary>Volatile: the body swells before it bursts into six shots.</summary>
public partial class SwellingBody : DeathRemains
{
    public const float SwellTime = 0.45f;
    public float ShotSpeed;
    public int ShotDamage;
    private static PackedScene _bullet;

    protected override void Step()
    {
        if (Age < SwellTime || IsQueuedForDeletion()) return;
        _bullet ??= GD.Load<PackedScene>("res://scenes/enemies/EnemyProjectile.tscn");
        for (int i = 0; i < 6; i++)
        {
            var shot = _bullet.Instantiate<EnemyProjectile>();
            shot.Direction = Vector2.FromAngle(i * Mathf.Tau / 6f);
            shot.Speed = ShotSpeed;
            shot.Damage = ShotDamage;
            shot.Cause = Player.HurtCause.Volatile;
            shot.Position = Position;
            GetParent().AddChild(shot);
        }
        Systems.CameraShaker.Shake(0.35f);
        QueueFree();
    }

    public override void _Draw()
    {
        float t = Mathf.Min(1f, Age / SwellTime), size = Mathf.Lerp(9f, 24f, t * t);
        bool blink = (int)(Age * Mathf.Lerp(10f, 26f, t)) % 2 == 0;
        DrawCircle(Vector2.Zero, size, new Color(0.80f, 0.30f, 0.08f, 0.85f));
        DrawCircle(Vector2.Zero, size * 0.62f, blink ? new Color(1f, 0.90f, 0.55f) : new Color(1f, 0.58f, 0.18f));
        DrawArc(Vector2.Zero, size, 0f, Mathf.Tau, 28, new Color(1f, 0.75f, 0.35f), 2f);
    }
}
