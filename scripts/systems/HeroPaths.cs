using System.Collections.Generic;
using System.Linq;

namespace Veilbound.Systems;

/// <summary>Another way to play a hero. <paramref name="Weapon"/> and <paramref name="Special"/> are the lines on the altar in the menu (null: the hero's own).</summary>
public sealed record HeroPath(string Id, string HeroId, string Name, string Icon, string Weapon, string Special, string Rule);

/// <summary>
/// The Paths: one hero, played another way. Chosen in the Reliquary per hero, open after the first win with that hero, never in a Daily Rite,
/// a Trial or a showcase, never ranked. Without one the hero plays exactly as ever. Ids are permanent: saves and the Chronicle use them.
/// </summary>
public static class HeroPaths
{
    public const string Anvil = "anvil", HangingStars = "hanging_stars", LeftBehind = "left_behind";

    public static readonly IReadOnlyList<HeroPath> All = new[]
    {
        new HeroPath(Anvil, "bladesmith", "Anvil", "⚒", "Tap: slash 0.8x · hold: 180° cut 2.25x", "The held cut tears wounds open and parries",
            "Tap: a slash for 0.8x that leaves a Bleed. Hold and let go: a wide cut for 2.25x that bursts a bleeding foe at once. Only the cut returns shots and parries. You walk slower while you hold."),
        new HeroPath(HangingStars, "wanderer", "Hanging Stars", "✶", "Stars that hang in the air, 0.6x each way", "Let go and they all fly back to you",
            "Your shots stop on their way and hang there. Stop attacking and all fly back to you, for 0.6x each way. One that hangs over 2.5 s, or a seventh, makes the oldest go out."),
        new HeroPath(LeftBehind, "sundered", "Left Behind", "⏳", null, "The form you leave strikes 3 times more",
            "The form you leave stays where it was for 3 s and repeats your next 3 attacks at the nearest foe, for 30%. Your dash needs 1.5 s instead of 1.2 s.")
    };

    public static HeroPath Find(string id) => All.FirstOrDefault(p => p.Id == id);
    /// <summary>The Path of this hero, null if there is none.</summary>
    public static HeroPath Of(string heroId) => All.FirstOrDefault(p => p.HeroId == heroId);

    /// <summary>"⚒ Anvil", "" for none.</summary>
    public static string Label(string id) => Find(id) is { } p ? $"{p.Icon} {p.Name}" : "";
    public static readonly Godot.Color Color = new(0.72f, 0.86f, 0.90f);

    /// <summary>The run being played is on it.</summary>
    public static bool Has(string id) => GameManager.Instance?.RunPath == id;
}
