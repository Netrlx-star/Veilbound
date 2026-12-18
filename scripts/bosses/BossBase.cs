using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// Shared base for every floor boss (Veil Goliath, Shadow Weaver, ...).
/// Bosses skip Champion rolls, use boss HP scaling, and report their health to the HUD boss bar.
/// </summary>
public partial class BossBase : Enemies.BaseEnemy
{
    [Signal] public delegate void BossHealthUpdatedEventHandler(float current, float max);

    /// <summary>Name shown on the boss intro splash and the boss health bar.</summary>
    public virtual string DisplayName => "VEIL BOSS";

    /// <summary>Subtitle shown under the name on the boss intro splash, by attack tier (0-2).</summary>
    public virtual string GetIntroSubtitle(int attackTier) => "Guardian of the Veil";

    /// <summary>Colour of the boss's death burst.</summary>
    protected virtual Color DeathColor => new(1.0f, 0.45f, 0.35f);

    protected void EmitBossHealth()
    {
        EmitSignal(SignalName.BossHealthUpdated, CurrentHealth, MaxHealth);
    }

    protected override void Die()
    {
        var tree = GetTree();
        var scene = tree?.CurrentScene;

        // Fairness: a dying boss's bullets vanish with it
        foreach (Node p in tree.GetNodesInGroup("enemy_projectiles")) p.QueueFree();

        // Big burst in the boss's colour
        if (scene != null)
        {
            var burst = new CpuParticles2D
            {
                GlobalPosition = GlobalPosition,
                OneShot = true,
                Explosiveness = 0.95f,
                Amount = 70,
                Lifetime = 1.0,
                Spread = 180.0f,
                Gravity = new Vector2(0, 60),
                InitialVelocityMin = 120.0f,
                InitialVelocityMax = 320.0f,
                ScaleAmountMin = 2.5f,
                ScaleAmountMax = 5.5f,
                Color = DeathColor,
                ZIndex = 30
            };
            scene.AddChild(burst);
            burst.Emitting = true;
            tree.CreateTimer(1.6, true, false, true).Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); };
        }

        Systems.CameraShaker.Shake(0.75f);

        // Brief dramatic slow-motion, restored on a real-time timer
        Engine.TimeScale = 0.35;
        tree.CreateTimer(0.7, true, false, true).Timeout += () => Engine.TimeScale = 1.0;

        base.Die();
    }
}
