using Godot;

namespace Veilbound.Bosses;

/// <summary>
/// A boss fight's own random streams, seeded from the run seed, the boss and the floor, and fresh
/// at every spawn. The same seed therefore gives the same boss decisions whatever happened earlier
/// on the floor (Daily Rite: everyone faces the same fight), and nothing else in the game (camera
/// shake, drops, damage numbers) can shift them.
/// <list type="bullet">
/// <item><b>Deck</b>: which attack comes next.</item>
/// <item><b>Params</b>: an attack's parameters (gap positions, spin direction, teleport spots).</item>
/// <item><b>Fx</b>: cosmetic randomness only (web spokes, offsets that never affect damage).</item>
/// </list>
/// Boss code must use these and never Godot's global GD.Randf / GD.RandRange (a test checks).
/// </summary>
public sealed class BossRng : System.IDisposable
{
    public RandomNumberGenerator Deck { get; }
    public RandomNumberGenerator Params { get; }
    public RandomNumberGenerator Fx { get; }

    public BossRng(string bossId, int floor) : this(bossId, floor, Systems.RunRng.Seed) { }

    /// <summary>Streams for an explicit run seed (tests replay a fight without starting a run).</summary>
    public BossRng(string bossId, int floor, ulong runSeed)
    {
        ulong run = runSeed == 0 ? 1UL : runSeed;
        Deck = Make(run, $"boss:{bossId}:f{floor}:deck");
        Params = Make(run, $"boss:{bossId}:f{floor}:params");
        Fx = Make(run, $"boss:{bossId}:f{floor}:fx");
    }

    private static RandomNumberGenerator Make(ulong run, string name) =>
        new() { Seed = Systems.RunRng.Fnv1a(run, name) };

    /// <summary>A float in [from, to) from the params stream.</summary>
    public float Range(float from, float to) => Params.RandfRange(from, to);

    public void Dispose()
    {
        Deck.Dispose();
        Params.Dispose();
        Fx.Dispose();
    }
}
