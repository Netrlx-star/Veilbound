using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

public enum FoeKind { Slime, Fly, Shooter, Chaser, Charger, Turret, Guard }

/// <summary>A planned group of foes. Harder modes and deeper floors add foes of its own kinds, never others.</summary>
public sealed record Encounter(string Id, int Floor, params FoeKind[] Foes);

/// <summary>
/// The 18 groups, six for each of the first three floors; floor 3's are used from there on. Ids are permanent.
/// A new or changed group needs a new ContentVersion.
/// </summary>
public static class EncounterCatalog
{
    private const FoeKind S = FoeKind.Slime, F = FoeKind.Fly, H = FoeKind.Shooter, A = FoeKind.Chaser, C = FoeKind.Charger, T = FoeKind.Turret, G = FoeKind.Guard;
    /// <summary>Always the fight nearest the start of floor 1.</summary>
    public const string First = "first_steps";
    public const int MostShooters = 2, MostTurrets = 2, MostGuards = 1;

    public static readonly IReadOnlyList<Encounter> All = new Encounter[]
    {
        new(First, 1, S, S),
        new("swarm", 1, F, F, F, S),
        new("watcher", 1, H, S),
        new("cover", 1, H, F, F),
        new("hop", 1, S, S, F),
        new("crowd", 1, S, S, F, F),

        new("bull", 2, C, F, F),
        new("hunt", 2, A, G, H),
        new("crossing", 2, C, C, S),
        new("press", 2, A, G, S, S),
        new("volley", 2, H, H, C),
        new("flock", 2, F, F, F, F, H),

        new("sentry", 3, T, A, G),
        new("battery", 3, T, H, F, F),
        new("stampede", 3, C, C, A, G),
        new("siege", 3, T, T, S, S, G),
        new("gauntlet", 3, H, H, C, C, S),
        new("court", 3, T, C, H, F, F, F),
    };

    public static Encounter Find(string id) => All.FirstOrDefault(e => e.Id == id);

    /// <summary>Which table a floor draws from. Nightmare is one floor ahead.</summary>
    public static int TableOf(int floor, DifficultyMode mode) => System.Math.Clamp(floor + (mode == DifficultyMode.Nightmare ? 1 : 0), 1, 3);

    public static float MeanFoes(int table) => (float)All.Where(e => e.Floor == table).Average(e => e.Foes.Length);

    /// <summary>Every broken rule, for ContentValidator.</summary>
    public static List<string> Audit()
    {
        var problems = new List<string>();
        foreach (var twice in All.GroupBy(e => e.Id).Where(g => g.Count() > 1)) problems.Add($"group '{twice.Key}' exists twice");
        for (int floor = 1; floor <= 3; floor++)
            if (All.Count(e => e.Floor == floor) != 6) problems.Add($"floor {floor} needs six groups");
        foreach (var e in All)
        {
            if (e.Foes.All(k => k is H or T)) problems.Add($"group '{e.Id}' has nobody who comes to the hero");
            if (e.Foes.Count(k => k == H) > (e.Floor == 1 ? 1 : MostShooters)) problems.Add($"group '{e.Id}' has too many Shooters");
            if (e.Foes.Count(k => k == T) > (e.Floor == 1 ? 0 : MostTurrets)) problems.Add($"group '{e.Id}' has too many Turrets");
            if (e.Foes.Count(k => k == G) > (e.Floor == 1 ? 0 : MostGuards)) problems.Add($"group '{e.Id}' has too many Grave Guards");
            if (e.Foes[0] == G) problems.Add($"group '{e.Id}' starts with a Grave Guard, the sure champion of a cursed room");
        }
        return problems;
    }
}
