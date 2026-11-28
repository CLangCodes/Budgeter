using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests.Ownership;

/// <summary>Stage 1: user endpoints act only on the caller, never on an id from the request.</summary>
public sealed class UserEndpointTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Me_returns_the_callers_own_profile()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        JsonElement me = await TestApi.ReadSuccessAsync<JsonElement>(await user.Client.GetAsync("/v1/users/me"));

        Assert.Equal(user.Email, me.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Updating_me_changes_only_the_caller()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        AuthenticatedClient other = await factory.RegisterAndLoginAsync();

        HttpResponseMessage update = await user.Client.PutAsJsonAsync("/v1/users/me",
            new { phoneNumber = "+15555550123", enableNotification = true });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        JsonElement mine = await TestApi.ReadSuccessAsync<JsonElement>(await user.Client.GetAsync("/v1/users/me"));
        JsonElement theirs = await TestApi.ReadSuccessAsync<JsonElement>(await other.Client.GetAsync("/v1/users/me"));
        Assert.Equal("+15555550123", mine.GetProperty("phoneNumber").GetString());
        Assert.Equal(string.Empty, theirs.GetProperty("phoneNumber").GetString());
    }

    [Theory]
    [InlineData("GET", "/users/{0}")]
    [InlineData("PUT", "/users/{0}")]
    [InlineData("GET", "/v1/users/{0}")]
    [InlineData("DELETE", "/users/revoke/{0}")]
    public async Task Id_based_user_routes_no_longer_exist(string method, string template)
    {
        AuthenticatedClient caller = await factory.RegisterAndLoginAsync();
        AuthenticatedClient victim = await factory.RegisterAndLoginAsync();
        JsonElement victimProfile = await TestApi.ReadSuccessAsync<JsonElement>(
            await victim.Client.GetAsync("/v1/users/me"));
        string victimId = victimProfile.GetProperty("id").GetString()!;

        var request = new HttpRequestMessage(new HttpMethod(method), string.Format(template, victimId));
        if (method == "PUT")
        {
            request.Content = JsonContent.Create(new { phoneNumber = "+15555550199", enableNotification = false });
        }

        HttpResponseMessage response = await caller.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Logout_all_invalidates_the_callers_refresh_token()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage logout = await user.Client.PostAsync("/v1/users/logout-all", content: null);
        HttpResponseMessage refresh = await factory.CreateClient().PostAsJsonAsync(
            "/v1/users/refresh", new { refreshToken = user.RefreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.False(refresh.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Logout_with_another_users_token_does_not_end_their_session()
    {
        AuthenticatedClient attacker = await factory.RegisterAndLoginAsync();
        AuthenticatedClient victim = await factory.RegisterAndLoginAsync();

        HttpResponseMessage logout = await attacker.Client.PostAsJsonAsync(
            "/v1/users/logout", new { refreshToken = victim.RefreshToken });
        HttpResponseMessage victimRefresh = await factory.CreateClient().PostAsJsonAsync(
            "/v1/users/refresh", new { refreshToken = victim.RefreshToken });

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode); // no-op, nothing revealed
        Assert.Equal(HttpStatusCode.OK, victimRefresh.StatusCode);
    }

    [Fact]
    public async Task Logout_ends_the_callers_session()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        await user.Client.PostAsJsonAsync("/v1/users/logout", new { refreshToken = user.RefreshToken });
        HttpResponseMessage refresh = await factory.CreateClient().PostAsJsonAsync(
            "/v1/users/refresh", new { refreshToken = user.RefreshToken });

        Assert.False(refresh.IsSuccessStatusCode);
    }
}
