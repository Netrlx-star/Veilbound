using System.Collections.Generic;

namespace Veilbound.Systems;

public enum AchievementKind { Progress, Mastery, Challenge, Discovery, Cumulative, Quirky }

/// <summary>
/// One achievement: reach <see cref="Target"/> on a lifetime counter (ProgressionManager keeps the
/// counters from game events). Rewards are unlock ids: "item:&lt;id&gt;", "char:&lt;heroId&gt;",
/// "mode:hard", "mode:nightmare", "title:&lt;id&gt;". Anything named in a reward is locked on a fresh save.
/// </summary>
public sealed class AchievementDef
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Description { get; init; }
    public AchievementKind Kind { get; init; }
    public string CounterKey { get; init; }
    public long Target { get; init; } = 1;
    public string[] Rewards { get; init; } = System.Array.Empty<string>();
    /// <summary>Show a progress bar (counters that take several runs).</summary>
    public bool ShowsProgress => Target > 1;
}

public static class AchievementCatalog
{
    public static readonly IReadOnlyList<AchievementDef> All = new List<AchievementDef>
    {
        // ── First runs (reachable in the first 2-3 runs, even on losses) ──
        new() { Id = "first_descent", Name = "First Descent", Description = "Reach floor 2", Kind = AchievementKind.Progress,
                CounterKey = "max_floor", Target = 2, Rewards = new[] { "item:candle_ward" } },
        new() { Id = "death_is_a_door", Name = "Death Is a Door", Description = "Fall for the first time", Kind = AchievementKind.Quirky,
                CounterKey = "deaths", Target = 1, Rewards = new[] { "item:last_vigil" } },
        new() { Id = "hidden_door", Name = "Hidden Door", Description = "Find a secret room", Kind = AchievementKind.Discovery,
                CounterKey = "secrets_found", Target = 1, Rewards = new[] { "item:lantern_wisp" } },
        new() { Id = "first_rite", Name = "First Rite of Union", Description = "Activate any synergy", Kind = AchievementKind.Discovery,
                CounterKey = "synergies_distinct", Target = 1, Rewards = new[] { "item:stormglass_vial" } },
        new() { Id = "crypt_breaker", Name = "Crypt Breaker", Description = "Defeat the floor 1 boss", Kind = AchievementKind.Progress,
                CounterKey = "boss_floor1", Target = 1, Rewards = new[] { "item:orbiting_skull" } },

        // ── Heroes (each unlock teaches the hero's mechanic) ──
        new() { Id = "gatherer", Name = "Gatherer", Description = "Pick up 15 different relics", Kind = AchievementKind.Cumulative,
                CounterKey = "relics_distinct", Target = 15, Rewards = new[] { "char:mummer" } },
        new() { Id = "kindling", Name = "Kindling", Description = "Kill 20 burning enemies", Kind = AchievementKind.Cumulative,
                CounterKey = "burning_kills", Target = 20, Rewards = new[] { "char:pyre_acolyte" } },
        new() { Id = "unscarred", Name = "Unscarred", Description = "Defeat a floor's boss without being hit on that floor", Kind = AchievementKind.Challenge,
                CounterKey = "unscarred_floors", Target = 1, Rewards = new[] { "char:vow_keeper" } },

        // ── Progress ──
        new() { Id = "into_the_sanctum", Name = "Into the Sanctum", Description = "Reach floor 3", Kind = AchievementKind.Progress,
                CounterKey = "max_floor", Target = 3, Rewards = new[] { "item:splinterglass" } },
        new() { Id = "veil_piercer", Name = "Veil Piercer", Description = "Win a run on any difficulty", Kind = AchievementKind.Progress,
                CounterKey = "wins", Target = 1, Rewards = new[] { "mode:hard" } },
        new() { Id = "beyond_the_veil", Name = "Beyond the Veil", Description = "Take the trapdoor and reach floor 4", Kind = AchievementKind.Progress,
                CounterKey = "max_floor", Target = 4, Rewards = new[] { "item:sermon_bell" } },

        // ── Completion marks (win with each hero) ──
        new() { Id = "wanderer_mark", Name = "Wanderer's Mark", Description = "Win as the Wanderer", Kind = AchievementKind.Mastery,
                CounterKey = "wins_wanderer", Target = 1, Rewards = new[] { "item:hollow_comet" } },
        new() { Id = "bladesmith_mark", Name = "Bladesmith's Mark", Description = "Win as the Bladesmith", Kind = AchievementKind.Mastery,
                CounterKey = "wins_bladesmith", Target = 1, Rewards = new[] { "item:executioners_brand" } },
        new() { Id = "pyre_acolyte_mark", Name = "Pyre Acolyte's Mark", Description = "Win as the Pyre Acolyte", Kind = AchievementKind.Mastery,
                CounterKey = "wins_pyre_acolyte", Target = 1, Rewards = new[] { "item:witchfire_wick" } },
        new() { Id = "vow_keeper_mark", Name = "Vow-Keeper's Mark", Description = "Win as the Vow-Keeper", Kind = AchievementKind.Mastery,
                CounterKey = "wins_vow_keeper", Target = 1, Rewards = new[] { "item:ossuary_drum" } },
        new() { Id = "mummer_mark", Name = "Mummer's Mark", Description = "Win as the Mummer", Kind = AchievementKind.Mastery,
                CounterKey = "wins_mummer", Target = 1, Rewards = new[] { "item:gilded_edge" } },

        // ── Difficulty ladder ──
        new() { Id = "hard_road", Name = "Hard Road", Description = "Win on Hard", Kind = AchievementKind.Mastery,
                CounterKey = "wins_hard", Target = 1, Rewards = new[] { "mode:nightmare" } },
        new() { Id = "nightmares_end", Name = "Nightmare's End", Description = "Win on Nightmare", Kind = AchievementKind.Mastery,
                CounterKey = "wins_nightmare", Target = 1, Rewards = new[] { "title:veilbound" } },

        // ── Challenges and discovery ──
        new() { Id = "swift_rite", Name = "Swift Rite", Description = "Defeat the floor 1 boss within 4 minutes", Kind = AchievementKind.Challenge,
                CounterKey = "swift_floor1", Target = 1, Rewards = new[] { "item:shadowstep_charm" } },
        new() { Id = "deflector", Name = "Deflector", Description = "Deflect 50 enemy shots with sword slashes", Kind = AchievementKind.Cumulative,
                CounterKey = "deflects", Target = 50, Rewards = new[] { "item:bellshatter" } },
        new() { Id = "secret_keeper", Name = "Secret Keeper", Description = "Find 10 secret rooms", Kind = AchievementKind.Cumulative,
                CounterKey = "secrets_found", Target = 10, Rewards = new[] { "item:vampiric_thorn" } },
        new() { Id = "synergist", Name = "Synergist", Description = "Discover 8 different synergies", Kind = AchievementKind.Discovery,
                CounterKey = "synergies_distinct", Target = 8, Rewards = new[] { "item:gargoyle_pup" } },
        new() { Id = "transfigured", Name = "Transfigured", Description = "Complete a set transformation", Kind = AchievementKind.Discovery,
                CounterKey = "transformations", Target = 1, Rewards = new[] { "item:crimson_chalice" } },
        new() { Id = "patron", Name = "Patron of the Broker", Description = "Buy 10 things in shops", Kind = AchievementKind.Cumulative,
                CounterKey = "purchases", Target = 10, Rewards = new[] { "item:tithe_purse" } },
        new() { Id = "shrine_touched", Name = "Shrine-Touched", Description = "Accept a dark bargain", Kind = AchievementKind.Discovery,
                CounterKey = "bargains", Target = 1, Rewards = new[] { "item:blindfold_veil" } },
        new() { Id = "slayer", Name = "Slayer", Description = "Kill 500 enemies", Kind = AchievementKind.Cumulative,
                CounterKey = "kills", Target = 500, Rewards = new[] { "item:bloodlust_sigil" } },
    };

    public static AchievementDef Find(string id)
    {
        foreach (var a in All) if (a.Id == id) return a;
        return null;
    }

    /// <summary>Every unlock id some achievement grants — these start locked.</summary>
    public static HashSet<string> LockedByDefault()
    {
        var set = new HashSet<string>();
        foreach (var a in All) foreach (var r in a.Rewards) set.Add(r);
        return set;
    }

    /// <summary>The achievement that grants an unlock id, or null.</summary>
    public static AchievementDef GrantingAchievement(string unlockId)
    {
        foreach (var a in All) if (System.Array.IndexOf(a.Rewards, unlockId) >= 0) return a;
        return null;
    }

    /// <summary>"Candle Ward", "Pyre Acolyte", "Hard difficulty" — reward text for the UI.</summary>
    public static string RewardName(string unlockId)
    {
        int c = unlockId.IndexOf(':');
        string kind = c > 0 ? unlockId[..c] : "", id = c > 0 ? unlockId[(c + 1)..] : unlockId;
        return kind switch
        {
            "item" => Items.SynergyData.NameOf(id),
            "char" => FindHeroTitle(id),
            "mode" => id == "hard" ? "Hard difficulty" : id == "nightmare" ? "Nightmare difficulty" : id,
            "title" => $"the \"{char.ToUpper(id[0])}{id[1..]}\" title",
            _ => unlockId
        };
    }

    private static string FindHeroTitle(string heroId)
    {
        foreach (var h in CharacterCatalog.All)
            if (h.Id == heroId) return System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(h.Title.ToLowerInvariant());
        return heroId;
    }
}
