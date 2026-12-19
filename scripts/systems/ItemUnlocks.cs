namespace Veilbound.Systems;

/// <summary>
/// Which items may appear in runs: items granted by achievements stay out of the pools until the
/// profile has unlocked them (ProgressionManager, using its run-start snapshot, so an unlock
/// earned mid-run only joins the pools from the next run).
/// </summary>
public static class ItemUnlocks
{
    public static bool IsAvailable(string itemId) => ProgressionManager.Instance?.IsItemAvailableThisRun(itemId) ?? true;
}
