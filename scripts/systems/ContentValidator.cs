using Godot;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Veilbound.Systems;

/// <summary>
/// Checks the game's content tables for mistakes that would otherwise only show up as silent
/// bugs mid-run: duplicate or badly formed ids, synergies pointing at items that don't exist,
/// heroes missing from the catalog or from the leaderboard server's list.
/// Runs at startup in debug builds (errors go to the Godot console) and from the test scripts.
/// </summary>
public static class ContentValidator
{
    private static readonly Regex IdPattern = new("^[a-z0-9]+(_[a-z0-9]+)*$");
    private const string ServerHeroesPath = "res://backend/src/heroes.js";

    /// <summary>Returns every problem found (empty = all good). Warnings are prefixed "warning:".</summary>
    public static List<string> Validate()
    {
        var problems = new List<string>();
        CheckItems(problems);
        CheckSynergies(problems);
        CheckMeta(problems);
        problems.AddRange(Environments.RoomLayoutCatalog.Audit());
        problems.AddRange(EncounterCatalog.Audit());
        problems.AddRange(Bosses.Spine.BossCatalog.AuditAll()); // boss warnings, gaps and phases (fairness rules)
        CheckHeroes(problems);
        CheckAchievements(problems);
        return problems;
    }

    /// <summary>Validates and reports errors to the console. Returns the number of errors (not warnings).</summary>
    public static int ValidateAndReport()
    {
        int errors = 0;
        foreach (var p in Validate())
        {
            if (p.StartsWith("warning:")) GD.Print($"[ContentValidator] {p}");
            else { errors++; GD.PushError($"[ContentValidator] {p}"); }
        }
        if (errors == 0) GD.Print("[ContentValidator] Content OK.");
        return errors;
    }

    private static void CheckItems(List<string> problems)
    {
        // Passive and active items share one id space (unlocks will say "item:<id>")
        var ids = new HashSet<string>();
        var names = new HashSet<string>();
        void Check(string kind, string id, string name)
        {
            if (string.IsNullOrEmpty(id)) { problems.Add($"{kind} '{name}' has no Id"); return; }
            if (!IdPattern.IsMatch(id)) problems.Add($"{kind} id '{id}' must be snake_case (a-z, 0-9, _)");
            if (!ids.Add(id)) problems.Add($"duplicate item id '{id}'");
            if (string.IsNullOrWhiteSpace(name)) problems.Add($"{kind} '{id}' has no Name");
            else if (!names.Add(name)) problems.Add($"duplicate item name '{name}'");
        }

        foreach (var item in Items.ItemData.ItemCatalog) Check("relic", item.Id, item.Name);
        foreach (var t in Items.TrinketData.Catalog) Check("trinket", t.Id, t.Name);
        foreach (var o in Items.OmenData.Catalog) Check("omen", o.Id, o.Name);
        foreach (var item in Items.ActiveItemData.ActiveItemCatalog)
        {
            Check("active item", item.Id, item.Name);
            if (item.MaxCharges <= 0) problems.Add($"active item '{item.Id}' needs MaxCharges > 0");
            if (item.Type == Items.ActiveItemType.None) problems.Add($"active item '{item.Id}' has Type None");
        }

        // Projectile behaviours must be ones the game knows; every item needs a pool
        foreach (var item in Items.ItemData.ItemCatalog)
        {
            if (item.Behaviours != null)
                foreach (var b in item.Behaviours)
                    if (Array.IndexOf(Player.ProjectileBehaviours.Known, b) < 0)
                        problems.Add($"relic '{item.Id}' grants unknown behaviour '{b}'");
            if (item.Pools == Items.ItemPools.None) problems.Add($"relic '{item.Id}' is in no pool (it can never appear)");
            if (item.Role == Items.ItemRole.None) problems.Add($"relic '{item.Id}' has no role (treasure rooms offer two of one role)");
        }
        foreach (var item in Items.ActiveItemData.ActiveItemCatalog)
        {
            if (item.Pools == Items.ItemPools.None) problems.Add($"active item '{item.Id}' is in no pool (it can never appear)");
            if (item.Role == Items.ItemRole.None) problems.Add($"active item '{item.Id}' has no role (treasure rooms offer two of one role)");
        }

        // The pools' last resort repeats Common stat relics, so at least one must exist
        if (!Items.ItemData.ItemCatalog.Exists(i => i.Filler))
            problems.Add("no filler relic: the item pool has nothing to repeat when it runs dry");

        foreach (var item in Items.ItemData.ItemCatalog)
            if (Items.ItemIcons.Get(item.Name) == null) problems.Add($"warning: relic '{item.Id}' has no icon (orb fallback)");
        foreach (var item in Items.ActiveItemData.ActiveItemCatalog)
            if (Items.ItemIcons.Get(item.Name) == null) problems.Add($"warning: active item '{item.Id}' has no icon (orb fallback)");
    }

    /// <summary>Vestments, Trials and skins: ids unique, items real, every vestment's hero real.</summary>
    private static void CheckMeta(List<string> problems)
    {
        bool Known(string id) => Items.ItemData.FindById(id) != null || Items.ActiveItemData.FindById(id) != null
                                 || Items.TrinketData.FindById(id) != null || Items.OmenData.FindById(id) != null;
        var ids = new HashSet<string>();
        foreach (var v in MetaCatalog.Vestments)
        {
            if (!ids.Add("vest:" + v.Id)) problems.Add($"duplicate vestment id '{v.Id}'");
            if (!System.Linq.Enumerable.Any(CharacterCatalog.All, h => h.Id == v.HeroId)) problems.Add($"vestment '{v.Id}' names unknown hero '{v.HeroId}'");
            if (v.Cost <= 0) problems.Add($"vestment '{v.Id}' needs a cost");
            foreach (var id in v.StartItems) if (!Known(id)) problems.Add($"vestment '{v.Id}' gives unknown item '{id}'");
        }
        foreach (var tr in MetaCatalog.Trials)
        {
            if (!ids.Add("trial:" + tr.Id)) problems.Add($"duplicate trial id '{tr.Id}'");
            foreach (var id in tr.StartItems) if (!Known(id)) problems.Add($"trial '{tr.Id}' gives unknown item '{id}'");
        }
        foreach (var s in MetaCatalog.Skins)
            if (!ids.Add("skin:" + s.Id)) problems.Add($"duplicate skin id '{s.Id}'");
    }

    private static void CheckSynergies(List<string> problems)
    {
        var ids = new HashSet<string>();
        foreach (var syn in Items.SynergyData.Catalog)
        {
            if (string.IsNullOrEmpty(syn.Id) || !IdPattern.IsMatch(syn.Id)) problems.Add($"synergy '{syn.Name}' needs a snake_case Id");
            else if (!ids.Add(syn.Id)) problems.Add($"duplicate synergy id '{syn.Id}'");
            if (syn.Members == null || syn.Members.Length < 2) { problems.Add($"synergy '{syn.Id}' needs at least 2 members"); continue; }
            var seen = new HashSet<string>();
            foreach (var m in syn.Members)
            {
                if (Items.ItemData.FindById(m) == null && Items.ActiveItemData.FindById(m) == null && Items.TrinketData.FindById(m) == null)
                    problems.Add($"synergy '{syn.Id}' refers to unknown item id '{m}'");
                if (!seen.Add(m)) problems.Add($"synergy '{syn.Id}' lists '{m}' twice");
            }
            if (syn.Threshold < 0 || syn.Threshold > syn.Members.Length) problems.Add($"synergy '{syn.Id}' has an impossible threshold");
        }
    }

    private static void CheckAchievements(List<string> problems)
    {
        var ids = new HashSet<string>();
        foreach (var a in AchievementCatalog.All)
        {
            if (string.IsNullOrEmpty(a.Id) || !IdPattern.IsMatch(a.Id)) problems.Add($"achievement '{a.Name}' needs a snake_case Id");
            else if (!ids.Add(a.Id)) problems.Add($"duplicate achievement id '{a.Id}'");
            if (string.IsNullOrEmpty(a.CounterKey) || a.Target < 1) problems.Add($"achievement '{a.Id}' needs a counter and a target >= 1");
            foreach (var r in a.Rewards)
            {
                int c = r.IndexOf(':');
                string kind = c > 0 ? r[..c] : "", id = c > 0 ? r[(c + 1)..] : "";
                bool ok = kind switch
                {
                    "item" => Items.ItemData.FindById(id) != null || Items.ActiveItemData.FindById(id) != null
                              || Items.TrinketData.FindById(id) != null || Items.OmenData.FindById(id) != null,
                    "char" => CharacterCatalog.All is var heroes && System.Linq.Enumerable.Any(heroes, h => h.Id == id),
                    "mode" => id is "hard" or "nightmare" or "trials",
                    "title" => System.Array.IndexOf(AchievementCatalog.TitlesBestFirst, id) >= 0,
                    _ => false
                };
                if (!ok) problems.Add($"achievement '{a.Id}' rewards unknown '{r}'");
            }
        }
        // Every hero except the starters must be unlockable, or it could never be played
        foreach (var h in CharacterCatalog.All)
            if (h.Class != PlayerClass.Wanderer && h.Class != PlayerClass.Bladesmith && AchievementCatalog.GrantingAchievement("char:" + h.Id) == null)
                problems.Add($"warning: hero '{h.Id}' is not unlocked by any achievement (it is always available)");
    }

    /// <summary>The figure must be in the art manifest with every animation the hero plays (the files may be missing).</summary>
    private static void CheckHeroArt(List<string> problems, string actorId, string attackAnimation)
    {
        var def = ArtLibrary.GetActor(actorId);
        if (def == null) { problems.Add($"figure '{actorId}' is not in the art manifest"); return; }
        foreach (var name in new[] { "idle", "run", "hurt", "death", attackAnimation })
            if (!def.Animations.ContainsKey(name)) problems.Add($"figure '{actorId}' has no '{name}' animation");
    }

    private static void CheckHeroes(List<string> problems)
    {
        var ids = new HashSet<string>();
        var actors = new HashSet<string>();
        var elements = new HashSet<string>();
        foreach (var e in ElementCatalog.All)
        {
            if (string.IsNullOrEmpty(e.PowerName) || string.IsNullOrEmpty(e.PowerText)) problems.Add($"element '{e.Id}' does not say what its power does");
            if (e.PowerSfx == null) problems.Add($"element '{e.Id}' has no sound for its power");
            // Red, pink, gold and violet mean danger, parry and pop; orange belongs to fire alone
            float hue = e.Color.H * 360f;
            if (e.Color.S > 0.25f && (hue < 70f || hue > 245f) && e.Shape != ElementShape.Flame)
                problems.Add($"element '{e.Id}' uses a colour that means something else in a fight (hue {hue:0})");
        }
        foreach (PlayerClass cls in Enum.GetValues(typeof(PlayerClass)))
        {
            int count = 0;
            foreach (var c in CharacterCatalog.All) if (c.Class == cls) count++;
            if (count != 1) problems.Add($"hero {cls} has {count} CharacterCatalog entries (needs exactly 1)");
        }
        foreach (var c in CharacterCatalog.All)
        {
            if (string.IsNullOrEmpty(c.Id) || !IdPattern.IsMatch(c.Id)) problems.Add($"hero {c.Class} needs a snake_case Id");
            else if (!ids.Add(c.Id)) problems.Add($"duplicate hero id '{c.Id}'");
            if (string.IsNullOrEmpty(c.ActorId)) problems.Add($"hero '{c.Id}' has no ActorId");
            else if (!actors.Add(c.ActorId)) problems.Add($"hero '{c.Id}' shares the figure '{c.ActorId}' with another hero");
            if (c.DualForm && string.IsNullOrEmpty(c.BodyActorId)) problems.Add($"hero '{c.Id}' has no BodyActorId");
            CheckHeroArt(problems, c.ActorId, c.Attack == AttackStyle.Blade ? "attack" : "cast");
            if (c.RandomKit) CheckHeroArt(problems, c.ActorId, "attack");
            if (c.BodyActorId != null) CheckHeroArt(problems, c.BodyActorId, "attack");
            if (!string.IsNullOrEmpty(c.StartingActiveId) && Items.ActiveItemData.FindById(c.StartingActiveId) == null)
                problems.Add($"hero '{c.Id}' starts with unknown active '{c.StartingActiveId}'");
            if (string.IsNullOrEmpty(c.Title)) problems.Add($"hero '{c.Id}' has no Title");
            foreach (var id in c.BodyElementId == null ? new[] { c.ElementId } : new[] { c.ElementId, c.BodyElementId })
            {
                if (id == null || ElementCatalog.Get(id) == null) problems.Add($"hero '{c.Id}' has unknown element '{id}'");
                else if (!elements.Add(id)) problems.Add($"hero '{c.Id}' shares the element '{id}' with another hero");
            }
            if (c.MaxHealth <= 0 || c.Damage <= 0 || c.FireRate <= 0 || c.MoveSpeed <= 0)
                problems.Add($"hero '{c.Id}' has a non-positive base stat");
        }

        // The leaderboard server must accept every hero, or that hero's runs can't be ranked.
        // (The backend folder only exists in the project, not in exported builds.)
        if (!FileAccess.FileExists(ServerHeroesPath)) return;
        string js = FileAccess.GetFileAsString(ServerHeroesPath);
        var listed = new HashSet<string>();
        foreach (Match m in Regex.Matches(js, "\"([A-Za-z]+)\"")) listed.Add(m.Groups[1].Value);
        foreach (var c in CharacterCatalog.All)
            if (!listed.Contains(c.SaveKey))
                problems.Add($"hero '{c.SaveKey}' is missing from backend/src/heroes.js (redeploy the Worker after adding it)");
        // The Daily Rite's hero of the day rotates through this list on the server and the catalog in
        // the game: the order must match
        var order = new List<string>();
        foreach (Match m in Regex.Matches(js, "\"([A-Za-z]+)\"")) order.Add(m.Groups[1].Value);
        for (int i = 0; i < CharacterCatalog.All.Count && i < order.Count; i++)
            if (order[i] != CharacterCatalog.All[i].SaveKey)
            {
                problems.Add("backend/src/heroes.js must list the heroes in CharacterCatalog order (Daily Rite rotation)");
                break;
            }
    }
}
