using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace Veilbound.Systems;

/// <summary>
/// Global SQLite database manager autoload.
/// Handles normalized Users and RunScores tables, PBKDF2-SHA256 authentication,
/// personal best tracking, run scoring, and filtered leaderboard queries.
/// </summary>
public partial class DatabaseManager : Node
{
    public static DatabaseManager Instance { get; private set; }

    public string DbPath { get; private set; }
    public UserAccount CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;
    public bool HasDismissedAuthPrompt { get; set; } = false;

    [Signal] public delegate void AuthStateChangedEventHandler();
    [Signal] public delegate void LeaderboardUpdatedEventHandler();

    private string _connectionString;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        DbPath = ProjectSettings.GlobalizePath("user://veilbound.db");
        string dir = Path.GetDirectoryName(DbPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DbPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString();

        InitializeSchema();
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var pragma = conn.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();
        return conn;
    }

    private void InitializeSchema()
    {
        try
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
                    PasswordHash TEXT NOT NULL,
                    Salt TEXT NOT NULL,
                    BestScore INTEGER NOT NULL DEFAULT 0,
                    BestFloor INTEGER NOT NULL DEFAULT 1,
                    TotalRuns INTEGER NOT NULL DEFAULT 0,
                    TotalKills INTEGER NOT NULL DEFAULT 0,
                    CreatedAt TEXT NOT NULL,
                    LastLoginAt TEXT NOT NULL
                );

                CREATE TABLE IF NOT EXISTS RunScores (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    UserId INTEGER NOT NULL,
                    Score INTEGER NOT NULL,
                    FloorReached INTEGER NOT NULL,
                    RoomsCleared INTEGER NOT NULL,
                    EnemiesKilled INTEGER NOT NULL,
                    ItemsCollected INTEGER NOT NULL,
                    HeroClass TEXT NOT NULL,
                    Difficulty TEXT NOT NULL,
                    Victory INTEGER NOT NULL DEFAULT 0,
                    DurationSeconds REAL NOT NULL DEFAULT 0,
                    PlayedAt TEXT NOT NULL,
                    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS idx_runscores_score ON RunScores (Score DESC);
                CREATE INDEX IF NOT EXISTS idx_runscores_userid ON RunScores (UserId);
            """;
            cmd.ExecuteNonQuery();
            GD.Print($"[DatabaseManager] SQLite ready at {DbPath}");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Failed to initialize schema: {ex.Message}");
        }
    }

    // ══════════════════════════════════════════════
    //  AUTHENTICATION & ACCOUNT MANAGEMENT
    // ══════════════════════════════════════════════

    public AuthResult RegisterUser(string username, string password, string confirmPassword)
    {
        string trimmed = (username ?? string.Empty).Trim();
        if (!TryValidateUsername(trimmed, out string nameError))
            return AuthResult.Fail(nameError);

        if (string.IsNullOrEmpty(password) || password.Length < 4)
            return AuthResult.Fail("Password must be at least 4 characters long.");

        if (password != confirmPassword)
            return AuthResult.Fail("Passwords do not match.");

        try
        {
            using var conn = OpenConnection();

            if (UsernameExists(conn, trimmed))
                return AuthResult.Fail($"Username '{trimmed}' is already taken.");

            var (hash, salt) = CreatePasswordHash(password);
            string now = DateTime.UtcNow.ToString("o");

            using var insertCmd = conn.CreateCommand();
            insertCmd.CommandText = """
                INSERT INTO Users (Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt)
                VALUES (@Username, @Hash, @Salt, 0, 1, 0, 0, @Now, @Now);
                SELECT last_insert_rowid();
            """;
            insertCmd.Parameters.AddWithValue("@Username", trimmed);
            insertCmd.Parameters.AddWithValue("@Hash", hash);
            insertCmd.Parameters.AddWithValue("@Salt", salt);
            insertCmd.Parameters.AddWithValue("@Now", now);

            long newId = (long)(insertCmd.ExecuteScalar() ?? 0L);
            if (newId <= 0)
                return AuthResult.Fail("Failed to create account in database.");

            CurrentUser = new UserAccount
            {
                Id = (int)newId,
                Username = trimmed,
                BestScore = 0,
                BestFloor = 1,
                TotalRuns = 0,
                TotalKills = 0,
                CreatedAt = now,
                LastLoginAt = now
            };
            HasDismissedAuthPrompt = true;
            EmitSignal(SignalName.AuthStateChanged);

            GD.Print($"[DatabaseManager] Registered user '{trimmed}' (Id={newId})");
            return AuthResult.Ok(CurrentUser, $"Welcome to the Veil, {trimmed}.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Registration error: {ex.Message}");
            return AuthResult.Fail("Database error while registering account.");
        }
    }

    public AuthResult LoginUser(string username, string password)
    {
        string trimmed = (username ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed) || string.IsNullOrEmpty(password))
            return AuthResult.Fail("Please enter both username and password.");

        try
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt
                FROM Users
                WHERE Username = @Username
                LIMIT 1;
            """;
            cmd.Parameters.AddWithValue("@Username", trimmed);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return AuthResult.Fail("Invalid username or password.");

            string storedHash = reader.GetString(2);
            string storedSalt = reader.GetString(3);
            if (!VerifyPassword(password, storedHash, storedSalt))
                return AuthResult.Fail("Invalid username or password.");

            int userId = reader.GetInt32(0);
            string canonicalName = reader.GetString(1);
            int bestScore = reader.GetInt32(4);
            int bestFloor = reader.GetInt32(5);
            int totalRuns = reader.GetInt32(6);
            int totalKills = reader.GetInt32(7);
            string createdAt = reader.GetString(8);
            reader.Close();

            string now = DateTime.UtcNow.ToString("o");
            using var updateLogin = conn.CreateCommand();
            updateLogin.CommandText = "UPDATE Users SET LastLoginAt = @Now WHERE Id = @Id;";
            updateLogin.Parameters.AddWithValue("@Now", now);
            updateLogin.Parameters.AddWithValue("@Id", userId);
            updateLogin.ExecuteNonQuery();

            CurrentUser = new UserAccount
            {
                Id = userId,
                Username = canonicalName,
                BestScore = bestScore,
                BestFloor = bestFloor,
                TotalRuns = totalRuns,
                TotalKills = totalKills,
                CreatedAt = createdAt,
                LastLoginAt = now
            };
            HasDismissedAuthPrompt = true;
            EmitSignal(SignalName.AuthStateChanged);

            GD.Print($"[DatabaseManager] Logged in as '{canonicalName}' (BestScore={bestScore})");
            return AuthResult.Ok(CurrentUser, $"Signed in as {canonicalName}.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Login error: {ex.Message}");
            return AuthResult.Fail("Database error during sign in.");
        }
    }

    public AuthResult UpdateUsername(string newUsername)
    {
        if (CurrentUser == null)
            return AuthResult.Fail("You must be signed in to update your profile.");

        string trimmed = (newUsername ?? string.Empty).Trim();
        if (!TryValidateUsername(trimmed, out string nameError))
            return AuthResult.Fail(nameError);

        if (string.Equals(trimmed, CurrentUser.Username, StringComparison.Ordinal))
            return AuthResult.Fail("New username matches your current username.");

        try
        {
            using var conn = OpenConnection();
            using var dupCmd = conn.CreateCommand();
            dupCmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Username = @Name AND Id != @Id;";
            dupCmd.Parameters.AddWithValue("@Name", trimmed);
            dupCmd.Parameters.AddWithValue("@Id", CurrentUser.Id);
            if ((long)(dupCmd.ExecuteScalar() ?? 0L) > 0)
                return AuthResult.Fail($"Username '{trimmed}' is already taken.");

            using var updateCmd = conn.CreateCommand();
            updateCmd.CommandText = "UPDATE Users SET Username = @Name WHERE Id = @Id;";
            updateCmd.Parameters.AddWithValue("@Name", trimmed);
            updateCmd.Parameters.AddWithValue("@Id", CurrentUser.Id);
            updateCmd.ExecuteNonQuery();

            CurrentUser.Username = trimmed;
            EmitSignal(SignalName.AuthStateChanged);
            EmitSignal(SignalName.LeaderboardUpdated);
            return AuthResult.Ok(CurrentUser, $"Username updated to {trimmed}.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] UpdateUsername error: {ex.Message}");
            return AuthResult.Fail("Failed to update username.");
        }
    }

    public AuthResult ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
    {
        if (CurrentUser == null)
            return AuthResult.Fail("You must be signed in to change your password.");

        if (string.IsNullOrEmpty(currentPassword))
            return AuthResult.Fail("Enter your current password.");

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4)
            return AuthResult.Fail("New password must be at least 4 characters long.");

        if (newPassword != confirmNewPassword)
            return AuthResult.Fail("New passwords do not match.");

        try
        {
            using var conn = OpenConnection();
            using var checkCmd = conn.CreateCommand();
            checkCmd.CommandText = "SELECT PasswordHash, Salt FROM Users WHERE Id = @Id LIMIT 1;";
            checkCmd.Parameters.AddWithValue("@Id", CurrentUser.Id);

            using var reader = checkCmd.ExecuteReader();
            if (!reader.Read())
                return AuthResult.Fail("Account record not found.");

            string storedHash = reader.GetString(0);
            string storedSalt = reader.GetString(1);
            reader.Close();

            if (!VerifyPassword(currentPassword, storedHash, storedSalt))
                return AuthResult.Fail("Current password is incorrect.");

            var (newHash, newSalt) = CreatePasswordHash(newPassword);
            using var updateCmd = conn.CreateCommand();
            updateCmd.CommandText = "UPDATE Users SET PasswordHash = @Hash, Salt = @Salt WHERE Id = @Id;";
            updateCmd.Parameters.AddWithValue("@Hash", newHash);
            updateCmd.Parameters.AddWithValue("@Salt", newSalt);
            updateCmd.Parameters.AddWithValue("@Id", CurrentUser.Id);
            updateCmd.ExecuteNonQuery();

            return AuthResult.Ok(CurrentUser, "Password updated successfully.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] ChangePassword error: {ex.Message}");
            return AuthResult.Fail("Failed to change password.");
        }
    }

    public void LogoutUser()
    {
        CurrentUser = null;
        EmitSignal(SignalName.AuthStateChanged);
    }

    public void ContinueAsGuest()
    {
        CurrentUser = null;
        HasDismissedAuthPrompt = true;
        EmitSignal(SignalName.AuthStateChanged);
    }

    // ══════════════════════════════════════════════
    //  RUN SCORING, HIGH SCORES & LEADERBOARD QUERIES
    // ══════════════════════════════════════════════

    /// <summary>
    /// Computes deterministic score from floor depth, rooms purged, kills, relics, victory bonus & difficulty multiplier.
    /// </summary>
    public static int CalculateRunScore(
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        DifficultyMode difficulty,
        bool victory)
    {
        float basePoints =
            Mathf.Max(1, floorReached) * 500.0f +
            Mathf.Max(0, roomsCleared) * 120.0f +
            Mathf.Max(0, enemiesKilled) * 35.0f +
            Mathf.Max(0, itemsCollected) * 150.0f +
            (victory ? 2000.0f : 0.0f);

        float diffMult = difficulty switch
        {
            DifficultyMode.Hard => 1.35f,
            DifficultyMode.Nightmare => 1.75f,
            _ => 1.00f
        };

        return Mathf.Max(0, Mathf.RoundToInt(basePoints * diffMult));
    }

    public RunRecordOutcome RecordCompletedRun(
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        DifficultyMode difficulty,
        PlayerClass heroClass,
        bool victory,
        double durationSeconds)
    {
        int score = CalculateRunScore(floorReached, roomsCleared, enemiesKilled, itemsCollected, difficulty, victory);

        if (CurrentUser == null)
        {
            return new RunRecordOutcome(
                Score: score,
                SavedToDatabase: false,
                IsNewPersonalBest: false,
                GlobalRank: 0,
                StatusMessage: "Guest run — sign in from the Main Menu to save High Scores."
            );
        }

        try
        {
            using var conn = OpenConnection();
            using var tx = conn.BeginTransaction();

            bool isNewBest = score > CurrentUser.BestScore;
            string playedAt = DateTime.UtcNow.ToString("o");

            using var insertCmd = conn.CreateCommand();
            insertCmd.Transaction = tx;
            insertCmd.CommandText = """
                INSERT INTO RunScores
                    (UserId, Score, FloorReached, RoomsCleared, EnemiesKilled, ItemsCollected, HeroClass, Difficulty, Victory, DurationSeconds, PlayedAt)
                VALUES
                    (@UserId, @Score, @Floor, @Rooms, @Kills, @Items, @Class, @Difficulty, @Victory, @Duration, @PlayedAt);
            """;
            insertCmd.Parameters.AddWithValue("@UserId", CurrentUser.Id);
            insertCmd.Parameters.AddWithValue("@Score", score);
            insertCmd.Parameters.AddWithValue("@Floor", floorReached);
            insertCmd.Parameters.AddWithValue("@Rooms", roomsCleared);
            insertCmd.Parameters.AddWithValue("@Kills", enemiesKilled);
            insertCmd.Parameters.AddWithValue("@Items", itemsCollected);
            insertCmd.Parameters.AddWithValue("@Class", heroClass.ToString());
            insertCmd.Parameters.AddWithValue("@Difficulty", difficulty.ToString());
            insertCmd.Parameters.AddWithValue("@Victory", victory ? 1 : 0);
            insertCmd.Parameters.AddWithValue("@Duration", durationSeconds);
            insertCmd.Parameters.AddWithValue("@PlayedAt", playedAt);
            insertCmd.ExecuteNonQuery();

            using var updateUserCmd = conn.CreateCommand();
            updateUserCmd.Transaction = tx;
            updateUserCmd.CommandText = """
                UPDATE Users
                SET TotalRuns = TotalRuns + 1,
                    TotalKills = TotalKills + @Kills,
                    BestScore = CASE WHEN @Score > BestScore THEN @Score ELSE BestScore END,
                    BestFloor = CASE WHEN @Floor > BestFloor THEN @Floor ELSE BestFloor END
                WHERE Id = @UserId;
            """;
            updateUserCmd.Parameters.AddWithValue("@UserId", CurrentUser.Id);
            updateUserCmd.Parameters.AddWithValue("@Kills", enemiesKilled);
            updateUserCmd.Parameters.AddWithValue("@Score", score);
            updateUserCmd.Parameters.AddWithValue("@Floor", floorReached);
            updateUserCmd.ExecuteNonQuery();

            using var rankCmd = conn.CreateCommand();
            rankCmd.Transaction = tx;
            rankCmd.CommandText = "SELECT COUNT(1) + 1 FROM RunScores WHERE Score > @Score;";
            rankCmd.Parameters.AddWithValue("@Score", score);
            int globalRank = (int)(long)(rankCmd.ExecuteScalar() ?? 1L);

            tx.Commit();

            CurrentUser.TotalRuns += 1;
            CurrentUser.TotalKills += enemiesKilled;
            if (score > CurrentUser.BestScore) CurrentUser.BestScore = score;
            if (floorReached > CurrentUser.BestFloor) CurrentUser.BestFloor = floorReached;

            EmitSignal(SignalName.AuthStateChanged);
            EmitSignal(SignalName.LeaderboardUpdated);

            string status = isNewBest
                ? $"★ NEW PERSONAL BEST FOR {CurrentUser.Username.ToUpper()}! (Rank #{globalRank})"
                : $"Run recorded for {CurrentUser.Username} · Global Rank #{globalRank}";

            return new RunRecordOutcome(score, true, isNewBest, globalRank, status);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] RecordCompletedRun error: {ex.Message}");
            return new RunRecordOutcome(score, false, false, 0, "Could not save run to database.");
        }
    }

    public List<RunScoreEntry> GetLeaderboard(
        string searchUsername = "",
        string difficultyFilter = "All",
        string heroClassFilter = "All",
        string sortBy = "Score",
        bool onlyCurrentUser = false,
        int limit = 50)
    {
        var results = new List<RunScoreEntry>();

        try
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();

            var sql = new StringBuilder("""
                SELECT r.Id, r.UserId, u.Username, r.Score, r.FloorReached, r.RoomsCleared,
                       r.EnemiesKilled, r.ItemsCollected, r.HeroClass, r.Difficulty,
                       r.Victory, r.DurationSeconds, r.PlayedAt
                FROM RunScores r
                INNER JOIN Users u ON u.Id = r.UserId
                WHERE 1 = 1
            """);

            if (!string.IsNullOrWhiteSpace(searchUsername))
            {
                sql.Append(" AND u.Username LIKE @Search");
                cmd.Parameters.AddWithValue("@Search", $"%{searchUsername.Trim()}%");
            }

            if (!string.IsNullOrEmpty(difficultyFilter) && difficultyFilter != "All")
            {
                sql.Append(" AND r.Difficulty = @Difficulty");
                cmd.Parameters.AddWithValue("@Difficulty", difficultyFilter);
            }

            if (!string.IsNullOrEmpty(heroClassFilter) && heroClassFilter != "All")
            {
                sql.Append(" AND r.HeroClass = @HeroClass");
                cmd.Parameters.AddWithValue("@HeroClass", heroClassFilter);
            }

            if (onlyCurrentUser && CurrentUser != null)
            {
                sql.Append(" AND r.UserId = @CurrentUserId");
                cmd.Parameters.AddWithValue("@CurrentUserId", CurrentUser.Id);
            }

            string orderClause = sortBy switch
            {
                "Floor" => " ORDER BY r.FloorReached DESC, r.Score DESC",
                "Kills" => " ORDER BY r.EnemiesKilled DESC, r.Score DESC",
                "Recent" => " ORDER BY r.PlayedAt DESC",
                _ => " ORDER BY r.Score DESC, r.FloorReached DESC"
            };

            sql.Append(orderClause);
            sql.Append(" LIMIT @Limit;");
            cmd.Parameters.AddWithValue("@Limit", Mathf.Clamp(limit, 1, 200));
            cmd.CommandText = sql.ToString();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new RunScoreEntry
                {
                    Id = reader.GetInt32(0),
                    UserId = reader.GetInt32(1),
                    Username = reader.GetString(2),
                    Score = reader.GetInt32(3),
                    FloorReached = reader.GetInt32(4),
                    RoomsCleared = reader.GetInt32(5),
                    EnemiesKilled = reader.GetInt32(6),
                    ItemsCollected = reader.GetInt32(7),
                    HeroClass = reader.GetString(8),
                    Difficulty = reader.GetString(9),
                    Victory = reader.GetInt32(10) == 1,
                    DurationSeconds = reader.GetDouble(11),
                    PlayedAt = reader.GetString(12)
                });
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] GetLeaderboard error: {ex.Message}");
        }

        return results;
    }

    public (int TotalUsers, int TotalRuns) GetDatabaseCounts()
    {
        try
        {
            using var conn = OpenConnection();
            using var userCmd = conn.CreateCommand();
            userCmd.CommandText = "SELECT COUNT(*) FROM Users;";
            int users = (int)(long)(userCmd.ExecuteScalar() ?? 0L);

            using var runCmd = conn.CreateCommand();
            runCmd.CommandText = "SELECT COUNT(*) FROM RunScores;";
            int runs = (int)(long)(runCmd.ExecuteScalar() ?? 0L);

            return (users, runs);
        }
        catch
        {
            return (0, 0);
        }
    }

    // ══════════════════════════════════════════════
    //  SECURITY & VALIDATION HELPERS
    // ══════════════════════════════════════════════

    private static bool TryValidateUsername(string username, out string error)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            error = "Username cannot be empty.";
            return false;
        }
        if (username.Length < 3 || username.Length > 20)
        {
            error = "Username must be between 3 and 20 characters.";
            return false;
        }
        foreach (char c in username)
        {
            if (!char.IsLetterOrDigit(c) && c != '_' && c != '-')
            {
                error = "Username may only use letters, digits, '_' and '-'.";
                return false;
            }
        }
        error = string.Empty;
        return true;
    }

    private static bool UsernameExists(SqliteConnection conn, string username)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Username = @Username;";
        cmd.Parameters.AddWithValue("@Username", username);
        return (long)(cmd.ExecuteScalar() ?? 0L) > 0;
    }

    private static (string HashBase64, string SaltBase64) CreatePasswordHash(string password)
    {
        byte[] salt = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10_000, HashAlgorithmName.SHA256, 32);
        return (Convert.ToBase64String(hash), Convert.ToBase64String(salt));
    }

    private static bool VerifyPassword(string password, string storedHashBase64, string storedSaltBase64)
    {
        try
        {
            byte[] salt = Convert.FromBase64String(storedSaltBase64);
            byte[] expected = Convert.FromBase64String(storedHashBase64);
            byte[] candidate = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10_000, HashAlgorithmName.SHA256, 32);
            return CryptographicOperations.FixedTimeEquals(candidate, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
