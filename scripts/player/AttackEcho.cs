using Godot;
using System;

namespace Veilbound.Player;

/// <summary>
/// The Second Hand: an attack that happens again a moment later, from where the hero stood. A small clock face marks the place. It belongs to
/// the room, so it is gone with it.
/// </summary>
public partial class AttackEcho : Node2D
{
    public const int Every = 4, EveryWithHourglass = 3;
    public const float Delay = 0.9f, Share = 0.6f;
    private static readonly Color Gold = new(0.95f, 0.82f, 0.48f);

    private Action _again;
    private float _age;

    /// <summary>Leaves an echo of this attack if it is the one that counts.</summary>
    public static void Leave(PlayerController hero, Vector2 at, Action again)
    {
        var s = hero.Stats;
        if (!s.HasRelic("second_hand") || s.AttackCounter % (s.HasSynergy("stolen_minute") ? EveryWithHourglass : Every) != 0) return;
        if (Systems.RoomManager.Instance?.CurrentRoom is { } room) room.AddChild(new AttackEcho { _again = again, Position = at - room.GlobalPosition });
    }

    public override void _Ready()
    {
        AddToGroup("attack_echoes");
        ZIndex = 1;
        Material = Systems.RoomLighting.Unlit;
    }

    public override void _PhysicsProcess(double delta)
    {
        _age += (float)delta;
        QueueRedraw();
        if (_age < Delay) return;
        SetPhysicsProcess(false);
        QueueFree();
        if (Systems.RoomManager.Instance?.CurrentRoom == GetParent() && PlayerController.Instance is { Stats.CurrentHealth: > 0 }) _again();
    }

    public override void _Draw()
    {
        float k = Mathf.Min(1f, _age / Delay);
        var face = new Color(Gold, 0.25f + 0.25f * k);
        DrawArc(Vector2.Zero, 15f, 0f, Mathf.Tau, 24, face, 1.5f);
        for (int i = 0; i < 4; i++) DrawLine(Vector2.FromAngle(i * Mathf.Pi / 2f) * 11f, Vector2.FromAngle(i * Mathf.Pi / 2f) * 15f, face, 1.5f);
        DrawLine(Vector2.Zero, Vector2.FromAngle(-Mathf.Pi / 2f + k * Mathf.Tau) * 12f, new Color(Gold, 0.45f + 0.35f * k), 2f);
    }
}
