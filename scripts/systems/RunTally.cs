namespace Veilbound.Systems;

/// <summary>
/// What happened to the hero's health in one run, in half hearts. <see cref="Player.PlayerStats.CurrentHealth"/> reports every change, so
/// Start + Won - Lost is always the health that is left. Saved with the run.
/// </summary>
public sealed class RunTally
{
    public int Start { get; set; }
    public int Lost { get; set; }
    public int Won { get; set; }
    /// <summary>The part of Won that came from striking back.</summary>
    public int Rally { get; set; }
    /// <summary>The least health after a loss, and on which floor. 0: nothing was lost yet.</summary>
    public int Lowest { get; set; }
    public int LowestFloor { get; set; }
    /// <summary>The run was saved by an older version: what happened before is not known.</summary>
    public bool Partial { get; set; }

    /// <summary>The run begins with this health: what came before doesn't count.</summary>
    public static RunTally From(int health) => new() { Start = health };

    public void Changed(int from, int to)
    {
        if (to >= from) { Won += to - from; return; }
        Lost += from - to;
        if (LowestFloor != 0 && to >= Lowest) return;
        Lowest = to;
        LowestFloor = DifficultyScaler.CurrentFloor;
    }
}
