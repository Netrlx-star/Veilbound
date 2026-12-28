namespace Veilbound.Player;

/// <summary>
/// How far the hero has struck back towards the next half heart of Rally, in twelfths: 3 swings or 2 shots pay one, and the Sundered may mix
/// them. Thin Blood asks for one more of each. One attack counts once, however many foes it hits. A new wound starts the count again.
/// </summary>
public sealed class RallyCount
{
    private const int Full = 12;

    private int _points;
    /// <summary>Sixths of the next half heart, as the HUD draws it.</summary>
    public int Sixths => _points * 6 / Full;
    /// <summary>Two swings are enough: Bloodsworn, and the Trial where nothing else heals.</summary>
    public bool Quick { get; set; }
    /// <summary>The burden of Thin Blood.</summary>
    public bool Thin { get; set; }

    /// <summary>What one attack that hit is worth. A fully charged fireball pays at once, with Thin Blood two thirds.</summary>
    public int Worth(bool blade, bool charged) => charged ? Thin ? 8 : Full : Full / Needed(blade);

    /// <summary>Attacks of this kind for half a heart.</summary>
    public int Needed(bool blade) => (blade && !Quick ? 3 : 2) + (Thin ? 1 : 0);

    /// <summary>Counts it. True: half a heart is earned.</summary>
    public bool Add(int points)
    {
        _points += points;
        if (_points < Full) return false;
        _points -= Full;
        return true;
    }

    public void Clear() => _points = 0;
}
