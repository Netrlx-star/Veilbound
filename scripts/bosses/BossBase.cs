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

    protected void EmitBossHealth()
    {
        EmitSignal(SignalName.BossHealthUpdated, CurrentHealth, MaxHealth);
    }
}
