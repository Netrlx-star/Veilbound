namespace Veilbound.Systems;

/// <summary>Where damage to a foe came from (the bars on the end page). None: the game itself or a test, not counted. The order is stored: only add at the end, before None.</summary>
public enum DamageSource { Attack, Power, Relics, Ailments, Bombs, None }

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

    /// <summary>Health taken from foes by <see cref="DamageSource"/>. Null if the run began in a version that didn't count it: then Wards and coins aren't known either.</summary>
    public float[] Dealt { get; set; }
    public int WardsBroken { get; set; }
    /// <summary>Coins the Tithe Warden paid for hits.</summary>
    public int CoinsPaid { get; set; }

    /// <summary>The run begins with this health: what came before doesn't count.</summary>
    public static RunTally From(int health) => new() { Start = health, Dealt = new float[(int)DamageSource.None] };

    /// <summary>A foe was hit and has this health now. A killing blow counts for what was left only.</summary>
    public void Hit(DamageSource source, float damage, float healthNow)
    {
        if (Dealt != null && (int)source < Dealt.Length) Dealt[(int)source] += System.Math.Max(0f, damage + System.Math.Min(0f, healthNow));
    }

    public void Changed(int from, int to)
    {
        if (to >= from) { Won += to - from; return; }
        Lost += from - to;
        if (LowestFloor != 0 && to >= Lowest) return;
        Lowest = to;
        LowestFloor = DifficultyScaler.CurrentFloor;
    }
}
