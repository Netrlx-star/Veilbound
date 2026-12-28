using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>A rule the player adds to a run.</summary>
public sealed record BurdenDef(string Id, string Name, string Icon, string Rule);

/// <summary>
/// The burdens. None raises a foe's health, none changes which rooms, foes and relics a seed gives. Open with Hard, chosen in the menu,
/// never in a Daily Rite, a Trial or a showcase, never ranked. Ids are permanent: saves and the Chronicle use them.
/// </summary>
public static class BurdenCatalog
{
    public const string HeavyBlows = "heavy_blows", ThinBlood = "thin_blood", LeanAltar = "lean_altar";

    public static readonly IReadOnlyList<BurdenDef> All = new[]
    {
        new BurdenDef(HeavyBlows, "Heavy Blows", "🔨", "Rushes, leaps, spades and orbs cost a whole heart (6 coins for the Tithe Warden). Chargers can rush twice from floor 1."),
        new BurdenDef(ThinBlood, "Thin Blood", "🩸", "Ordinary foes drop no hearts, and striking back takes one hit more for half a heart."),
        new BurdenDef(LeanAltar, "Lean Altar", "🕯", "Bosses and secret rooms give no relic. A boss pays more coins instead.")
    };

    /// <summary>More coins from a boss under Lean Altar, before the hero's own share is worked out.</summary>
    public const int LeanBossPurse = 5;

    public static BurdenDef Find(string id) => All.FirstOrDefault(b => b.Id == id);

    /// <summary>The icons of these burdens side by side, "" for none.</summary>
    public static string Icons(IEnumerable<string> ids) => string.Concat(Known(ids).Select(id => Find(id).Icon));
    /// <summary>Icons and names, "" for none.</summary>
    public static string Names(IEnumerable<string> ids, string between = " · ") => string.Join(between, Known(ids).Select(id => $"{Find(id).Icon} {Find(id).Name}"));

    /// <summary>The run being played has it.</summary>
    public static bool Has(string id) => GameManager.Instance?.RunBurdens.Contains(id) == true;

    /// <summary>Hard and Nightmare have the whole hearts already.</summary>
    public static bool Fits(string id, DifficultyMode mode) => id != HeavyBlows || mode == DifficultyMode.Normal;

    /// <summary>Those of <paramref name="ids"/> that exist, in the order of the catalog.</summary>
    public static List<string> Known(IEnumerable<string> ids) => All.Select(b => b.Id).Where(id => ids?.Contains(id) == true).ToList();
}
