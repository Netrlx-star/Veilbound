using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Veilbound.Items;
using Veilbound.Player;

namespace Veilbound.Systems;

/// <summary>Home through the portal, by the hero's death, or left for a new run.</summary>
public enum RunEnding { Home, Fell, Left }

/// <summary>One run as the end page, the Chronicle and the database know it. Health in half hearts.</summary>
public sealed class RunRecord
{
    public long Id;
    public DateTime EndedAt = DateTime.UtcNow;
    public string Hero, Difficulty, Kind = "standard", Seed = "", KilledBy = "";
    public int ContentVersion, Floor, Rooms, Kills;
    public bool Victory, GivenUp;
    public double Seconds;
    public int StartHealth, MaxHealth, Health, HealthLost, HealthWon, RallyWon, LowestHealth, LowestFloor;
    /// <summary>A part of the run was played with a version that didn't count health yet.</summary>
    public bool Partial;
    /// <summary>Relic ids in the order they were taken.</summary>
    public List<string> Relics = new();
    /// <summary>Pairs and sets in the order they were completed. Null in runs stored before database version 5.</summary>
    public List<string> Synergies;
    public List<string> Burdens = new();
    /// <summary>An id of HeroPaths, "" for the hero as ever.</summary>
    public string Path = "";
    /// <summary>What the relics did to one attack, ready to show; "" when it isn't known.</summary>
    public string Attack = "";
    /// <summary>Damage by <see cref="DamageSource"/>, Wards broken and coins paid for hits. Null when a part of the run wasn't counted.</summary>
    public float[] Dealt;
    public int WardsBroken, CoinsPaid;

    public CharacterDef HeroDef => CharacterCatalog.All.FirstOrDefault(h => h.Id == Hero) ?? CharacterCatalog.All[0];
    /// <summary>"Vow-Keeper".</summary>
    public string HeroName => NameOf(HeroDef);
    public static string NameOf(CharacterDef hero) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(hero.Title["THE ".Length..].ToLowerInvariant());

    /// <summary>The run that is being played, as it stands now.</summary>
    public static RunRecord OfCurrent(GameManager gm, PlayerController hero, bool victory, int floor)
    {
        var s = hero.Stats;
        var r = new RunRecord
        {
            Hero = CharacterCatalog.Get(gm.SelectedClass).Id, Difficulty = gm.SelectedDifficulty.ToString(),
            Kind = KindOf(gm.ActiveTrial?.Id, gm.IsDailyRun, gm.IsSeededRun),
            Seed = RunRng.Seed.ToString(), ContentVersion = gm.RunContentVersion, Victory = victory, Floor = floor, Rooms = gm.RoomsCleared,
            Kills = s.EnemiesKilled, Seconds = gm.RunElapsedSeconds, GivenUp = gm.Ending == RunEnding.Left,
            KilledBy = gm.Ending != RunEnding.Fell ? "" : hero.LastHurtBy?.Name ?? HurtCause.Unknown.Name,
            MaxHealth = s.MaxHealth, Health = s.CurrentHealth,
            Relics = s.CollectedItems.ConvertAll(i => i.Id), Synergies = s.ActiveSynergies.ToList(), Attack = OneAttack(hero.Hero, s.Block),
            Burdens = new(gm.RunBurdens), Path = gm.RunPath
        };
        r.Take(s.Tally);
        return r;
    }

    /// <summary>A saved run that gives way to a new one. It can be won.</summary>
    public static RunRecord GivenUpRun(SavedRunData d)
    {
        var r = new RunRecord
        {
            GivenUp = true, Victory = d.IsWon,
            Hero = Enum.TryParse<PlayerClass>(d.PlayerClass, out var c) ? CharacterCatalog.Get(c).Id : CharacterCatalog.All[0].Id,
            Difficulty = d.Difficulty, Kind = KindOf(d.TrialId, d.Mode == "daily", d.Mode == "seeded"),
            Seed = d.Seed.ToString(), ContentVersion = d.ContentVersion, Floor = d.CurrentFloor, Rooms = d.RoomsCleared,
            Kills = d.EnemiesKilled, Seconds = d.DurationSeconds, MaxHealth = d.MaxHealth, Health = d.CurrentHealth,
            Relics = d.RelicKeys().ConvertAll(k => ItemData.Find(k)?.Id ?? k), Synergies = d.SynergyIds, Burdens = BurdenCatalog.Known(d.Burdens), Path = d.Path ?? ""
        };
        r.Take(d.Tally ?? new RunTally { Partial = true });
        return r;
    }

    private void Take(RunTally t)
    {
        (StartHealth, HealthLost, HealthWon, RallyWon, LowestHealth, LowestFloor) = (t.Start, t.Lost, t.Won, t.Rally, t.Lowest, t.LowestFloor);
        (Partial, Dealt, WardsBroken, CoinsPaid) = (t.Partial, t.Dealt, t.WardsBroken, t.CoinsPaid);
    }

    /// <summary>"standard", "daily", "trial:id" or "seeded" (a seed chosen at the start).</summary>
    private static string KindOf(string trial, bool daily, bool seeded) =>
        !string.IsNullOrEmpty(trial) ? $"trial:{trial}" : daily ? "daily" : seeded ? "seeded" : "standard";

    // ── What the pages say ──

    /// <summary>The first set completed, else the first pair, and the hero: "Ashbound · Wanderer".</summary>
    public string BuildName()
    {
        var done = (Synergies ?? FromRelics()).ConvertAll(SynergyData.FindById);
        done.RemoveAll(s => s == null);
        var first = done.Find(s => s.IsTransformation) ?? done.FirstOrDefault();
        return first == null ? HeroName : $"{first.Name} · {HeroName}";
    }

    /// <summary>Older runs don't say what was completed: worked out relic by relic, without what needs an active item or a trinket.</summary>
    private List<string> FromRelics()
    {
        var owned = new HashSet<string>();
        var done = new List<string>();
        foreach (string id in Relics)
        {
            owned.Add(id);
            foreach (var s in SynergyData.Catalog)
                if (!done.Contains(s.Id) && s.OwnedCount(owned) >= s.Required) done.Add(s.Id);
        }
        return done;
    }

    public string Result() => Victory ? WonHow() : GivenUp ? $"Given up on floor {Floor}" : $"Floor {Floor}, {KilledBy}";

    /// <summary>The same with who ended a run that was won before; the Chronicle's line has no room for it.</summary>
    public string FullResult() => Victory && KilledBy != "" ? $"{Result()}, {KilledBy}" : Result();

    private string WonHow() => GivenUp ? $"Won, left on floor {Floor}" : KilledBy != "" ? $"Won, fell on floor {Floor}" : "Won";

    public static string Time(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:D2}";

    /// <summary>"half a heart", "2½ hearts".</summary>
    public static string Hearts(int half) => half switch
    {
        0 => "no heart", 1 => "half a heart", 2 => "one heart", _ => half % 2 == 0 ? $"{half / 2} hearts" : $"{half / 2}½ hearts"
    };

    /// <summary>How the run went for the hero's life, one line each. Empty when it isn't known.</summary>
    public List<string> HealthLines()
    {
        var lines = new List<string>();
        var c = HeroDef.Class;
        if (c is PlayerClass.VowKeeper or PlayerClass.TitheWarden)
        {
            if (Dealt != null) lines.Add(c == PlayerClass.VowKeeper ? $"Wards broken: {WardsBroken}" : $"Coins paid for hits: {CoinsPaid}");
            return lines;
        }
        if (Partial) return lines;
        if (LowestFloor == 0) { lines.Add("Not one heart lost"); return lines; }
        lines.Add($"Lost {Hearts(HealthLost)}");
        lines.Add($"Won back by striking: {Hearts(RallyWon)}");
        lines.Add($"Won back otherwise: {Hearts(HealthWon - RallyWon)}");
        if (LowestHealth > 0) lines.Add($"Lowest: {Hearts(LowestHealth)}, floor {LowestFloor}");
        return lines;
    }

    /// <summary>The biggest sources of damage with their share (0 to 1), at most three. Empty when it isn't known.</summary>
    public List<(DamageSource Source, float Share)> Biggest()
    {
        var all = new List<(DamageSource Source, float Share)>();
        float sum = Dealt?.Sum() ?? 0f;
        if (sum <= 0f) return all;
        for (int i = 0; i < Dealt.Length; i++) if (Dealt[i] > 0f) all.Add(((DamageSource)i, Dealt[i] / sum));
        return all.OrderByDescending(a => a.Share).Take(3).ToList();
    }

    public string NameOf(DamageSource source) => source switch
    {
        DamageSource.Attack => "Your attacks",
        DamageSource.Power => HeroDef.DualForm ? "Your powers" : HeroDef.Element?.PowerName ?? "Your power",
        DamageSource.Relics => "Relics and items",
        DamageSource.Ailments => "Ailments",
        _ => "Bombs, shots thrown back"
    };

    // ── One attack, bare and with everything that lasts ──

    private static string OneAttack(CharacterDef hero, StatBlock b)
    {
        if (hero == null) return "";
        if (hero.DualForm)
        {
            var soul = CharacterCatalog.Get(PlayerClass.Wanderer);
            var body = CharacterCatalog.Get(PlayerClass.Bladesmith);
            return Line("Soul", b, soul.Damage * CharacterCatalog.SoulShare, soul.FireRate, false) + "\n"
                 + Line("Blade", b, body.Damage * CharacterCatalog.BodyShare, body.FireRate, true)
                 + (HeroPaths.Has(HeroPaths.LeftBehind) ? $"\nLeft behind: {LeftBehind.Strikes} x {LeftBehind.Share:P0} of its form" : "");
        }
        float damage = b.GetBase(Stat.Damage), delay = b.GetBase(Stat.FireDelay);
        if (HeroPaths.Has(HeroPaths.Anvil))
            return Line("Tap", b, damage * PlayerController.AnvilTap, delay, true) + "\nHeld cut "
                 + Change(Whole(damage * PlayerController.AnvilCut, Shots(b, false), true), Whole(b.Lasting(Stat.Damage, damage) * PlayerController.AnvilCut, Shots(b, true), true));
        if (HeroPaths.Has(HeroPaths.HangingStars)) return Line("Out and back, each", b, damage * HangingStars.Share, delay, false);
        if (hero.Attack != AttackStyle.Charge) return Line("One attack", b, damage, delay, hero.Attack == AttackStyle.Blade);
        return Line("Ember", b, damage, delay, false) + "\nFull fireball "
             + Change(Whole(damage * PlayerController.FireballDamage, Shots(b, false), true), Whole(b.Lasting(Stat.Damage, damage) * PlayerController.FireballDamage, Shots(b, true), true));
    }

    private static string Line(string name, StatBlock b, float damage, float delay, bool blade) =>
        $"{name} {Change(Whole(damage, Shots(b, false), blade), Whole(b.Lasting(Stat.Damage, damage), Shots(b, true), blade))}"
        + $" · every {Change(Delay(delay), Delay(b.Lasting(Stat.FireDelay, delay)))}";

    private static int Shots(StatBlock b, bool now) =>
        Math.Max(1, (int)MathF.Round(now ? b.Lasting(Stat.Multishot, b.GetBase(Stat.Multishot)) : b.GetBase(Stat.Multishot)));

    private static string Whole(float damage, int shots, bool blade) =>
        blade ? Number(damage * ShotShare.Blade(shots)) : (shots > 1 ? $"{shots} x " : "") + Number(damage * ShotShare.Tear(shots));

    private static string Number(float v) => v.ToString("0.#", CultureInfo.InvariantCulture);
    private static string Delay(float v) => v.ToString("0.00", CultureInfo.InvariantCulture) + " s";
    private static string Change(string before, string after) => before == after ? before : $"{before} > {after}";
}
