using System.Net;

namespace IntegrationTests;

/// <summary>Proves the harness itself works: the app boots, migrates, and authenticates.</summary>
public sealed class HarnessSmokeTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Anonymous_request_to_protected_endpoint_returns_401()
    {
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/v1/accounts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registered_member_can_call_protected_endpoint()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await user.Client.GetAsync("/v1/accounts");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        HttpClient client = factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
