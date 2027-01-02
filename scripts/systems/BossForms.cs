using Godot;

namespace Veilbound.Systems;

/// <summary>
/// Which boss comes with another face. In each group of three floors exactly one of the first two does; the third never. The seed deals it, so
/// nothing is saved. Its boss stays the same one for achievements, records and random streams of the known fight.
/// </summary>
public static class BossForms
{
    public const int SinceVersion = 5;
    /// <summary>The Goliath whose fire is out (first floor of a group) and the Weaver who sheds her skin (second floor).</summary>
    public const string Quenched = "quenched", Moulted = "moulted";

    /// <summary>Other faces belong to this run: not to one from an older dungeon, a Trial or a showcase, like the strange rooms.</summary>
    public static bool Open => GuestRooms.Open && GameManager.Instance.RunContentVersion >= SinceVersion;

    /// <summary>The form of a floor's boss, "" for the known one. Floors 4 to 6 turn floors 1 to 3 around; from 7 on every group is dealt anew.</summary>
    public static string On(ulong seed, int floor)
    {
        int three = (floor - 1) / 3, slot = (floor - 1) % 3;
        if (slot == 2) return "";
        bool weaver = three == 1 ? !Dealt(seed, 0) : Dealt(seed, three);
        return weaver == (slot == 1) ? weaver ? Moulted : Quenched : "";
    }

    private static bool Dealt(ulong seed, int three)
    {
        using var rng = new RandomNumberGenerator { Seed = RunRng.Fnv1a(seed, $"faces {three}") };
        return (rng.Randi() & 1) == 1;
    }

    /// <summary>The form of this floor's boss in the run being played, or the one chosen in the menu for a single fight.</summary>
    public static string Here(int floor) => BossDuels.Active is { } duel ? duel.Form : Open ? On(RunRng.Seed, floor) : "";
}
