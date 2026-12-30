using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using Veilbound.Items;
using Veilbound.Rooms;

namespace Veilbound.Systems;

/// <summary>What has happened with the guest of this floor. Saved with the run; missing in saves from before there were any.</summary>
public sealed class GuestState
{
    /// <summary>The choice was made. The bell can still be rung a second time while its fight waits.</summary>
    public bool Used { get; set; }
    /// <summary>How often the bell rang for the next fight; 0 when that fight is won.</summary>
    public int Rings { get; set; }
    /// <summary>What a won wager brings, "bomb" or "key"; "" when none is running.</summary>
    public string Stake { get; set; } = "";
    /// <summary>Blows that landed in the fight the wager is about.</summary>
    public int Hits { get; set; }
    /// <summary>What the altar offers, "relic given>relic got", fixed at the first visit.</summary>
    public List<string> Swaps { get; set; } = new();
    /// <summary>The hero paid to see what they would get.</summary>
    public bool Seen { get; set; }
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
    public const string Bell = "bell", Wager = "wager", Altar = "altar";
    /// <summary>Coins staked in a wager. The Tithe Warden, whose coins are health, keeps as many.</summary>
    public const int Stake = 3;
    public static readonly Color Tint = new(0.45f, 0.90f, 0.85f);
    private static readonly Vector2I Start = FloorPlan.Start;
    private static readonly Vector2I[] Steps = { Vector2I.Up, Vector2I.Down, Vector2I.Left, Vector2I.Right };

    /// <summary>Strange rooms belong to this run: not to one from an older dungeon, a Trial or a showcase.</summary>
    public static bool Open => GameManager.Instance is { } gm && gm.RunContentVersion >= SinceVersion && gm.ActiveTrial == null && !gm.DemoMode && Showcase.Active == null;

    public GuestState State { get; private set; } = new();

    /// <summary>
    /// Who waits on this floor, dealt by the seed: each of the three once in every three floors. Of the first three, floor 3 has the altar: before
    /// that many heroes own too few relics.
    /// </summary>
    public static string KindOn(ulong seed, int floor)
    {
        int three = (floor - 1) / 3;
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(seed, $"guests {three}") };
        var order = new[] { Bell, Wager, Altar };
        if ((rng.Randi() & 1) == 1) (order[0], order[1]) = (order[1], order[0]);
        int altar = three == 0 ? 2 : rng.RandiRange(0, 2);
        (order[altar], order[2]) = (order[2], order[altar]);
        return order[(floor - 1) % 3];
    }
    public static string Kind => KindOn(RunRng.Seed, DifficultyScaler.CurrentFloor);
    public static string Sign => Kind switch { Wager => "🎲", Altar => "⇄", _ => "🔔" };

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
        switch (Kind)
        {
            case Wager:
                foreach (var (x, prize) in new[] { (-90, "bomb"), (90, "key") })
                    Stand(room, new Vector2(x, 0), prize == "bomb" ? "💣" : "🗝", () => WagerOffer(prize), () => PutUp(prize));
                break;
            case Altar:
                Deal();
                if (State.Swaps.Count == 0) { Stand(room, Vector2.Zero, "⇄", () => (State.Used ? SwapMade : "The Swap Altar\nIt wants nothing that you carry.", false), null); break; }
                for (int i = 0; i < State.Swaps.Count; i++)
                {
                    var (give, get) = SwapOf(i);
                    Stand(room, new Vector2(State.Swaps.Count == 1 ? 0 : i == 0 ? -110 : 110, 0), "", () => SwapOffer(give, get), () => Swap(give, get), give);
                }
                Stand(room, new Vector2(0, 110), "👁", SeeOffer, See);
                break;
            default: Stand(room, Vector2.Zero, "🔔", BellOffer, Ring); break;
        }
    }

    private static void Stand(Room room, Vector2 from, string sign, Func<(string, bool)> offer, Action chosen, ItemData relic = null)
        => room.AddChild(new EventStand { Position = new Vector2(Room.RoomWidth / 2f, Room.RoomHeight / 2f - 20f) + from, Sign = sign, Relic = relic, Tint = Tint, Offer = offer, Chosen = chosen });

    private const string NoFight = "No fight is left on this floor.";

    private (string, bool) BellOffer()
    {
        string once = $"one more champion in your next fight, then {(RoomManager.HasOmens ? "an Omen" : "a bomb and a key")}";
        string twice = "two more champions, then " + RoomManager.TrinketsLeft() switch { 0 => RoomManager.HasOmens ? "an Omen" : "two bombs and two keys", 1 => "a trinket", _ => "one of two trinkets" };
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

    // ── The Swap Altar ──

    /// <summary>Their gift was given when they were found: they are never asked for.</summary>
    private static readonly HashSet<string> Spent = new() { "soul_vessel", "bone_cage", "gravediggers_spade", "wardens_keyring", "candle_ward" };
    private const string SwapMade = "The Swap Altar\nThe swap is made.";

    public static bool MayGive(ItemData relic, bool heartsFixed) => (relic.Tags & ItemTags.Curse) == 0 && (!Spent.Contains(relic.Id) || heartsFixed && relic.Id == "soul_vessel");

    /// <summary>What the altar could give for a relic: as rare, nothing in common, still to be found in this run.</summary>
    private static bool Answers(ItemData relic, ItemData given, bool heartsFixed) => relic.Quality == given.Quality && (relic.Tags & (given.Tags | ItemTags.Curse)) == 0
        && !(heartsFixed && relic.Id == "soul_vessel") && ItemUnlocks.IsAvailable(relic.Id);

    /// <summary>Two of the hero's relics and what each would become. Dealt at the first visit; the answers leave the item pool then. An altar that wanted nothing looks again.</summary>
    private void Deal()
    {
        if (State.Used || State.Swaps.Count > 0 || Hero is not { } hero || GameManager.Instance is not { } gm) return;
        bool heartsFixed = hero.Stats.MaxHealthLocked || hero.Hero?.CoinsAsHealth == true;
        using var rng = RunRng.ForRoom("altar", Floor, Start);
        var worn = hero.Stats.CollectedItems.Where(r => MayGive(r, heartsFixed)).Distinct().ToList();
        while (worn.Count > 0 && State.Swaps.Count < 2)
        {
            var give = worn[rng.RandiRange(0, worn.Count - 1)];
            worn.Remove(give);
            var all = ItemData.ItemCatalog.FindAll(r => Answers(r, give, heartsFixed));
            bool Free(ItemData r) => !gm.ItemPool.IsRemoved(r.Id) && !hero.Stats.HasRelic(r.Id);
            if (!all.Any(Free)) continue;
            // Drawn from all of them until one is free, so an earlier find doesn't shift this draw
            ItemData get;
            do get = all[rng.RandiRange(0, all.Count - 1)]; while (!Free(get));
            gm.ItemPool.Remove(get.Id);
            State.Swaps.Add($"{give.Id}>{get.Id}");
        }
    }

    /// <summary>For tests: everything a relic may become.</summary>
    public static IEnumerable<string> DebugAnswers(string id, bool heartsFixed) => MayGive(ItemData.FindById(id), heartsFixed) ? ItemData.ItemCatalog.Where(r => Answers(r, ItemData.FindById(id), heartsFixed)).Select(r => r.Id) : [];

    private (ItemData Give, ItemData Get) SwapOf(int i) => State.Swaps[i].Split('>') is { Length: 2 } s ? (ItemData.FindById(s[0]), ItemData.FindById(s[1])) : default;

    private static string Says(ItemData r) => r.ShareText is { Length: > 0 } share ? $"{r.Name}: {r.Description} {share}" : $"{r.Name}: {r.Description}";

    private (string, bool) SwapOffer(ItemData give, ItemData get)
    {
        if (State.Used) return (SwapMade, false);
        string gets = State.Seen ? Says(get) : $"another {ItemPool.QualityName(give.Quality).ToLowerInvariant()} relic that does something else";
        return ($"The Swap Altar\nGive {Says(give)}\nGet {gets}\n[Stay: swap]", true);
    }

    private (string, bool) SeeOffer()
    {
        if (State.Used) return (SwapMade, false);
        if (State.Seen) return ("You see what the altar holds.", false);
        int needs = Hero?.Hero?.CoinsAsHealth == true ? Stake * 2 : Stake;
        string text = "Look behind the veil:\nsee what you would get.";
        return Hero?.Stats.Coins >= needs ? ($"{text}\n[Stay: {Stake}¢]", true) : ($"{text}\n[Need More: {needs}¢]", false);
    }

    private void See()
    {
        Hero.MoveCoins(-Stake);
        State.Seen = true;
        AudioManager.Instance?.PlaySfx(SfxType.Coin);
        GameEvents.RaiseGuestChoice($"paid {Stake} coins to see the swaps");
    }

    private void Swap(ItemData give, ItemData get)
    {
        var hero = Hero;
        State.Used = true;
        hero.LoseRelic(give);
        get.ApplyTo(hero);
        hero.Stats.ItemsCollected++;
        hero.NotifyStatsChanged();
        UI.HUD.Instance?.ShowItemBanner(get.Name, $"{get.Description}\nfor your {give.Name}", get.ItemColor, ItemIcons.Get(get.Name));
        AudioManager.Instance?.PlayFanfare(get.Quality);
        GameEvents.RaiseGuestChoice($"swapped {give.Name} for {get.Name}");
    }

    /// <summary>Hits a wager forgives: blades end a fight sooner and are struck less.</summary>
    public static int HitsAllowed(CharacterDef hero, int floor)
        => hero == null || floor <= 1 ? 0 : hero.DualForm ? floor == 2 ? 1 : 2 : hero.Attack == AttackStyle.Blade ? 0 : floor == 2 ? 1 : 3;

    private (string, bool) WagerOffer(string prize)
    {
        var hero = Hero;
        if (hero == null) return ("", false);
        int allowed = HitsAllowed(hero.Hero, Floor);
        string bet = allowed switch { 0 => "you are not hit", 1 => "you are hit once at most", _ => $"you are hit {allowed} times at most" };
        if (State.Stake != "") return ($"The Wager runs:\n{bet} in your next fight on this floor. Win: {Stake}¢ and a {State.Stake}.", false);
        if (State.Used) return ("The Wager\nNo more bets on this floor.", false);
        string terms = $"The Wager\nStake {Stake}¢ that {bet} in your next fight on this floor.\nWin: {Stake}¢ back and a {prize}.\nLose: the {Stake}¢ are gone.";
        if (!rooms.FightLeft) return ($"The Wager\n{NoFight}", false);
        int needs = hero.Hero?.CoinsAsHealth == true ? Stake * 2 : Stake;   // the last coins of the Tithe Warden are their life
        return hero.Stats.Coins >= needs ? ($"{terms}\n[Stay: stake {Stake}¢]", true) : ($"{terms}\n[Need More: {needs}¢]", false);
    }

    private void PutUp(string prize)
    {
        Hero.MoveCoins(-Stake);
        State.Used = true;
        State.Stake = prize;
        State.Hits = 0;
        AudioManager.Instance?.PlaySfx(SfxType.Coin);
        Tell("The wager is on");
        GameEvents.RaiseGuestChoice($"staked {Stake} coins for a {prize}");
    }

    /// <summary>A blow landed, whoever pays for it. One too many and the stake is gone at once.</summary>
    public void HeroHit(Player.HurtCause cause, string paidBy, int left, int most)
    {
        if (State.Stake == "" || rooms.CurrentRoom is not { RoomType: 1, IsCleared: false }) return;
        if (++State.Hits <= HitsAllowed(Hero?.Hero, Floor)) return;
        State.Stake = "";
        AudioManager.Instance?.PlaySfx(SfxType.PotBreak);
        Tell("The wager is lost");
        GameEvents.RaiseGuestChoice("lost the wager");
    }

    private static void Tell(string text)
    {
        if (Hero is { } hero) UI.FloatingCombatText.Spawn(hero.GetTree().CurrentScene, hero.GlobalPosition + new Vector2(0, -44), text, Tint, true);
    }

    // ── In the next fight ──

    /// <summary>An ordinary fight on this floor begins. Also after leaving it unwon, and after Continue: the same foes answer.</summary>
    public void FightBegins(Room room, Vector2I cell)
    {
        if (State.Stake != "") Tell("The wager is on");
        if (State.Rings == 0) return;
        using var rng = RunRng.ForRoom("bell", Floor, cell);
        room.CallChampions(State.Rings, rng);
        Tell(State.Rings == 1 ? "The bell's champion waits" : "The bell's champions wait");
    }

    /// <summary>An ordinary fight is won: what was promised is due.</summary>
    public void FightWon(Room room, Vector2I cell)
    {
        if (State.Stake != "" && Hero is { } hero)
        {
            hero.MoveCoins(Stake);
            if (State.Stake == "key") hero.AddKeys(1); else hero.AddBombs(1);
            Tell($"Wager won: {Stake}¢ and a {State.Stake}");
            AudioManager.Instance?.PlaySfx(SfxType.Pickup);
            State.Stake = "";
            GameEvents.RaiseGuestChoice("won the wager");
        }
        if (State.Rings == 0) return;
        using var rng = RunRng.ForRoom("bellgift", Floor, Start);
        var first = State.Rings == 2 ? RoomManager.DrawTrinket(rng) : null;
        var second = first != null ? RoomManager.DrawTrinket(rng) : null;
        int each = State.Rings;
        State.Rings = 0;
        if (first != null) rooms.Give(room, new(cell, FloorPlan.BellGift, first.Id, second?.Id ?? ""));
        else if (RoomManager.DrawOmen(rng) is { } omen) rooms.Give(room, new(cell, FloorPlan.BellGift, omen.Id, ""));
        else if (Hero is { } ringer)   // a young profile has no Omens yet, and trinkets run out
        {
            ringer.AddBombs(each);
            ringer.AddKeys(each);
            Tell(each == 1 ? "The bell pays: a bomb and a key" : "The bell pays: two bombs and two keys");
            AudioManager.Instance?.PlaySfx(SfxType.Pickup);
        }
    }

    // ── Saved with the run ──
    public void Write(SavedRunData data) => data.Guest = State;
    public void Read(SavedRunData data)
    {
        State = data.Guest ?? new();
        State.Swaps.RemoveAll(s => s.Split('>') is not { Length: 2 } p || ItemData.FindById(p[0]) == null || ItemData.FindById(p[1]) == null);
    }
}
