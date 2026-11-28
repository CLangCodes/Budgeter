using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace IntegrationTests.Authentication;

/// <summary>Stage 2: permission policies resolve only for declared permissions.</summary>
public sealed class AuthorizationPolicyTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Every_policy_used_by_an_endpoint_resolves()
    {
        IAuthorizationPolicyProvider provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();
        EndpointDataSource endpoints = factory.Services.GetRequiredService<EndpointDataSource>();

        var policyNames = endpoints.Endpoints
            .SelectMany(e => e.Metadata.GetOrderedMetadata<IAuthorizeData>())
            .Select(a => a.Policy)
            .OfType<string>()
            .Distinct()
            .ToList();

        Assert.NotEmpty(policyNames);
        foreach (string name in policyNames)
        {
            Assert.True(await provider.GetPolicyAsync(name) is not null, $"Policy '{name}' did not resolve.");
        }
    }

    [Fact]
    public async Task Unknown_permission_names_do_not_resolve()
    {
        IAuthorizationPolicyProvider provider = factory.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        Assert.Null(await provider.GetPolicyAsync("account:wirte"));
    }

    [Fact]
    public void Policy_provider_is_a_singleton()
    {
        using IServiceScope first = factory.Services.CreateScope();
        using IServiceScope second = factory.Services.CreateScope();

        Assert.Same(
            first.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>(),
            second.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>());
    }
}
