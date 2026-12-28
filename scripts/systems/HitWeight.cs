using Godot;

namespace Veilbound.Systems;

/// <summary>How much a hit weighs. It decides the pause, the camera kick, the pieces and the sound.</summary>
public enum HitWeight { Tick, Light, Medium, Heavy }

/// <summary>What the look and sound of a hit need to know. The weight is stated by whoever deals it, never guessed.</summary>
public readonly record struct HitInfo(HitWeight Weight, DamageSource From, Vector2 Direction = default, HeroElement Element = null,
    Player.HitSource Source = Player.HitSource.Proc, bool ShowNumber = true);

/// <summary>
/// The table of the hit-weight design (docs/superpowers/specs/2026-12-22-hit-weight-design.md). A world pixel is one unit.
/// </summary>
public static class HitWeights
{
    public const float HurtPause = 0.080f, HurtKick = 4f, KillPause = 0.020f;
    /// <summary>A hero's own hit worth this many times their damage is heavy.</summary>
    public const float HeavyShare = 1.5f;

    /// <summary>Seconds the world stands still. Only a blade gets the extra for a kill: a shot lands far from the hero.</summary>
    public static float Pause(HitInfo hit, bool killed)
    {
        float pause = hit.Weight switch { HitWeight.Medium => 0.035f, HitWeight.Heavy => 0.060f, _ => 0f };
        return killed && hit.Source == Player.HitSource.Blade ? pause + KillPause : pause;
    }

    public static float Kick(HitWeight weight) => weight switch { HitWeight.Medium => 1f, HitWeight.Heavy => 3f, _ => 0f };

    /// <summary>The weight of a hit that goes through the pipeline, when its source didn't state one.</summary>
    public static HitWeight Of(Player.HitContext hit, float damage)
    {
        if (hit.Attack == null) return HitWeight.Light;
        if (hit.Attack.BaseDamage > 0f && damage >= hit.Attack.BaseDamage * HeavyShare - 0.001f) return HitWeight.Heavy;
        return hit.Source == Player.HitSource.Blade || hit.Attack.Star ? HitWeight.Medium : HitWeight.Light;
    }
}
