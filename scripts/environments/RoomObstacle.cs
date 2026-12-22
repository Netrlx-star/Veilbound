using Godot;

namespace Veilbound.Environments;

public enum ObstacleType { Rock, Pot }

/// <summary>
/// Solid dungeon obstacle (Rock or Ceramic Pot).
/// Blocks player and projectile paths.
/// Pots can be destroyed by projectiles or bombs; Rocks are destroyed by bombs.
/// </summary>
public partial class RoomObstacle : StaticBody2D
{
    [Export] public ObstacleType Type { get; set; } = ObstacleType.Rock;

    /// <summary>Decides what is inside (0 to 1), set by the room so the same seed hides the same things.
    /// Below 0: rolled when it breaks.</summary>
    public float DropRoll { get; set; } = -1f;

    private Sprite2D _sprite;

    public override void _Ready()
    {
        CollisionLayer = 1; // Wall layer
        CollisionMask = 0;
        AddToGroup("obstacles");

        _sprite = GetNodeOrNull<Sprite2D>("Sprite2D");
        if (_sprite != null)
        {
            Systems.AssetGenerator.InitializeAssets();
            _sprite.Texture = (Type == ObstacleType.Rock)
                ? Systems.AssetGenerator.RockObstacleTexture
                : Systems.AssetGenerator.PotObstacleTexture;
        }

        // Rocks and pots cast shadows from the player's lantern (a smaller core so the sprite itself stays lit)
        Systems.RoomLighting.AddOccluder(GetNodeOrNull<CollisionShape2D>("CollisionShape2D"), 0.55f);
    }

    /// <summary>
    /// Hit by player tear or attack.
    /// </summary>
    public void TakeDamage(float damage)
    {
        if (Type == ObstacleType.Pot)
        {
            DestroyObstacle();
        }
    }

    /// <summary>
    /// Destroyed by bomb explosion or heavy impact.
    /// </summary>
    public void Explode()
    {
        DestroyObstacle();
    }

    private bool _destroyed;

    private void DestroyObstacle()
    {
        if (_destroyed) return;
        _destroyed = true;
        Systems.GameEvents.RaiseObstacleDestroyed(this);
        Systems.AudioManager.Instance?.PlaySfx(Type == ObstacleType.Pot ? Systems.SfxType.PotBreak : Systems.SfxType.RockBreak);
        // 35% chance to drop a consumable (Hearts, Coins, Bombs, Keys)
        float dropRoll = DropRoll >= 0f ? DropRoll : GD.Randf();
        var targetParent = GetParent() ?? (Node)GetTree().CurrentScene;

        if (dropRoll < 0.12f)
        {
            var pickup = new Items.ConsumablePickup();
            targetParent.CallDeferred(Node.MethodName.AddChild, pickup);
            pickup.CallDeferred(nameof(Items.ConsumablePickup.Initialize), GlobalPosition, (int)Items.ConsumableType.Coin, 0, 1);
        }
        else if (dropRoll < 0.22f)
        {
            var pickup = new Items.ConsumablePickup();
            targetParent.CallDeferred(Node.MethodName.AddChild, pickup);
            pickup.CallDeferred(nameof(Items.ConsumablePickup.Initialize), GlobalPosition, (int)Items.ConsumableType.Heart, 0, 1);
        }
        else if (dropRoll < 0.28f)
        {
            var pickup = new Items.ConsumablePickup();
            targetParent.CallDeferred(Node.MethodName.AddChild, pickup);
            pickup.CallDeferred(nameof(Items.ConsumablePickup.Initialize), GlobalPosition, (int)Items.ConsumableType.Bomb, 0, 1);
        }
        else if (dropRoll < 0.35f)
        {
            var pickup = new Items.ConsumablePickup();
            targetParent.CallDeferred(Node.MethodName.AddChild, pickup);
            pickup.CallDeferred(nameof(Items.ConsumablePickup.Initialize), GlobalPosition, (int)Items.ConsumableType.Key, 0, 1);
        }

        // Debris crumbling tween
        var tween = CreateTween();
        tween.Parallel().TweenProperty(this, "scale", Vector2.Zero, 0.2);
        tween.Parallel().TweenProperty(this, "modulate:a", 0.0f, 0.2);
        tween.Chain().TweenCallback(Callable.From(QueueFree));
    }
}
