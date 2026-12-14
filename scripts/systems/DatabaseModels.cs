using System.Collections.Generic;

namespace Veilbound.Systems;

public enum CloudSyncMode
{
    LocalOnly,
    Connecting,
    CloudOnline,
    OfflineFallback
}

/// <summary>
/// Represents a registered player account stored in the Users SQLite table (and synced with Cloudflare D1).
/// </summary>
public sealed class UserAccount
{
    public int Id { get; init; }
    public int? CloudId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int BestScore { get; set; }
    public int BestFloor { get; set; } = 1;
    public int TotalRuns { get; set; }
    public int TotalKills { get; set; }
    public string CreatedAt { get; init; } = string.Empty;
    public string LastLoginAt { get; set; } = string.Empty;
}

/// <summary>
/// Result of authentication or account update operations, carrying structured feedback for UI validation.
/// </summary>
public readonly record struct AuthResult(bool Success, string Message, UserAccount User = null)
{
    public static AuthResult Ok(UserAccount user, string message = "") => new(true, message, user);
    public static AuthResult Fail(string message) => new(false, message, null);
}

/// <summary>
/// Joined leaderboard entry returned from RunScores INNER JOIN Users (local SQLite or Cloud D1).
/// </summary>
public sealed class RunScoreEntry
{
    public int Id { get; init; }
    public int UserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public int Score { get; init; }
    public int FloorReached { get; init; }
    public int RoomsCleared { get; init; }
    public int EnemiesKilled { get; init; }
    public int ItemsCollected { get; init; }
    public string HeroClass { get; init; } = "Wanderer";
    public string Difficulty { get; init; } = "Normal";
    public bool Victory { get; init; }
    public double DurationSeconds { get; init; }
    public string PlayedAt { get; init; } = string.Empty;
}

/// <summary>
/// Result of fetching leaderboard rows in Hybrid mode.
/// </summary>
public readonly record struct LeaderboardFetchResult(
    List<RunScoreEntry> Entries,
    int TotalUsers,
    int TotalRuns,
    bool FromCloud
);

/// <summary>
/// Summary returned after scoring and persisting a finished roguelite run.
/// </summary>
public readonly record struct RunRecordOutcome(
    int Score,
    bool SavedToDatabase,
    bool IsNewPersonalBest,
    int GlobalRank,
    string StatusMessage
);
