using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Infrastructure.Authentication;
using Infrastructure.Data;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace IntegrationTests.Authentication;

/// <summary>
/// Stage 2: refresh tokens are hashed at rest, one family per login (device), rotated on
/// every use, and a replayed token revokes its whole family.
/// </summary>
public sealed class RefreshTokenSessionTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Refresh_rotates_the_token()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await factory.RefreshAsync(user.RefreshToken);
        BudgetBuddyFactory.TokenPair rotated = await BudgetBuddyFactory.ReadTokensAsync(response);

        Assert.NotEqual(user.RefreshToken, rotated.RefreshToken);
        Assert.Equal(HttpStatusCode.OK, (await factory.RefreshAsync(rotated.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Replaying_a_rotated_token_revokes_the_whole_family()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        BudgetBuddyFactory.TokenPair rotated =
            await BudgetBuddyFactory.ReadTokensAsync(await factory.RefreshAsync(user.RefreshToken));

        // An attacker replays the stolen, already-rotated token...
        HttpResponseMessage replay = await factory.RefreshAsync(user.RefreshToken);
        // ...which also kills the legitimate client's current token in that family.
        HttpResponseMessage legitimate = await factory.RefreshAsync(rotated.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, legitimate.StatusCode);
    }

    [Fact]
    public async Task Each_login_is_an_independent_session()
    {
        AuthenticatedClient laptop = await factory.RegisterAndLoginAsync();
        AuthenticatedClient phone = await factory.LoginAsync(laptop.Email);

        Assert.Equal(HttpStatusCode.OK, (await factory.RefreshAsync(laptop.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.RefreshAsync(phone.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Reuse_in_one_session_does_not_affect_another()
    {
        AuthenticatedClient laptop = await factory.RegisterAndLoginAsync();
        AuthenticatedClient phone = await factory.LoginAsync(laptop.Email);
        await factory.RefreshAsync(laptop.RefreshToken);

        await factory.RefreshAsync(laptop.RefreshToken); // replay: revokes the laptop family only

        Assert.Equal(HttpStatusCode.OK, (await factory.RefreshAsync(phone.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_ends_only_the_current_session()
    {
        AuthenticatedClient laptop = await factory.RegisterAndLoginAsync();
        AuthenticatedClient phone = await factory.LoginAsync(laptop.Email);

        HttpResponseMessage logout = await laptop.Client.PostAsJsonAsync(
            "/users/logout", new { refreshToken = laptop.RefreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.RefreshAsync(laptop.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await factory.RefreshAsync(phone.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_all_ends_every_session()
    {
        AuthenticatedClient laptop = await factory.RegisterAndLoginAsync();
        AuthenticatedClient phone = await factory.LoginAsync(laptop.Email);

        await laptop.Client.PostAsync("/users/logout-all", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.RefreshAsync(laptop.RefreshToken)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.RefreshAsync(phone.RefreshToken)).StatusCode);
    }

    [Fact]
    public async Task Locked_out_user_cannot_refresh()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        using (IServiceScope scope = factory.Services.CreateScope())
        {
            UserManager<ApplicationUser> users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            ApplicationUser account = (await users.FindByEmailAsync(user.Email))!;
            await users.SetLockoutEndDateAsync(account, DateTimeOffset.UtcNow.AddHours(1));
        }

        HttpResponseMessage refresh = await factory.RefreshAsync(user.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        string hash = Sha256Hex(user.RefreshToken);
        using (IServiceScope scope = factory.Services.CreateScope())
        {
            BBDbContext context = scope.ServiceProvider.GetRequiredService<BBDbContext>();
            await context.RefreshTokens
                .Where(r => r.TokenHash == hash)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.ExpiresOnUtc, DateTime.UtcNow.AddMinutes(-1)));
        }

        HttpResponseMessage refresh = await factory.RefreshAsync(user.RefreshToken);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-real-token")]
    public async Task Unknown_token_is_rejected(string token)
    {
        HttpResponseMessage refresh = await factory.RefreshAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task Only_a_hash_of_the_token_is_stored()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        using IServiceScope scope = factory.Services.CreateScope();
        BBDbContext context = scope.ServiceProvider.GetRequiredService<BBDbContext>();
        List<string> stored = await context.RefreshTokens
            .Where(r => r.User.Email == user.Email)
            .Select(r => r.TokenHash)
            .ToListAsync();

        string hash = Assert.Single(stored);
        Assert.Equal(Sha256Hex(user.RefreshToken), hash);
        Assert.NotEqual(user.RefreshToken, hash);
    }

    [Fact]
    public async Task Access_token_carries_roles_but_not_permissions()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        var token = new JsonWebToken(user.AccessToken);

        Assert.DoesNotContain(token.Claims, c => c.Type == CustomClaimTypes.Permission);
        Assert.Contains(token.Claims, c => c.Value == RoleTypes.Member);
    }

    /// <summary>The stored format: SHA-256 of the UTF-8 token, uppercase hex.</summary>
    private static string Sha256Hex(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
