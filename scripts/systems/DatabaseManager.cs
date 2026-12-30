using Godot;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Veilbound.Systems;

/// <summary>
/// Global Hybrid Database Manager autoload.
/// Combines Cloudflare Worker + D1 (primary cloud sync across machines) with a local
/// Microsoft.Data.Sqlite engine (`veilbound.db`) for automatic offline fallback,
/// credential caching, and queued offline run synchronization.
/// </summary>
public partial class DatabaseManager : Node
{
    public static DatabaseManager Instance { get; private set; }

    public string DbPath { get; private set; }
    public string CloudBaseUrl { get; private set; } = string.Empty;
    public string CloudSessionToken { get; private set; } = string.Empty;
    public CloudSyncMode SyncMode { get; private set; } = CloudSyncMode.LocalOnly;
    public bool IsCloudConfigured => !string.IsNullOrWhiteSpace(CloudBaseUrl);

    public UserAccount CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser != null;
    public bool HasDismissedAuthPrompt { get; set; } = false;

    [Signal] public delegate void AuthStateChangedEventHandler();
    [Signal] public delegate void LeaderboardUpdatedEventHandler();

    private string _connectionString;
    /// <summary>Mode/seed/date of the run being recorded (set by RecordCompletedRunAsync).</summary>
    private (string Mode, string Seed, string DailyDate, int ContentVersion) _pendingRunMode = ("standard", null, null, ContentVersion.Current);
    /// <summary>The mode of a Daily Rite that began before the dungeon last changed: others played other rooms, so it is on no board and never sent.</summary>
    public const string OldDaily = "daily_old";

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
        CloudBaseUrl = ResolveCloudBaseUrl();

        if (Showcase.Requested) SyncMode = CloudSyncMode.OfflineFallback;   // a showcase asks nobody
        else if (IsCloudConfigured)
        {
            SyncMode = CloudSyncMode.Connecting;
            _ = ProbeCloudHealthBackgroundAsync();
        }
        else
        {
            SyncMode = CloudSyncMode.LocalOnly;
        }
    }

    private string ResolveCloudBaseUrl()
    {
        string envUrl = System.Environment.GetEnvironmentVariable("VEILBOUND_API_URL")?.Trim();
        if (IsValidHttpUrl(envUrl)) return envUrl.TrimEnd('/');

        string userCfg = ReadApiUrlFromJson("user://cloud_config.json");
        if (IsValidHttpUrl(userCfg)) return userCfg.TrimEnd('/');

        string resCfg = ReadApiUrlFromJson("res://cloud_config.json");
        if (IsValidHttpUrl(resCfg)) return resCfg.TrimEnd('/');

        if (IsValidHttpUrl(CloudApiClient.DefaultDeployedApiUrl))
            return CloudApiClient.DefaultDeployedApiUrl.TrimEnd('/');

        return string.Empty;
    }

    private static string ReadApiUrlFromJson(string godotPath)
    {
        if (!Godot.FileAccess.FileExists(godotPath)) return string.Empty;
        try
        {
            using var file = Godot.FileAccess.Open(godotPath, Godot.FileAccess.ModeFlags.Read);
            if (file == null) return string.Empty;
            using var doc = JsonDocument.Parse(file.GetAsText());
            if (doc.RootElement.TryGetProperty("apiBaseUrl", out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString()?.Trim() ?? string.Empty;
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Failed reading {godotPath}: {ex.Message}");
        }
        return string.Empty;
    }

    private static bool IsValidHttpUrl(string url) =>
        !string.IsNullOrWhiteSpace(url) &&
        (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
         url.StartsWith("http://", StringComparison.OrdinalIgnoreCase));

    private async Task ProbeCloudHealthBackgroundAsync()
    {
        var res = await CloudApiClient.CheckHealthAsync(CloudBaseUrl).ConfigureAwait(false);
        Callable.From<bool>(ApplyCloudProbeResult).CallDeferred(res.Success);
    }

    private void ApplyCloudProbeResult(bool isHealthy)
    {
        if (!IsCloudConfigured)
        {
            SyncMode = CloudSyncMode.LocalOnly;
        }
        else
        {
            SyncMode = isHealthy ? CloudSyncMode.CloudOnline : CloudSyncMode.OfflineFallback;
        }
        EmitSignal(SignalName.AuthStateChanged);
    }

    /// <summary>An open connection to the game database (for ProgressionStore). Caller disposes it.</summary>
    public SqliteConnection OpenSharedConnection() => OpenConnection();

    /// <summary>Has this local account won a run before (any / Hard or harder)? Used to grandfather
    /// the difficulty ladder for players who won before it existed.</summary>
    public (bool AnyWin, bool HardWin) GetVictoryHistory(int userId)
    {
        try
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*), SUM(CASE WHEN Difficulty IN ('Hard','Nightmare') THEN 1 ELSE 0 END) FROM RunScores WHERE UserId = $u AND Victory = 1;";
            cmd.Parameters.AddWithValue("$u", userId);
            using var r = cmd.ExecuteReader();
            if (r.Read()) return (r.GetInt64(0) > 0, !r.IsDBNull(1) && r.GetInt64(1) > 0);
        }
        catch (Exception ex) { GD.PrintErr($"[DatabaseManager] Victory history failed: {ex.Message}"); }
        return (false, false);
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
                    CloudUserId INTEGER,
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
                    Synced INTEGER NOT NULL DEFAULT 1,
                    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE
                );

                CREATE INDEX IF NOT EXISTS idx_runscores_score ON RunScores (Score DESC);
                CREATE INDEX IF NOT EXISTS idx_runscores_userid ON RunScores (UserId);
            """;
            cmd.ExecuteNonQuery();

            EnsureColumnExists(conn, "Users", "CloudUserId", "INTEGER");
            EnsureColumnExists(conn, "RunScores", "Synced", "INTEGER NOT NULL DEFAULT 1");

            GD.Print($"[DatabaseManager] SQLite ready at {DbPath}");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Failed to initialize schema: {ex.Message}");
        }
    }

    private static void EnsureColumnExists(SqliteConnection conn, string table, string column, string columnSqlDef)
    {
        using var check = conn.CreateCommand();
        check.CommandText = $"PRAGMA table_info({table});";
        using var reader = check.ExecuteReader();
        while (reader.Read())
        {
            if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                return;
        }
        reader.Close();

        using var alter = conn.CreateCommand();
        alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {columnSqlDef};";
        alter.ExecuteNonQuery();
    }

    // ══════════════════════════════════════════════
    //  HYBRID ASYNC AUTH & ACCOUNT MANAGEMENT
    // ══════════════════════════════════════════════

    public async Task<AuthResult> RegisterUserAsync(string username, string password, string confirmPassword)
    {
        string trimmed = (username ?? string.Empty).Trim();
        if (!TryValidateUsername(trimmed, out string nameError))
            return AuthResult.Fail(nameError);
        if (string.IsNullOrEmpty(password) || password.Length < 4)
            return AuthResult.Fail("Password must be at least 4 characters long.");
        if (password != confirmPassword)
            return AuthResult.Fail("Passwords do not match.");

        if (!IsCloudConfigured)
            return RegisterUserLocal(trimmed, password, confirmPassword);

        var cloudRes = await CloudApiClient.RegisterAsync(CloudBaseUrl, trimmed, password, confirmPassword);
        if (cloudRes.Success && cloudRes.Payload?.User != null)
        {
            CloudSessionToken = cloudRes.Payload.Token;
            SyncMode = CloudSyncMode.CloudOnline;
            CurrentUser = UpsertLocalCachedUser(cloudRes.Payload.User, password);
            HasDismissedAuthPrompt = true;
            EmitSignal(SignalName.AuthStateChanged);
            return AuthResult.Ok(CurrentUser, $"☁ Registered on Cloud as {CurrentUser.Username}.");
        }

        if (cloudRes.IsClientError)
        {
            return AuthResult.Fail(cloudRes.ErrorMessage);
        }

        // Cloud unreachable — seamlessly create offline local account
        SyncMode = CloudSyncMode.OfflineFallback;
        var localRes = RegisterUserLocal(trimmed, password, confirmPassword);
        if (localRes.Success)
        {
            return AuthResult.Ok(localRes.User, $"💾 Offline Mode — Account '{trimmed}' saved locally in SQLite.");
        }
        return localRes;
    }

    public async Task<AuthResult> LoginUserAsync(string username, string password)
    {
        string trimmed = (username ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed) || string.IsNullOrEmpty(password))
            return AuthResult.Fail("Please enter both username and password.");

        if (!IsCloudConfigured)
            return LoginUserLocal(trimmed, password);

        var cloudRes = await CloudApiClient.LoginAsync(CloudBaseUrl, trimmed, password);
        if (cloudRes.Success && cloudRes.Payload?.User != null)
        {
            CloudSessionToken = cloudRes.Payload.Token;
            SyncMode = CloudSyncMode.CloudOnline;
            CurrentUser = UpsertLocalCachedUser(cloudRes.Payload.User, password);
            HasDismissedAuthPrompt = true;

            // Flush any offline runs recorded on this machine while disconnected
            await FlushPendingOfflineRunsAsync(CurrentUser.Id);
            EmitSignal(SignalName.AuthStateChanged);
            return AuthResult.Ok(CurrentUser, $"☁ Signed in via Cloud as {CurrentUser.Username}.");
        }

        if (cloudRes.IsClientError)
        {
            return AuthResult.Fail(cloudRes.ErrorMessage);
        }

        // Cloud unreachable — verify against local SQLite cached/offline credentials
        SyncMode = CloudSyncMode.OfflineFallback;
        var localRes = LoginUserLocal(trimmed, password);
        if (localRes.Success)
        {
            return AuthResult.Ok(localRes.User, $"💾 Offline Mode — Signed in from local SQLite cache.");
        }
        return AuthResult.Fail("Cloud unreachable and no matching offline account found on this device.");
    }

    public async Task<AuthResult> UpdateUsernameAsync(string newUsername)
    {
        if (CurrentUser == null)
            return AuthResult.Fail("You must be signed in to update your profile.");

        string trimmed = (newUsername ?? string.Empty).Trim();
        if (!TryValidateUsername(trimmed, out string nameError))
            return AuthResult.Fail(nameError);

        if (IsCloudConfigured && !string.IsNullOrEmpty(CloudSessionToken))
        {
            var cloudRes = await CloudApiClient.UpdateUsernameAsync(CloudBaseUrl, CloudSessionToken, trimmed);
            if (cloudRes.Success && cloudRes.Payload?.User != null)
            {
                SyncMode = CloudSyncMode.CloudOnline;
                UpdateLocalUsernameInternal(CurrentUser.Id, trimmed);
                CurrentUser.Username = trimmed;
                EmitSignal(SignalName.AuthStateChanged);
                EmitSignal(SignalName.LeaderboardUpdated);
                return AuthResult.Ok(CurrentUser, $"☁ Username updated to {trimmed}.");
            }

            if (cloudRes.IsClientError)
                return AuthResult.Fail(cloudRes.ErrorMessage);

            return AuthResult.Fail("Cloud unreachable — reconnect to change a Cloud username.");
        }

        return UpdateUsernameLocal(trimmed);
    }

    public async Task<AuthResult> ChangePasswordAsync(string currentPassword, string newPassword, string confirmNewPassword)
    {
        if (CurrentUser == null)
            return AuthResult.Fail("You must be signed in to change your password.");
        if (string.IsNullOrEmpty(currentPassword))
            return AuthResult.Fail("Enter your current password.");
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 4)
            return AuthResult.Fail("New password must be at least 4 characters long.");
        if (newPassword != confirmNewPassword)
            return AuthResult.Fail("New passwords do not match.");

        if (IsCloudConfigured && !string.IsNullOrEmpty(CloudSessionToken))
        {
            var cloudRes = await CloudApiClient.ChangePasswordAsync(
                CloudBaseUrl, CloudSessionToken, currentPassword, newPassword, confirmNewPassword);
            if (cloudRes.Success)
            {
                SyncMode = CloudSyncMode.CloudOnline;
                UpdateLocalPasswordHashInternal(CurrentUser.Id, newPassword);
                return AuthResult.Ok(CurrentUser, "☁ Password updated in Cloud & local cache.");
            }

            if (cloudRes.IsClientError)
                return AuthResult.Fail(cloudRes.ErrorMessage);

            return AuthResult.Fail("Cloud unreachable — reconnect before changing password.");
        }

        return ChangePasswordLocal(currentPassword, newPassword, confirmNewPassword);
    }

    public async Task LogoutUserAsync()
    {
        if (IsCloudConfigured && !string.IsNullOrEmpty(CloudSessionToken))
        {
            await CloudApiClient.LogoutAsync(CloudBaseUrl, CloudSessionToken);
        }
        LogoutUser();
    }

    public void LogoutUser()
    {
        CurrentUser = null;
        CloudSessionToken = string.Empty;
        EmitSignal(SignalName.AuthStateChanged);
    }

    public void ContinueAsGuest()
    {
        CurrentUser = null;
        CloudSessionToken = string.Empty;
        HasDismissedAuthPrompt = true;
        EmitSignal(SignalName.AuthStateChanged);
    }

    // ══════════════════════════════════════════════
    //  LOCAL SQLITE AUTH IMPLEMENTATION & CACHE
    // ══════════════════════════════════════════════

    public AuthResult RegisterUser(string username, string password, string confirmPassword)
        => RegisterUserLocal(username, password, confirmPassword);

    public AuthResult LoginUser(string username, string password)
        => LoginUserLocal(username, password);

    public AuthResult UpdateUsername(string newUsername)
        => UpdateUsernameLocal(newUsername);

    public AuthResult ChangePassword(string currentPassword, string newPassword, string confirmNewPassword)
        => ChangePasswordLocal(currentPassword, newPassword, confirmNewPassword);

    private AuthResult RegisterUserLocal(string username, string password, string confirmPassword)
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
            CloudSessionToken = string.Empty;
            HasDismissedAuthPrompt = true;
            EmitSignal(SignalName.AuthStateChanged);

            return AuthResult.Ok(CurrentUser, $"Welcome to the Veil, {trimmed}.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Registration error: {ex.Message}");
            return AuthResult.Fail("Database error while registering account.");
        }
    }

    private AuthResult LoginUserLocal(string username, string password)
    {
        string trimmed = (username ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed) || string.IsNullOrEmpty(password))
            return AuthResult.Fail("Please enter both username and password.");

        try
        {
            using var conn = OpenConnection();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, CloudUserId, Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt
                FROM Users
                WHERE Username = @Username
                LIMIT 1;
            """;
            cmd.Parameters.AddWithValue("@Username", trimmed);

            using var reader = cmd.ExecuteReader();
            if (!reader.Read())
                return AuthResult.Fail("Invalid username or password.");

            string storedHash = reader.GetString(3);
            string storedSalt = reader.GetString(4);
            if (!VerifyPassword(password, storedHash, storedSalt))
                return AuthResult.Fail("Invalid username or password.");

            int userId = reader.GetInt32(0);
            int? cloudId = reader.IsDBNull(1) ? null : reader.GetInt32(1);
            string canonicalName = reader.GetString(2);
            int bestScore = reader.GetInt32(5);
            int bestFloor = reader.GetInt32(6);
            int totalRuns = reader.GetInt32(7);
            int totalKills = reader.GetInt32(8);
            string createdAt = reader.GetString(9);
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
                CloudId = cloudId,
                Username = canonicalName,
                BestScore = bestScore,
                BestFloor = bestFloor,
                TotalRuns = totalRuns,
                TotalKills = totalKills,
                CreatedAt = createdAt,
                LastLoginAt = now
            };
            CloudSessionToken = string.Empty;
            HasDismissedAuthPrompt = true;
            EmitSignal(SignalName.AuthStateChanged);

            return AuthResult.Ok(CurrentUser, $"Signed in as {canonicalName}.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Login error: {ex.Message}");
            return AuthResult.Fail("Database error during sign in.");
        }
    }

    private UserAccount UpsertLocalCachedUser(CloudUserDto cloudUser, string rawPassword = null)
    {
        try
        {
            using var conn = OpenConnection();
            int localId = 0;

            using var findByCloud = conn.CreateCommand();
            findByCloud.CommandText = "SELECT Id FROM Users WHERE CloudUserId = @CloudId LIMIT 1;";
            findByCloud.Parameters.AddWithValue("@CloudId", cloudUser.Id);
            object cloudMatch = findByCloud.ExecuteScalar();
            if (cloudMatch != null && cloudMatch != DBNull.Value)
            {
                localId = (int)(long)cloudMatch;
            }
            else
            {
                using var findByName = conn.CreateCommand();
                findByName.CommandText = "SELECT Id FROM Users WHERE Username = @Name LIMIT 1;";
                findByName.Parameters.AddWithValue("@Name", cloudUser.Username);
                object nameMatch = findByName.ExecuteScalar();
                if (nameMatch != null && nameMatch != DBNull.Value)
                {
                    localId = (int)(long)nameMatch;
                }
            }

            if (localId > 0)
            {
                using var updateCmd = conn.CreateCommand();
                if (!string.IsNullOrEmpty(rawPassword))
                {
                    var (hash, salt) = CreatePasswordHash(rawPassword);
                    updateCmd.CommandText = """
                        UPDATE Users
                        SET CloudUserId = @CloudId, Username = @Name, PasswordHash = @Hash, Salt = @Salt,
                            BestScore = CASE WHEN @BestScore > BestScore THEN @BestScore ELSE BestScore END,
                            BestFloor = CASE WHEN @BestFloor > BestFloor THEN @BestFloor ELSE BestFloor END,
                            TotalRuns = MAX(TotalRuns, @TotalRuns),
                            TotalKills = MAX(TotalKills, @TotalKills),
                            LastLoginAt = @LastLogin
                        WHERE Id = @Id;
                    """;
                    updateCmd.Parameters.AddWithValue("@Hash", hash);
                    updateCmd.Parameters.AddWithValue("@Salt", salt);
                }
                else
                {
                    updateCmd.CommandText = """
                        UPDATE Users
                        SET CloudUserId = @CloudId, Username = @Name,
                            BestScore = CASE WHEN @BestScore > BestScore THEN @BestScore ELSE BestScore END,
                            BestFloor = CASE WHEN @BestFloor > BestFloor THEN @BestFloor ELSE BestFloor END,
                            TotalRuns = MAX(TotalRuns, @TotalRuns),
                            TotalKills = MAX(TotalKills, @TotalKills),
                            LastLoginAt = @LastLogin
                        WHERE Id = @Id;
                    """;
                }
                updateCmd.Parameters.AddWithValue("@CloudId", cloudUser.Id);
                updateCmd.Parameters.AddWithValue("@Name", cloudUser.Username);
                updateCmd.Parameters.AddWithValue("@BestScore", cloudUser.BestScore);
                updateCmd.Parameters.AddWithValue("@BestFloor", cloudUser.BestFloor);
                updateCmd.Parameters.AddWithValue("@TotalRuns", cloudUser.TotalRuns);
                updateCmd.Parameters.AddWithValue("@TotalKills", cloudUser.TotalKills);
                updateCmd.Parameters.AddWithValue("@LastLogin", cloudUser.LastLoginAt);
                updateCmd.Parameters.AddWithValue("@Id", localId);
                updateCmd.ExecuteNonQuery();
            }
            else
            {
                var (hash, salt) = CreatePasswordHash(rawPassword ?? Guid.NewGuid().ToString("N"));
                using var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = """
                    INSERT INTO Users (CloudUserId, Username, PasswordHash, Salt, BestScore, BestFloor, TotalRuns, TotalKills, CreatedAt, LastLoginAt)
                    VALUES (@CloudId, @Name, @Hash, @Salt, @BestScore, @BestFloor, @TotalRuns, @TotalKills, @CreatedAt, @LastLogin);
                    SELECT last_insert_rowid();
                """;
                insertCmd.Parameters.AddWithValue("@CloudId", cloudUser.Id);
                insertCmd.Parameters.AddWithValue("@Name", cloudUser.Username);
                insertCmd.Parameters.AddWithValue("@Hash", hash);
                insertCmd.Parameters.AddWithValue("@Salt", salt);
                insertCmd.Parameters.AddWithValue("@BestScore", cloudUser.BestScore);
                insertCmd.Parameters.AddWithValue("@BestFloor", cloudUser.BestFloor);
                insertCmd.Parameters.AddWithValue("@TotalRuns", cloudUser.TotalRuns);
                insertCmd.Parameters.AddWithValue("@TotalKills", cloudUser.TotalKills);
                insertCmd.Parameters.AddWithValue("@CreatedAt", string.IsNullOrEmpty(cloudUser.CreatedAt) ? DateTime.UtcNow.ToString("o") : cloudUser.CreatedAt);
                insertCmd.Parameters.AddWithValue("@LastLogin", string.IsNullOrEmpty(cloudUser.LastLoginAt) ? DateTime.UtcNow.ToString("o") : cloudUser.LastLoginAt);
                localId = (int)(long)(insertCmd.ExecuteScalar() ?? 0L);
            }

            return new UserAccount
            {
                Id = localId > 0 ? localId : cloudUser.Id,
                CloudId = cloudUser.Id,
                Username = cloudUser.Username,
                BestScore = cloudUser.BestScore,
                BestFloor = cloudUser.BestFloor,
                TotalRuns = cloudUser.TotalRuns,
                TotalKills = cloudUser.TotalKills,
                CreatedAt = cloudUser.CreatedAt,
                LastLoginAt = cloudUser.LastLoginAt
            };
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] UpsertLocalCachedUser error: {ex.Message}");
            return new UserAccount
            {
                Id = cloudUser.Id,
                CloudId = cloudUser.Id,
                Username = cloudUser.Username,
                BestScore = cloudUser.BestScore,
                BestFloor = cloudUser.BestFloor,
                TotalRuns = cloudUser.TotalRuns,
                TotalKills = cloudUser.TotalKills,
                CreatedAt = cloudUser.CreatedAt,
                LastLoginAt = cloudUser.LastLoginAt
            };
        }
    }

    private AuthResult UpdateUsernameLocal(string trimmed)
    {
        if (CurrentUser == null)
            return AuthResult.Fail("You must be signed in to update your profile.");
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

            UpdateLocalUsernameInternal(CurrentUser.Id, trimmed);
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

    private void UpdateLocalUsernameInternal(int localUserId, string newUsername)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE Users SET Username = @Name WHERE Id = @Id;";
        cmd.Parameters.AddWithValue("@Name", newUsername);
        cmd.Parameters.AddWithValue("@Id", localUserId);
        cmd.ExecuteNonQuery();
    }

    private AuthResult ChangePasswordLocal(string currentPassword, string newPassword, string confirmNewPassword)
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
            if (!reader.Read()) return AuthResult.Fail("Account record not found.");
            string storedHash = reader.GetString(0);
            string storedSalt = reader.GetString(1);
            reader.Close();

            if (!VerifyPassword(currentPassword, storedHash, storedSalt))
                return AuthResult.Fail("Current password is incorrect.");

            UpdateLocalPasswordHashInternal(CurrentUser.Id, newPassword);
            return AuthResult.Ok(CurrentUser, "Password updated successfully.");
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] ChangePassword error: {ex.Message}");
            return AuthResult.Fail("Failed to change password.");
        }
    }

    private void UpdateLocalPasswordHashInternal(int localUserId, string newPassword)
    {
        var (newHash, newSalt) = CreatePasswordHash(newPassword);
        using var conn = OpenConnection();
        using var updateCmd = conn.CreateCommand();
        updateCmd.CommandText = "UPDATE Users SET PasswordHash = @Hash, Salt = @Salt WHERE Id = @Id;";
        updateCmd.Parameters.AddWithValue("@Hash", newHash);
        updateCmd.Parameters.AddWithValue("@Salt", newSalt);
        updateCmd.Parameters.AddWithValue("@Id", localUserId);
        updateCmd.ExecuteNonQuery();
    }

    // ══════════════════════════════════════════════
    //  HYBRID RUN SCORING & LEADERBOARD QUERIES
    // ══════════════════════════════════════════════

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

        return Mathf.Max(0, (int)MathF.Round(basePoints * diffMult, MidpointRounding.AwayFromZero));
    }

    public async Task<RunRecordOutcome> RecordCompletedRunAsync(
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        DifficultyMode difficulty,
        PlayerClass heroClass,
        bool victory,
        double durationSeconds,
        string mode = "standard",
        string seed = null,
        string dailyDate = null,
        int contentVersion = ContentVersion.Current)
    {
        int score = CalculateRunScore(floorReached, roomsCleared, enemiesKilled, itemsCollected, difficulty, victory);
        _pendingRunMode = (mode, seed, dailyDate, contentVersion);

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

        if (mode == OldDaily)
        {
            var kept = RecordRunLocal(floorReached, roomsCleared, enemiesKilled, itemsCollected, difficulty, heroClass, victory, durationSeconds, synced: true);
            return kept.SavedToDatabase
                ? kept with { IsNewPersonalBest = false, GlobalRank = 0, StatusMessage = "Daily Rite — not ranked, because the dungeon changed after you started it." }
                : kept;
        }

        // The player can sign out or switch accounts while the run is being sent: it stays with who played it
        var player = CurrentUser;
        string token = CloudSessionToken, rejected = null;
        // The time names the run: if the answer comes too late, it is sent again with the same time, and the server knows it
        string playedAt = DateTime.UtcNow.ToString("o");
        bool signInExpired = false;
        if (IsCloudConfigured && !string.IsNullOrEmpty(token))
        {
            // Flush any queued offline runs first before recording this run
            await FlushPendingOfflineRunsAsync(player.Id);

            var cloudRes = await CloudApiClient.RecordRunAsync(
                CloudBaseUrl,
                token,
                floorReached,
                roomsCleared,
                enemiesKilled,
                itemsCollected,
                difficulty.ToString(),
                heroClass.ToString(),
                victory,
                durationSeconds,
                playedAt,
                mode == "daily" ? "daily" : null,
                seed,
                dailyDate
            );

            if (cloudRes.Success && cloudRes.Payload != null)
            {
                SyncMode = CloudSyncMode.CloudOnline;
                int finalScore = cloudRes.Payload.Score;
                bool isBest = cloudRes.Payload.IsNewPersonalBest;
                int rank = cloudRes.Payload.GlobalRank;

                // Mirror synced run cleanly to local SQLite cache (Synced = 1)
                SaveRunLocalInternal(player.Id, finalScore, floorReached, roomsCleared, enemiesKilled,
                    itemsCollected, difficulty, heroClass, victory, durationSeconds, synced: true, playedAt);

                if (cloudRes.Payload.User != null)
                {
                    var updated = UpsertLocalCachedUser(cloudRes.Payload.User);
                    if (CurrentUser?.Id == player.Id) CurrentUser = updated;
                }

                EmitSignal(SignalName.AuthStateChanged);
                EmitSignal(SignalName.LeaderboardUpdated);

                string msg = mode == "daily"
                    ? $"☁ Daily Rite {dailyDate} · Rank #{rank}"
                    : isBest
                    ? $"☁ NEW PERSONAL BEST FOR {player.Username.ToUpper()}! (Global Rank #{rank})"
                    : $"☁ Saved to Cloud Hall of Souls · Global Rank #{rank}";

                return new RunRecordOutcome(finalScore, true, isBest, rank, msg);
            }

            signInExpired = cloudRes.StatusCode == 401;
            if (cloudRes.StatusCode == 400) rejected = cloudRes.ErrorMessage;   // for good: queueing it would promise an upload
            if (!cloudRes.IsClientError)
            {
                SyncMode = CloudSyncMode.OfflineFallback;
            }
        }

        // Offline fallback (or local-only): persist in local SQLite with Synced = 0 if Cloud is enabled
        if (CurrentUser?.Id == player.Id) player = CurrentUser;   // sending the queue replaces the object: the menus read the new one
        bool queueForCloud = IsCloudConfigured && player.CloudId.HasValue && rejected == null;
        var saved = RecordRunLocal(floorReached, roomsCleared, enemiesKilled, itemsCollected,
            difficulty, heroClass, victory, durationSeconds, synced: !queueForCloud, player, playedAt);
        if (rejected != null && saved.SavedToDatabase) return saved with { StatusMessage = $"💾 Saved on this PC only · {rejected}" };
        return signInExpired && saved.SavedToDatabase
            ? saved with { StatusMessage = "💾 Saved on this PC · Your sign-in expired: sign in again from the Main Menu to upload it" }
            : saved;
    }

    /// <summary>Runs of the signed-in player that still wait for the cloud.</summary>
    public int QueuedRunCount()
    {
        if (CurrentUser == null) return 0;
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT COUNT(1) FROM RunScores WHERE UserId = @UserId AND Synced = 0;";
        cmd.Parameters.AddWithValue("@UserId", CurrentUser.Id);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    /// <summary>"mode|synced|content version" of the newest run on this PC, "" if there is none (test helper).</summary>
    public string LastRecordedRun()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT Mode || '|' || Synced || '|' || ContentVersion FROM RunScores ORDER BY Id DESC LIMIT 1;";
        return cmd.ExecuteScalar() as string ?? "";
    }

    private async Task FlushPendingOfflineRunsAsync(int localUserId)
    {
        string token = CloudSessionToken;
        if (!IsCloudConfigured || string.IsNullOrEmpty(token)) return;

        var pending = new List<(int LocalId, int Floor, int Rooms, int Kills, int Items, string Class, string Diff, bool Victory, double Duration, string PlayedAt, string Mode, string Seed, string DailyDate)>();
        try
        {
            using var conn = OpenConnection();
            // A Daily Rite of an older dungeon was another run than today's: it stays here and goes to no board
            using var old = conn.CreateCommand();
            old.CommandText = "UPDATE RunScores SET Mode = @Old, Synced = 1 WHERE UserId = @UserId AND Synced = 0 AND Mode = 'daily' AND ContentVersion <> @Content;";
            old.Parameters.AddWithValue("@Old", OldDaily);
            old.Parameters.AddWithValue("@UserId", localUserId);
            old.Parameters.AddWithValue("@Content", ContentVersion.Current);
            old.ExecuteNonQuery();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = """
                SELECT Id, FloorReached, RoomsCleared, EnemiesKilled, ItemsCollected,
                       HeroClass, Difficulty, Victory, DurationSeconds, PlayedAt, Mode, Seed, DailyDate
                FROM RunScores
                WHERE UserId = @UserId AND Synced = 0
                ORDER BY Id ASC
                LIMIT 20;
            """;
            cmd.Parameters.AddWithValue("@UserId", localUserId);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                pending.Add((
                    reader.GetInt32(0),
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetInt32(3),
                    reader.GetInt32(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.GetInt32(7) == 1,
                    reader.GetDouble(8),
                    reader.GetString(9),
                    reader.IsDBNull(10) ? "standard" : reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    reader.IsDBNull(12) ? null : reader.GetString(12)
                ));
            }
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] Query pending offline runs error: {ex.Message}");
            return;
        }

        foreach (var run in pending)
        {
            if (CloudSessionToken != token) return;   // signed out or another account meanwhile: the rest waits
            var res = await CloudApiClient.RecordRunAsync(
                CloudBaseUrl, token,
                run.Floor, run.Rooms, run.Kills, run.Items,
                run.Diff, run.Class, run.Victory, run.Duration, run.PlayedAt,
                run.Mode == "daily" ? "daily" : null, run.Seed, run.DailyDate);

            if (!res.Success)
            {
                // 400: the server rejects this run for good (a closed Daily Rite, an impossible score). It would
                // block the queue forever, so it leaves the queue. Anything else (an expired sign-in, too many
                // requests, no connection) says nothing about the run: it waits for the next try.
                if (res.StatusCode == 400)
                {
                    using var c2 = OpenConnection();
                    using var giveUp = c2.CreateCommand();
                    giveUp.CommandText = "UPDATE RunScores SET Synced = 1 WHERE Id = @Id;";
                    giveUp.Parameters.AddWithValue("@Id", run.LocalId);
                    giveUp.ExecuteNonQuery();
                    continue;
                }
                break;
            }

            using var conn = OpenConnection();
            using var markSynced = conn.CreateCommand();
            markSynced.CommandText = "UPDATE RunScores SET Synced = 1 WHERE Id = @Id;";
            markSynced.Parameters.AddWithValue("@Id", run.LocalId);
            markSynced.ExecuteNonQuery();

            if (res.Payload?.User != null)
            {
                var updated = UpsertLocalCachedUser(res.Payload.User);
                if (CurrentUser?.Id == localUserId) CurrentUser = updated;
            }
        }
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
        _pendingRunMode = ("standard", null, null, ContentVersion.Current);
        return RecordRunLocal(floorReached, roomsCleared, enemiesKilled, itemsCollected, difficulty, heroClass, victory, durationSeconds, synced: true);
    }

    private RunRecordOutcome RecordRunLocal(
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        DifficultyMode difficulty,
        PlayerClass heroClass,
        bool victory,
        double durationSeconds,
        bool synced,
        UserAccount player = null,
        string playedAt = null)
    {
        player ??= CurrentUser;
        int score = CalculateRunScore(floorReached, roomsCleared, enemiesKilled, itemsCollected, difficulty, victory);
        if (player == null)
        {
            return new RunRecordOutcome(score, false, false, 0, "Guest run — sign in from the Main Menu to save High Scores.");
        }

        try
        {
            // Like the server: a Daily Rite, old or new, is never a personal best
            bool isNewBest = _pendingRunMode.Mode is null or "standard" && score > player.BestScore;
            int rank = SaveRunLocalInternal(player.Id, score, floorReached, roomsCleared, enemiesKilled,
                itemsCollected, difficulty, heroClass, victory, durationSeconds, synced, playedAt ?? DateTime.UtcNow.ToString("o"));

            player.TotalRuns += 1;
            player.TotalKills += enemiesKilled;
            if (isNewBest) player.BestScore = score;
            if (floorReached > player.BestFloor) player.BestFloor = floorReached;

            EmitSignal(SignalName.AuthStateChanged);
            EmitSignal(SignalName.LeaderboardUpdated);

            string prefix = !synced ? "💾 Offline (Queued for Cloud) · " : "💾 Local SQLite · ";
            string status = isNewBest
                ? $"{prefix}★ NEW PERSONAL BEST FOR {player.Username.ToUpper()}! (Rank #{rank})"
                : $"{prefix}Recorded for {player.Username} · Local Rank #{rank}";

            return new RunRecordOutcome(score, true, isNewBest, rank, status);
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[DatabaseManager] RecordRunLocal error: {ex.Message}");
            return new RunRecordOutcome(score, false, false, 0, "Could not save run to database.");
        }
    }

    private int SaveRunLocalInternal(
        int localUserId,
        int score,
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        DifficultyMode difficulty,
        PlayerClass heroClass,
        bool victory,
        double durationSeconds,
        bool synced,
        string playedAt)
    {
        using var conn = OpenConnection();
        using var tx = conn.BeginTransaction();

        using var insertCmd = conn.CreateCommand();
        insertCmd.Transaction = tx;
        insertCmd.CommandText = """
            INSERT INTO RunScores
                (UserId, Score, FloorReached, RoomsCleared, EnemiesKilled, ItemsCollected, HeroClass, Difficulty, Victory, DurationSeconds, PlayedAt, Synced, Mode, Seed, DailyDate, ContentVersion)
            VALUES
                (@UserId, @Score, @Floor, @Rooms, @Kills, @Items, @Class, @Difficulty, @Victory, @Duration, @PlayedAt, @Synced, @Mode, @Seed, @DailyDate, @ContentVersion);
        """;
        insertCmd.Parameters.AddWithValue("@UserId", localUserId);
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
        insertCmd.Parameters.AddWithValue("@Synced", synced ? 1 : 0);
        var (runMode, runSeed, runDate, runContent) = _pendingRunMode;
        insertCmd.Parameters.AddWithValue("@ContentVersion", runContent);
        insertCmd.Parameters.AddWithValue("@Mode", runMode ?? "standard");
        insertCmd.Parameters.AddWithValue("@Seed", (object)runSeed ?? DBNull.Value);
        insertCmd.Parameters.AddWithValue("@DailyDate", (object)runDate ?? DBNull.Value);
        insertCmd.ExecuteNonQuery();

        using var updateUserCmd = conn.CreateCommand();
        updateUserCmd.Transaction = tx;
        updateUserCmd.CommandText = """
            UPDATE Users
            SET TotalRuns = TotalRuns + 1,
                TotalKills = TotalKills + @Kills,
                BestScore = CASE WHEN @Best > BestScore THEN @Best ELSE BestScore END,
                BestFloor = CASE WHEN @Floor > BestFloor THEN @Floor ELSE BestFloor END
            WHERE Id = @UserId;
        """;
        updateUserCmd.Parameters.AddWithValue("@UserId", localUserId);
        updateUserCmd.Parameters.AddWithValue("@Kills", enemiesKilled);
        updateUserCmd.Parameters.AddWithValue("@Best", (runMode ?? "standard") == "standard" ? score : 0);
        updateUserCmd.Parameters.AddWithValue("@Floor", floorReached);
        updateUserCmd.ExecuteNonQuery();

        using var rankCmd = conn.CreateCommand();
        rankCmd.Transaction = tx;
        rankCmd.CommandText = runMode == "daily"
            ? "SELECT COUNT(1) + 1 FROM RunScores WHERE Mode = 'daily' AND DailyDate = @Date AND ContentVersion = @Content AND Score > @Score;"
            : "SELECT COUNT(1) + 1 FROM RunScores WHERE COALESCE(Mode, 'standard') = 'standard' AND Score > @Score;";
        rankCmd.Parameters.AddWithValue("@Score", score);
        rankCmd.Parameters.AddWithValue("@Date", (object)runDate ?? DBNull.Value);
        rankCmd.Parameters.AddWithValue("@Content", runContent);
        int localRank = (int)(long)(rankCmd.ExecuteScalar() ?? 1L);

        tx.Commit();
        return localRank;
    }

    public async Task<LeaderboardFetchResult> GetLeaderboardAsync(
        string searchUsername = "",
        string difficultyFilter = "All",
        string heroClassFilter = "All",
        string sortBy = "Score",
        bool onlyCurrentUser = false,
        int limit = 60,
        string mode = "standard",
        string dailyDate = null)
    {
        if (IsCloudConfigured)
        {
            int? filterCloudUserId = (onlyCurrentUser && CurrentUser?.CloudId != null)
                ? CurrentUser.CloudId
                : null;

            // If user opted "My Runs Only" while logged in locally only (never synced to Cloud), filter by username on Cloud
            string effectiveSearch = (onlyCurrentUser && CurrentUser != null && !filterCloudUserId.HasValue)
                ? CurrentUser.Username
                : searchUsername;

            var cloudRes = await CloudApiClient.GetLeaderboardAsync(
                CloudBaseUrl, effectiveSearch, difficultyFilter, heroClassFilter, sortBy, filterCloudUserId, limit, mode, dailyDate);

            if (cloudRes.Success && cloudRes.Payload != null)
            {
                SyncMode = CloudSyncMode.CloudOnline;
                var list = new List<RunScoreEntry>(cloudRes.Payload.Entries.Count);
                foreach (var dto in cloudRes.Payload.Entries)
                {
                    list.Add(new RunScoreEntry
                    {
                        Id = dto.Id,
                        UserId = dto.UserId,
                        Username = dto.Username,
                        Score = dto.Score,
                        FloorReached = dto.FloorReached,
                        RoomsCleared = dto.RoomsCleared,
                        EnemiesKilled = dto.EnemiesKilled,
                        ItemsCollected = dto.ItemsCollected,
                        HeroClass = dto.HeroClass,
                        Difficulty = dto.Difficulty,
                        Victory = dto.Victory,
                        DurationSeconds = dto.DurationSeconds,
                        PlayedAt = dto.PlayedAt
                    });
                }
                return new LeaderboardFetchResult(list, cloudRes.Payload.TotalUsers, cloudRes.Payload.TotalRuns, FromCloud: true);
            }

            if (!cloudRes.IsClientError)
            {
                SyncMode = CloudSyncMode.OfflineFallback;
            }
        }

        var localList = GetLeaderboard(searchUsername, difficultyFilter, heroClassFilter, sortBy, onlyCurrentUser, limit, mode, dailyDate);
        var (users, runs) = GetDatabaseCounts();
        return new LeaderboardFetchResult(localList, users, runs, FromCloud: false);
    }

    public List<RunScoreEntry> GetLeaderboard(
        string searchUsername = "",
        string difficultyFilter = "All",
        string heroClassFilter = "All",
        string sortBy = "Score",
        bool onlyCurrentUser = false,
        int limit = 50,
        string mode = "standard",
        string dailyDate = null)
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

            // Separate boards: standard runs, or one day's Daily Rite
            if (mode == "daily")
            {
                sql.Append(" AND r.Mode = 'daily' AND r.DailyDate = @DailyDate AND r.ContentVersion = @Content");
                cmd.Parameters.AddWithValue("@Content", ContentVersion.Current);
                cmd.Parameters.AddWithValue("@DailyDate", dailyDate ?? DailyRite.Today);
            }
            else sql.Append(" AND COALESCE(r.Mode, 'standard') = 'standard'");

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
