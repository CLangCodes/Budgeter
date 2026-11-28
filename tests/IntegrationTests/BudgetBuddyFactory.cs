using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace IntegrationTests;

/// <summary>
/// Boots the real API against a throwaway SQLite file. Migrations and role seeding
/// run at startup exactly as in production. Share one instance per test class via
/// <see cref="IClassFixture{TFixture}"/>; use unique emails per test.
/// </summary>
public sealed class BudgetBuddyFactory : WebApplicationFactory<Program>
{
    // 48 bytes: comfortably above the 32-byte minimum HS256 requires.
    public const string TestJwtSecret = "integration-tests-only-secret-0123456789abcdefgh";
    public const string DefaultPassword = "Str0ng!Passw0rd";

    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"budget-buddy-tests-{Guid.NewGuid():N}.db");

    private readonly IReadOnlyDictionary<string, string> _extraSettings;

    /// <summary>Used by <see cref="IClassFixture{TFixture}"/>, which requires a single public constructor.</summary>
    public BudgetBuddyFactory() : this(new Dictionary<string, string>()) { }

    private BudgetBuddyFactory(IReadOnlyDictionary<string, string> extraSettings) =>
        _extraSettings = extraSettings;

    /// <summary>For tests that need extra configuration; create, use and dispose per test.</summary>
    public static BudgetBuddyFactory WithSettings(IReadOnlyDictionary<string, string> extraSettings) =>
        new(extraSettings);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting values are visible to Program.cs while it builds services,
        // unlike ConfigureAppConfiguration, which is applied too late for eager reads.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:BudgetBuddy", $"Data Source={_databasePath}");
        builder.UseSetting("Jwt:Secret", TestJwtSecret);
        builder.UseSetting("Jwt:Issuer", "budget-buddy-tests");
        builder.UseSetting("Jwt:Audience", "budget-buddy-tests");
        builder.UseSetting("Jwt:ExpirationInMinutes", "60");

        foreach ((string key, string value) in _extraSettings)
        {
            builder.UseSetting(key, value);
        }
    }

    /// <summary>Registers a new user, logs in, and returns a client carrying the access token.</summary>
    public async Task<AuthenticatedClient> RegisterAndLoginAsync(
        string? email = null,
        string password = DefaultPassword)
    {
        email ??= $"user-{Guid.NewGuid():N}@example.test";
        HttpClient client = CreateClient();

        HttpResponseMessage register = await client.PostAsJsonAsync(
            "/users/register",
            new { email, password, enableNotifications = false });
        await EnsureSuccessAsync(register, "register");

        return await LoginAsync(email, password);
    }

    /// <summary>
    /// Logs an existing user in. Each call is a separate session (its own refresh token family),
    /// like signing in on another device.
    /// </summary>
    public async Task<AuthenticatedClient> LoginAsync(string email, string password = DefaultPassword)
    {
        HttpClient client = CreateClient();

        HttpResponseMessage login = await client.PostAsJsonAsync(
            "/users/login",
            new { email, password });
        await EnsureSuccessAsync(login, "login");

        TokenPair tokens = (await login.Content.ReadFromJsonAsync<LoginResponse>())!.TokenResponse;
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        return new AuthenticatedClient(client, email, tokens.AccessToken, tokens.RefreshToken);
    }

    /// <summary>Calls the refresh endpoint anonymously, as a client whose access token expired would.</summary>
    public Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        CreateClient().PostAsJsonAsync("/users/refresh", new { refreshToken });

    /// <summary>Reads the token pair from a successful login or refresh response.</summary>
    public static async Task<TokenPair> ReadTokensAsync(HttpResponseMessage response)
    {
        await EnsureSuccessAsync(response, "read tokens");
        return (await response.Content.ReadFromJsonAsync<LoginResponse>())!.TokenResponse;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
        {
            return;
        }

        // Pooled connections keep the file open on Windows; release them before deleting.
        SqliteConnection.ClearAllPools();
        foreach (string path in new[] { _databasePath, $"{_databasePath}-wal", $"{_databasePath}-shm" })
        {
            try { File.Delete(path); } catch (IOException) { /* best effort */ }
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, string step)
    {
        if (!response.IsSuccessStatusCode)
        {
            string content = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"Test setup failed at '{step}': {(int)response.StatusCode} {content}");
        }
    }

    private sealed record LoginResponse(TokenPair TokenResponse);
    public sealed record TokenPair(string AccessToken, string RefreshToken);
}

public sealed record AuthenticatedClient(
    HttpClient Client,
    string Email,
    string AccessToken,
    string RefreshToken);
