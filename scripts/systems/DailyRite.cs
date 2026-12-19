using System;

namespace Veilbound.Systems;

/// <summary>
/// The Daily Rite: one seeded run per UTC day, the same for every player — same seed, same hero
/// (rotating through the roster), Normal difficulty, every item in the pool (so unlocks don't make
/// the run easier for some players). Scores go to that day's own leaderboard.
/// The server computes the same values (backend/src/daily.js): keep both in step.
/// </summary>
public static class DailyRite
{
    /// <summary>Today's date in UTC, "YYYY-MM-DD".</summary>
    public static string Today => DateTime.UtcNow.ToString("yyyy-MM-dd");

    /// <summary>FNV-1a 64-bit of "veilbound-daily-" + date.</summary>
    public static ulong Seed(string date)
    {
        const ulong offset = 14695981039346656037UL, prime = 1099511628211UL;
        ulong h = offset;
        foreach (char c in "veilbound-daily-" + date) { h ^= c; h *= prime; }
        return h == 0 ? 1 : h;
    }

    /// <summary>The hero of the day: days since 1970-01-01 (UTC) through the roster, in catalog order.</summary>
    public static CharacterDef Hero(string date)
    {
        var day = DateTime.ParseExact(date, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal);
        long days = (long)Math.Floor((day - DateTime.UnixEpoch).TotalDays);
        int n = CharacterCatalog.All.Count;
        return CharacterCatalog.All[(int)(((days % n) + n) % n)];
    }
}
