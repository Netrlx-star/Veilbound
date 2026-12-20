using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Manages micro freeze-frames (hitstop) on projectile impacts, critical strikes, and heavy hits.
/// Brief temporal dampening gives physical inertia and kinetic weight to 2D pixel combat.
/// The freeze is an entry in <see cref="TimeScaleService"/>, so it can never cancel a longer
/// slow-down (a boss's death slow-motion) that started during it.
/// </summary>
public static class HitstopManager
{
    private static ulong _frozenUntilMs;

    /// <summary>
    /// Freezes global simulation timescale for the specified duration (in wall-clock seconds).
    /// Standard hit: ~0.035s (2 frames). Critical hit: ~0.065s (4 frames).
    /// A freeze that starts while another is running is ignored (no stacking into long stalls).
    /// </summary>
    public static void Freeze(Node caller, float durationSeconds = 0.035f)
    {
        if (caller == null || Time.GetTicksMsec() < _frozenUntilMs) return;
        _frozenUntilMs = Time.GetTicksMsec() + (ulong)(durationSeconds * 1000f);
        TimeScaleService.Push(caller, 0.05f, durationSeconds);
    }
}
