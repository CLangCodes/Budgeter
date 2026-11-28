using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests.Authentication;

/// <summary>
/// A URL that matches no endpoint is a 404 for everyone. The sign-in requirement applies
/// only to endpoints that exist, so real protected endpoints still return 401 when anonymous.
/// </summary>
public sealed class UnknownRouteTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Theory]
    [InlineData("POST", "/v1/users/login")]    // retired versioned user route
    [InlineData("POST", "/v1/users/register")]
    [InlineData("GET", "/v1/users/me")]
    [InlineData("GET", "/no/such/route")]
    [InlineData("GET", "/v1/accounts/not-a-guid")] // route constraint fails, so no endpoint matches
    public async Task Anonymous_request_to_unknown_url_returns_404(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { email = "x@example.test", password = "x" });
        }

        HttpResponseMessage response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Authenticated_request_to_unknown_url_returns_404()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await user.Client.GetAsync("/no/such/route");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/v1/accounts")]
    [InlineData("GET", "/users/me")]
    [InlineData("POST", "/users/logout-all")]
    public async Task Anonymous_request_to_existing_protected_endpoint_still_returns_401(string method, string url)
    {
        HttpResponseMessage response = await factory.CreateClient()
            .SendAsync(new HttpRequestMessage(new HttpMethod(method), url));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_on_the_unversioned_route_works()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync(
            "/users/login", new { email = user.Email, password = BudgetBuddyFactory.DefaultPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
