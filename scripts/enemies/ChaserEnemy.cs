using Godot;

namespace Veilbound.Enemies;

/// <summary>
/// A chaser enemy that walks directly toward the player.
/// Inspired by Isaac's Gapers — slow, persistent, contact damage.
/// </summary>
public partial class ChaserEnemy : BaseEnemy
{
    protected override Player.HurtCause TouchCause => Player.HurtCause.Chaser;
    private Node2D _player;

    protected override string ArtActorId => "enemy_chaser";
    protected override float Lean => 3f;
    /// <summary>A blow doesn't stop it: whoever strikes it has to give way.</summary>
    protected override float KnockbackResist => 1f;
    protected override bool Braces => true;

    protected override void EnemyReady()
    {
        MaxHealth = 15.0f;
        CurrentHealth = MaxHealth;
        MoveSpeed = 60.0f;
        ContactDamage = 1.0f;
    }

    protected override void EnemyPhysicsProcess(double delta)
    {
        _player ??= GetTree().GetFirstNodeInGroup("player") as Node2D;

        if (_player == null)
        {
            Velocity = Vector2.Zero;
            return;
        }

        // Awake from the start of the fight: nobody can wait at the door
        Velocity = Toward(_player.GlobalPosition, delta) * MoveSpeed;
        if (Sprite != null && Velocity.X != 0) Sprite.FlipH = Velocity.X < 0;
    }
}
