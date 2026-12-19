using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Veilbound.Systems;

/// <summary>
/// Typed HTTP transport response separating server rejections (4xx) from network/server outages (timeout / 5xx).
/// </summary>
public readonly record struct CloudHttpResult<T>(
    bool Success,
    bool IsClientError,
    bool IsNetworkOrServerFailure,
    int StatusCode,
    string ErrorMessage,
    T Payload
);

public sealed class CloudUserDto
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public int BestScore { get; set; }
    public int BestFloor { get; set; } = 1;
    public int TotalRuns { get; set; }
    public int TotalKills { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
    public string LastLoginAt { get; set; } = string.Empty;
}

public sealed class CloudAuthPayload
{
    public bool Ok { get; set; }
    public string Error { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public CloudUserDto User { get; set; }
}

public sealed class CloudRunPayload
{
    public bool Ok { get; set; }
    public string Error { get; set; } = string.Empty;
    public int Score { get; set; }
    public bool IsNewPersonalBest { get; set; }
    public int GlobalRank { get; set; }
    public CloudUserDto User { get; set; }
}

public sealed class CloudLeaderboardEntryDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int Score { get; set; }
    public int FloorReached { get; set; }
    public int RoomsCleared { get; set; }
    public int EnemiesKilled { get; set; }
    public int ItemsCollected { get; set; }
    public string HeroClass { get; set; } = "Wanderer";
    public string Difficulty { get; set; } = "Normal";
    public bool Victory { get; set; }
    public double DurationSeconds { get; set; }
    public string PlayedAt { get; set; } = string.Empty;
}

public sealed class CloudLeaderboardPayload
{
    public bool Ok { get; set; }
    public string Error { get; set; } = string.Empty;
    public List<CloudLeaderboardEntryDto> Entries { get; set; } = new();
    public int TotalUsers { get; set; }
    public int TotalRuns { get; set; }
}

/// <summary>A player's progression as sent to / returned by /api/progress/sync.</summary>
public sealed class CloudProgressDto
{
    // Lower-case names: the Worker reads body.unlocks etc. (JavaScript is case-sensitive)
    [JsonPropertyName("unlocks")] public List<string> Unlocks { get; set; } = new();
    [JsonPropertyName("achievements")] public Dictionary<string, string> Achievements { get; set; } = new();
    [JsonPropertyName("counters")] public Dictionary<string, long> Counters { get; set; } = new();
    [JsonPropertyName("codex")] public List<string> Codex { get; set; } = new();
    [JsonPropertyName("marks")] public List<string> Marks { get; set; } = new();
}

public sealed class CloudProgressPayload
{
    public bool Ok { get; set; }
    public string Error { get; set; } = string.Empty;
    public CloudProgressDto Progress { get; set; }
}

public sealed class CloudBasicPayload
{
    public bool Ok { get; set; }
    public string Error { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Stateless HTTPS REST client talking to Veilbound's Cloudflare Worker + D1 backend.
/// Uses a short 3-second timeout so offline fallback to local SQLite stays snappy.
/// </summary>
public static class CloudApiClient
{
    /// <summary>
    /// Fallback Worker URL embedded for source/export builds once deployed (can be overridden by cloud_config.json).
    /// </summary>
    public const string DefaultDeployedApiUrl = "https://veilbound-api.veilbound.workers.dev";

    private static readonly System.Net.Http.HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(3.0)
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static Task<CloudHttpResult<CloudBasicPayload>> CheckHealthAsync(string baseUrl)
        => SendAsync<CloudBasicPayload>(baseUrl, HttpMethod.Get, "/api/health");

    public static Task<CloudHttpResult<CloudAuthPayload>> RegisterAsync(
        string baseUrl, string username, string password, string confirmPassword)
        => SendAsync<CloudAuthPayload>(baseUrl, HttpMethod.Post, "/api/auth/register",
            new { username, password, confirmPassword });

    public static Task<CloudHttpResult<CloudAuthPayload>> LoginAsync(
        string baseUrl, string username, string password)
        => SendAsync<CloudAuthPayload>(baseUrl, HttpMethod.Post, "/api/auth/login",
            new { username, password });

    public static Task<CloudHttpResult<CloudBasicPayload>> LogoutAsync(string baseUrl, string bearerToken)
        => SendAsync<CloudBasicPayload>(baseUrl, HttpMethod.Post, "/api/auth/logout", null, bearerToken);

    public static Task<CloudHttpResult<CloudAuthPayload>> UpdateUsernameAsync(
        string baseUrl, string bearerToken, string newUsername)
        => SendAsync<CloudAuthPayload>(baseUrl, HttpMethod.Put, "/api/profile/username",
            new { newUsername }, bearerToken);

    public static Task<CloudHttpResult<CloudBasicPayload>> ChangePasswordAsync(
        string baseUrl, string bearerToken, string currentPassword, string newPassword, string confirmNewPassword)
        => SendAsync<CloudBasicPayload>(baseUrl, HttpMethod.Put, "/api/profile/password",
            new { currentPassword, newPassword, confirmNewPassword }, bearerToken);

    public static Task<CloudHttpResult<CloudRunPayload>> RecordRunAsync(
        string baseUrl,
        string bearerToken,
        int floorReached,
        int roomsCleared,
        int enemiesKilled,
        int itemsCollected,
        string difficulty,
        string heroClass,
        bool victory,
        double durationSeconds,
        string playedAt = null,
        string mode = null,
        string seed = null,
        string dailyDate = null)
        => SendAsync<CloudRunPayload>(baseUrl, HttpMethod.Post, "/api/runs",
            new
            {
                floorReached,
                roomsCleared,
                enemiesKilled,
                itemsCollected,
                difficulty,
                heroClass,
                victory,
                durationSeconds,
                playedAt,
                mode,
                seed,
                dailyDate
            }, bearerToken);

    /// <summary>Two-way progress merge (see backend handleProgressSync).</summary>
    public static Task<CloudHttpResult<CloudProgressPayload>> SyncProgressAsync(string baseUrl, string bearerToken, CloudProgressDto progress)
        => SendAsync<CloudProgressPayload>(baseUrl, HttpMethod.Post, "/api/progress/sync", progress, bearerToken);

    public static Task<CloudHttpResult<CloudLeaderboardPayload>> GetLeaderboardAsync(
        string baseUrl,
        string searchUsername,
        string difficultyFilter,
        string heroClassFilter,
        string sortBy,
        int? cloudUserId,
        int limit = 60,
        string mode = "standard",
        string dailyDate = null)
    {
        var query = new List<string>
        {
            $"search={Uri.EscapeDataString(searchUsername ?? string.Empty)}",
            $"difficulty={Uri.EscapeDataString(difficultyFilter ?? "All")}",
            $"heroClass={Uri.EscapeDataString(heroClassFilter ?? "All")}",
            $"sort={Uri.EscapeDataString(sortBy ?? "Score")}",
            $"limit={limit}"
        };

        if (cloudUserId.HasValue && cloudUserId.Value > 0)
        {
            query.Add($"userId={cloudUserId.Value}");
        }
        if (mode == "daily")
        {
            query.Add("mode=daily");
            if (!string.IsNullOrEmpty(dailyDate)) query.Add($"dailyDate={Uri.EscapeDataString(dailyDate)}");
        }

        string relative = $"/api/leaderboard?{string.Join("&", query)}";
        return SendAsync<CloudLeaderboardPayload>(baseUrl, HttpMethod.Get, relative);
    }

    private static async Task<CloudHttpResult<T>> SendAsync<T>(
        string baseUrl,
        HttpMethod method,
        string relativePath,
        object body = null,
        string bearerToken = null)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return new CloudHttpResult<T>(false, false, true, 0, "Cloud URL not configured.", null);
        }

        string url = $"{baseUrl.TrimEnd('/')}{relativePath}";
        using var request = new HttpRequestMessage(method, url);

        if (!string.IsNullOrEmpty(bearerToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
        }

        if (body != null)
        {
            string jsonBody = JsonSerializer.Serialize(body);
            request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        }

        try
        {
            using var response = await Http.SendAsync(request).ConfigureAwait(false);
            int code = (int)response.StatusCode;
            string raw = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            T parsed = null;
            string serverError = null;
            if (!string.IsNullOrWhiteSpace(raw))
            {
                try
                {
                    parsed = JsonSerializer.Deserialize<T>(raw, JsonOptions);
                    using var doc = JsonDocument.Parse(raw);
                    if (doc.RootElement.TryGetProperty("error", out var errProp) && errProp.ValueKind == JsonValueKind.String)
                    {
                        serverError = errProp.GetString();
                    }
                }
                catch
                {
                    // Non-JSON proxy/edge response treated cleanly via HTTP status code
                }
            }

            if (response.IsSuccessStatusCode && parsed != null)
            {
                return new CloudHttpResult<T>(true, false, false, code, string.Empty, parsed);
            }

            // 4xx indicates deterministic validation/authentication failure (never hide by silent local fallback)
            if (code >= 400 && code < 500)
            {
                return new CloudHttpResult<T>(false, true, false, code, serverError ?? $"Request rejected ({code}).", parsed);
            }

            return new CloudHttpResult<T>(false, false, true, code, serverError ?? $"Cloud unavailable ({code}).", null);
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is TimeoutException)
        {
            return new CloudHttpResult<T>(false, false, true, 0, "Cloud unreachable — using local SQLite.", null);
        }
        catch (Exception ex)
        {
            return new CloudHttpResult<T>(false, false, true, 0, ex.Message, null);
        }
    }
}
