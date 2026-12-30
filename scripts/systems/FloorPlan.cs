using Godot;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Environments;

namespace Veilbound.Systems;

/// <summary>What waits in one fight room.</summary>
public sealed record RoomPlan(RoomLayout Layout, bool FlipX, bool FlipY, Encounter Group, bool Cursed, IReadOnlyList<(FoeKind Kind, Vector2 At)> Foes)
{
    /// <summary>How many foes at the end of the list the dark way added, and how many of the room's foes it makes champions. None of them leaves anything.</summary>
    public int Added { get; init; }
    public int Champions { get; init; }
    public Vector2 RewardPlace => Layout.RewardPlace(FlipX, FlipY);
    /// <summary>Two places for the gift of a promise and two for a dark floor's, all free at once.</summary>
    public Vector2 GiftPlace(int slot) => Layout.GiftPlaces(FlipX, FlipY)[slot];
    public override string ToString() => $"{Layout.Id}{(FlipX ? "-" : "")}{(FlipY ? "|" : "")} {Group.Id}{(Cursed ? " cursed" : "")} "
        + string.Join(" ", Foes.Select(f => $"{f.Kind}@{f.At.X:0},{f.At.Y:0}"))
        + (Added > 0 ? $" +{Added}" : "") + (Champions > 0 ? $" *{Champions}" : "");
}

/// <summary>
/// Deals the drawn rooms and the planned groups to the fights of a floor. It depends only on the seed, the floor, its map and the mode, so
/// the way the hero walks can't change it and nothing of it is saved.
/// </summary>
public static class FloorPlan
{
    /// <summary>Whose gift it is: its first place (see RoomPlan.GiftPlace).</summary>
    public const int BellGift = 0, DarkGift = 2;
    /// <summary>Rooms of a dark floor with one more champion.</summary>
    public const int DarkChampionRooms = 2;
    public const float FoeDistance = 48f, TurretDistance = 300f;
    public static readonly Vector2I Start = new(4, 4);
    private static readonly Vector2I[] Steps = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };

    /// <summary>The plan of every fight on this map (cells of type 1, without the start room).</summary>
    public static Dictionary<Vector2I, RoomPlan> Make(ulong seed, int floor, int[,] grid, DifficultyMode mode)
    {
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(seed, $"plan:f{floor}") };
        var cells = FightsByDistance(grid);
        var layouts = DealLayouts(seed, floor, rng);
        int table = EncounterCatalog.TableOf(floor, mode);
        var groups = Shuffled(EncounterCatalog.All.Where(e => e.Floor == table), rng);
        int first = groups.FindIndex(e => e.Id == EncounterCatalog.First);
        if (first > 0) (groups[0], groups[first]) = (groups[first], groups[0]);

        // Whoever gets the first card is the fight nearest the start; the others come in the order of the map
        var plan = new Dictionary<Vector2I, RoomPlan>();
        for (int i = 0; i < cells.Count; i++)
        {
            var layout = layouts[i % layouts.Count];
            var group = groups[i % groups.Count];
            bool flipX = rng.Randf() < 0.5f, flipY = rng.Randf() < 0.5f;
            bool cursed = DifficultyScaler.RollCursedRoom(floor, mode, rng);
            plan[cells[i]] = Room(layout, flipX, flipY, group, cursed, floor, mode, rng);
        }
        return plan;
    }

    /// <summary>The dark way down: the same floor with one more foe in every fight and one more champion in two of them.</summary>
    public static void Darken(Dictionary<Vector2I, RoomPlan> plan, ulong seed, int floor)
    {
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(seed, $"dark:f{floor}") };
        var cells = plan.Keys.OrderBy(c => c.Y).ThenBy(c => c.X).ToList();
        foreach (var c in cells) plan[c] = WithOneMore(plan[c], floor, rng) with { Added = 1 };
        foreach (var c in Shuffled(cells, rng).Take(DarkChampionRooms)) plan[c] = plan[c] with { Champions = 1 };
    }

    /// <summary>One room: the group, the foes this floor and mode add to it, and a place for each.</summary>
    public static RoomPlan Room(RoomLayout layout, bool flipX, bool flipY, Encounter group, bool cursed, int floor, DifficultyMode mode, RandomNumberGenerator rng)
    {
        var kinds = group.Foes.ToList();
        float more = DifficultyScaler.GetMeanEnemyCount(floor, mode, cursed) - EncounterCatalog.MeanFoes(group.Floor);
        int extra = Mathf.Max(0, Mathf.FloorToInt(more) + (rng.Randf() < more - Mathf.Floor(more) ? 1 : 0));
        for (int i = 0; i < extra; i++)
        {
            var allowed = MoreOf(kinds, floor);
            kinds.Add(allowed[rng.RandiRange(0, allowed.Count - 1)]);
        }

        var places = layout.FoePlaces(flipX, flipY);
        var foes = new List<(FoeKind Kind, Vector2 At)>();
        // Turrets first: only few places are theirs
        foreach (var kind in kinds.OrderBy(k => k == FoeKind.Turret ? 0 : 1))
        {
            var free = FreeFor(kind, places, foes);
            foes.Add((kind, free[rng.RandiRange(0, free.Count - 1)]));
        }
        return new RoomPlan(layout, flipX, flipY, group, cursed, foes);
    }

    /// <summary>The same room with one more foe of the kinds that are there, the last in its list, no closer to a door than they are.</summary>
    public static RoomPlan WithOneMore(RoomPlan plan, int floor, RandomNumberGenerator rng)
    {
        static float ToDoor(Vector2 at) => RoomLayoutCatalog.Doors.Min(d => d.DistanceTo(at));
        float nearest = plan.Foes.Min(f => ToDoor(f.At));
        var places = plan.Layout.FoePlaces(plan.FlipX, plan.FlipY).FindAll(p => ToDoor(p) >= nearest);
        var kinds = MoreOf(plan.Foes.Select(f => f.Kind).ToList(), floor).Where(k => FreeFor(k, places, plan.Foes).Count > 0).ToList();
        var kind = kinds.Count > 0 ? kinds[rng.RandiRange(0, kinds.Count - 1)] : floor > 1 ? FoeKind.Chaser : FoeKind.Slime;   // all others are at their most
        var free = FreeFor(kind, places, plan.Foes);
        return plan with { Foes = plan.Foes.Append((kind, free[rng.RandiRange(0, free.Count - 1)])).ToList() };
    }

    /// <summary>The kinds of a group that may come once more.</summary>
    private static List<FoeKind> MoreOf(List<FoeKind> kinds, int floor) => kinds.Distinct().Where(k => k switch
    {
        FoeKind.Shooter => floor > 1 && kinds.Count(x => x == k) < EncounterCatalog.MostShooters,
        FoeKind.Turret => floor > 1 && kinds.Count(x => x == k) < EncounterCatalog.MostTurrets,
        FoeKind.Guard => false,   // one is enough
        _ => true
    }).ToList();

    private static List<Vector2> FreeFor(FoeKind kind, List<Vector2> places, IReadOnlyList<(FoeKind Kind, Vector2 At)> foes)
    {
        var free = places.Where(p => foes.All(f => f.At.DistanceTo(p) >= FoeDistance)).ToList();
        if (kind != FoeKind.Turret) return free;
        free = free.Where(RoomLayout.IsTurretPlace).ToList();
        return foes.Any(f => f.Kind == FoeKind.Turret)
            ? free.Where(p => foes.All(f => f.At.DistanceTo(p) >= TurretDistance)).ToList()
            : free.Where(p => free.Any(q => q.DistanceTo(p) >= TurretDistance)).ToList();
    }

    /// <summary>Floors 1 to 3 have six layouts each. From floor 4 on all 18 are dealt over three floors, so none comes back before the others were used.</summary>
    private static List<RoomLayout> DealLayouts(ulong seed, int floor, RandomNumberGenerator rng)
    {
        if (floor <= 3) return Shuffled(RoomLayoutCatalog.All.Where(l => l.Floor == floor), rng);
        using var deck = new RandomNumberGenerator { Seed = RunRng.Fnv1a(seed, $"deck:{(floor - 4) / 3}") };
        return Shuffled(RoomLayoutCatalog.All, deck).Skip((floor - 4) % 3 * 6).Take(6).ToList();
    }

    private static List<T> Shuffled<T>(IEnumerable<T> cards, RandomNumberGenerator rng)
    {
        var list = cards.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.RandiRange(0, i);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    private static bool IsRoom(int[,] grid, Vector2I c)
        => c.X >= 0 && c.Y >= 0 && c.X < grid.GetLength(0) && c.Y < grid.GetLength(1) && grid[c.X, c.Y] is >= 1 and <= 4;   // the hidden room is no way

    private static List<Vector2I> FightsByDistance(int[,] grid)
    {
        var seen = new List<Vector2I> { Start };
        for (int i = 0; i < seen.Count; i++)
            foreach (var d in Steps)
                if (IsRoom(grid, seen[i] + d) && !seen.Contains(seen[i] + d)) seen.Add(seen[i] + d);
        return seen.Where(c => c != Start && grid[c.X, c.Y] == 1).ToList();
    }

    /// <summary>How many fights lie on the shortest way from the start to the boss; of several, on the one with the fewest. 0 without a boss.</summary>
    public static int FightsBeforeBoss(int[,] grid)
    {
        var best = new Dictionary<Vector2I, int> { [Start] = 0 };
        var ring = new List<Vector2I> { Start };
        while (ring.Count > 0)
        {
            var next = new Dictionary<Vector2I, int>();
            foreach (var at in ring)
                foreach (var d in Steps)
                {
                    var to = at + d;
                    if (!IsRoom(grid, to) || best.ContainsKey(to)) continue;
                    int fights = best[at] + (grid[to.X, to.Y] == 1 ? 1 : 0);
                    if (!next.TryGetValue(to, out int known) || fights < known) next[to] = fights;
                }
            foreach (var (cell, fights) in next)
            {
                if (grid[cell.X, cell.Y] == 2) return fights;
                best[cell] = fights;
            }
            ring = next.Keys.ToList();
        }
        return 0;
    }
}
