using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Rooms;

namespace Veilbound.Systems;

/// <summary>What has happened with the guest of this floor. Saved with the run; missing in saves from before there were any.</summary>
public sealed class GuestState
{
    /// <summary>The choice was made. The bell can still be rung a second time while its fight waits.</summary>
    public bool Used { get; set; }
    /// <summary>How often the bell rang for the next fight; 0 when that fight is won.</summary>
    public int Rings { get; set; }
}

/// <summary>
/// The guest room: one dead end on every floor with a choice in it, and what that choice does to the hero's next fight. It is placed after all other
/// rooms with random numbers of its own, so a floor with it is the floor without it plus one room.
/// </summary>
public sealed class GuestRooms(RoomManager rooms)
{
    /// <summary>Its number on the map. Fights, coins and distances only know the types 1 to 4.</summary>
    public const int Type = 6;
    public const int SinceVersion = 4;
    public const string Bell = "bell";
    public static readonly Color Tint = new(0.45f, 0.90f, 0.85f);
    private static readonly Vector2I Start = FloorPlan.Start;
    private static readonly Vector2I[] Steps = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };

    /// <summary>Strange rooms belong to this run: not to one from an older dungeon, a Trial or a showcase.</summary>
    public static bool Open => GameManager.Instance is { } gm && gm.RunContentVersion >= SinceVersion && gm.ActiveTrial == null && !gm.DemoMode && Showcase.Active == null;

    public GuestState State { get; private set; } = new();

    /// <summary>Who waits on this floor.</summary>
    public static string KindOn(int floor) => Bell;
    public static string Kind => KindOn(DifficultyScaler.CurrentFloor);
    public static string Sign => "🔔";

    /// <summary>The guest's sign on a map, a pixel of it as wide as this.</summary>
    public static void DrawSign(CanvasItem on, Vector2 centre, float pixel, Color color)
    {
        var rows = UI.UiGlyphs.Glyphs[Sign];
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#') on.DrawRect(new Rect2(centre + new Vector2(x - 5.5f, y - 5.5f) * pixel, Vector2.One * pixel), color);
    }

    /// <summary>An empty cell with one neighbour only, an ordinary fight; without one, beside the start room. (-1, -1) if the map has none.</summary>
    public static Vector2I PlaceOn(int[,] grid, ulong floorSeed)
    {
        int size = grid.GetLength(0);
        int At(Vector2I c) => c.X >= 0 && c.Y >= 0 && c.X < size && c.Y < size ? grid[c.X, c.Y] : 0;
        var besideFight = new List<Vector2I>();
        var besideStart = new List<Vector2I>();
        for (int x = 0; x < size; x++)
            for (int y = 0; y < size; y++)
            {
                var cell = new Vector2I(x, y);
                if (At(cell) != 0) continue;
                var near = Steps.Select(d => cell + d).Where(c => At(c) != 0).ToList();
                if (near.Count == 1 && At(near[0]) == 1) (near[0] == Start ? besideStart : besideFight).Add(cell);
            }
        var places = besideFight.Count > 0 ? besideFight : besideStart;
        if (places.Count == 0) return new Vector2I(-1, -1);
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(floorSeed, "guest") };
        return places[rng.RandiRange(0, places.Count - 1)];
    }

    private static Player.PlayerController Hero => Player.PlayerController.Instance is { } h && GodotObject.IsInstanceValid(h) ? h : null;
    private static int Floor => DifficultyScaler.CurrentFloor;

    // ── In the room ──

    /// <summary>Sets up the choice. Only once the hero has their things: a continued run gets them after its room is built.</summary>
    public void Furnish(Room room)
    {
        Stand(room, Vector2.Zero, "🔔", BellOffer, Ring);
    }

    private static void Stand(Room room, Vector2 from, string sign, Func<(string, bool)> offer, Action chosen)
        => room.AddChild(new EventStand { Position = new Vector2(Room.RoomWidth / 2f, Room.RoomHeight / 2f - 20f) + from, Sign = sign, Tint = Tint, Offer = offer, Chosen = chosen });

    private const string NoFight = "No fight is left on this floor.";

    private (string, bool) BellOffer()
    {
        const string once = "one more champion in your next fight, then an Omen", twice = "two more champions, then one of two trinkets";
        if (State.Used && State.Rings == 0) return ("The bell is silent.", false);
        if (State.Rings == 2) return ($"It rang twice:\n{twice}.", false);
        if (!rooms.FightLeft) return ($"The Bell of Trial\n{NoFight}", false);
        return State.Rings == 1 ? ($"It rang once:\n{once}.\nRing again: {twice}.\n[Stay: ring again]", true)
            : ($"The Bell of Trial\nRing once: {once}.\nRing twice: {twice}.\n[Stay: ring]", true);
    }

    private void Ring()
    {
        State.Used = true;
        State.Rings++;
        AudioManager.Instance?.PlaySfx(SfxType.Bell);
        CameraShaker.Shake(0.15f);
        Tell(State.Rings == 1 ? "A champion heard it" : "Two champions heard it");
        GameEvents.RaiseGuestChoice($"rang the bell, {State.Rings}");
    }

    private static void Tell(string text)
    {
        if (Hero is { } hero) UI.FloatingCombatText.Spawn(hero.GetTree().CurrentScene, hero.GlobalPosition + new Vector2(0, -44), text, Tint, true);
    }

    // ── In the next fight ──

    /// <summary>An ordinary fight on this floor begins. Also after leaving it unwon, and after Continue: the same foes answer.</summary>
    public void FightBegins(Room room, Vector2I cell)
    {
        if (State.Rings == 0) return;
        using var rng = RunRng.ForRoom("bell", Floor, cell);
        room.CallChampions(State.Rings, rng);
        Tell(State.Rings == 1 ? "The bell's champion waits" : "The bell's champions wait");
    }

    /// <summary>An ordinary fight is won: what was promised is due.</summary>
    public void FightWon(Room room, Vector2I cell)
    {
        if (State.Rings == 0) return;
        using var rng = RunRng.ForRoom("bellgift", Floor, Start);
        var first = State.Rings == 2 ? RoomManager.DrawTrinket(rng) : null;
        var second = first != null ? RoomManager.DrawTrinket(rng) : null;
        State.Rings = 0;
        if (first != null) rooms.Give(room, new(cell, FloorPlan.BellGift, first.Id, second?.Id ?? ""));
        else if (RoomManager.DrawOmen(rng) is { } omen) rooms.Give(room, new(cell, FloorPlan.BellGift, omen.Id, ""));
    }

    // ── Saved with the run ──
    public void Write(SavedRunData data) => data.Guest = State;
    public void Read(SavedRunData data) => State = data.Guest ?? new();
}
