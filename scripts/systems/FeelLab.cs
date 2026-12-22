using Godot;

namespace Veilbound.Systems;

/// <summary>
/// What the tests may see of hit pauses, camera kicks and numbers
/// (<c>load("res://scripts/systems/FeelLab.cs").new()</c>).
/// </summary>
public partial class FeelLab : RefCounted
{
    public int Pauses() => HitstopManager.Pauses;
    public float PauseGranted() => HitstopManager.Granted;
    public float PauseAdded() => HitstopManager.Added;
    public float KickUnits() => CameraShaker.Instance?.KickUnits ?? 0f;
    public bool LowHealth(int health, int max) => UI.HudSkin.IsLowHealth(health, max);
    /// <summary>Gold means "parry": a heavy number must not look like it.</summary>
    public bool HeavyNumberIsPale() { var c = UI.FloatingCombatText.HeavyColor; return c.R - c.B < 0.15f && c.R > 0.85f; }
}
