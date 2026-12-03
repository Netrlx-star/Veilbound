namespace Veilbound.Systems;

/// <summary>
/// Represents a registered player account stored in the Users SQLite table.
/// </summary>
public sealed class UserAccount
{
    public int Id { get; init; }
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
/// Joined leaderboard entry returned from RunScores INNER JOIN Users.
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
/// Summary returned after scoring and persisting a finished roguelite run.
/// </summary>
public readonly record struct RunRecordOutcome(
    int Score,
    bool SavedToDatabase,
    bool IsNewPersonalBest,
    int GlobalRank,
    string StatusMessage
);
