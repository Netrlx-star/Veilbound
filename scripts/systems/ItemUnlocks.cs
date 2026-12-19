namespace Veilbound.Systems;

/// <summary>
/// Which items may appear in runs. Today every item is available; Phase 3 (achievements) will
/// lock some until they are unlocked. Item pools already ask here, so locking is one change.
/// Pools read this when drawing, and unlocks only take effect from the next run.
/// </summary>
public static class ItemUnlocks
{
    public static bool IsAvailable(string itemId) => true;
}
