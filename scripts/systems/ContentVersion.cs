namespace Veilbound.Systems;

/// <summary>
/// The number of the dungeon's content. The same seed gives the same run only within one number, so it goes up whenever rooms, foes,
/// item pools or drops are dealt differently (tests/game/test_content_version.gd fails until it does).
/// 1: until December 2026, five layouts and random foes. 2: 18 layouts and 18 groups of foes. 3: fewer hearts, the Grave Guard, one relic of two. 4: guest rooms and the dark way down. 5: one of the first two bosses has another face.
/// </summary>
public static class ContentVersion
{
    public const int Current = 5;
}
