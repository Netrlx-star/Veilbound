namespace Veilbound.Player;

/// <summary>
/// How far the hero has struck back towards the next half heart of Rally, in sixths: 3 swings or 2 shots pay one, and the Sundered may mix
/// them. One attack counts once, however many foes it hits. A new wound starts the count again.
/// </summary>
public sealed class RallyCount
{
    public const int Full = 6;
    private const int Swing = 2, QuickSwing = 3, Shot = 3;

    /// <summary>Sixths of the next half heart.</summary>
    public int Points { get; private set; }
    /// <summary>Two swings are enough: Bloodsworn, and the Trial where nothing else heals.</summary>
    public bool Quick { get; set; }

    /// <summary>What one attack that hit is worth. A fully charged fireball pays at once.</summary>
    public int Worth(bool blade, bool charged) => charged ? Full : !blade ? Shot : Quick ? QuickSwing : Swing;

    /// <summary>Attacks of this kind for half a heart.</summary>
    public int Needed(bool blade) => Full / Worth(blade, false);

    /// <summary>Counts it. True: half a heart is earned.</summary>
    public bool Add(int points)
    {
        Points += points;
        if (Points < Full) return false;
        Points -= Full;
        return true;
    }

    public void Clear() => Points = 0;
}
