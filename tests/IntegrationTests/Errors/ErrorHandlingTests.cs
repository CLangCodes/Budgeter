using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Abstractions.Messaging;
using Application.Accounts;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SharedKernel;

namespace IntegrationTests.Errors;

/// <summary>
/// Stage 3: ordinary bad input gets a specific 4xx with ProblemDetails, never a 500; and
/// a genuine unhandled exception is a ProblemDetails 500 that leaks nothing.
/// </summary>
public sealed class ErrorHandlingTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Weak_password_is_a_400_listing_the_reasons()
    {
        HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync("/users/register",
            new { email = $"weak-{Guid.NewGuid():N}@example.test", password = "short", enableNotifications = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        List<string> codes = await ReadErrorCodesAsync(response);
        Assert.Contains("Users.PasswordTooShort", codes);
        Assert.Contains("Users.PasswordRequiresDigit", codes);
    }

    [Fact]
    public async Task Invalid_email_is_a_400()
    {
        HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync("/users/register",
            new { email = "not-an-email", password = BudgetBuddyFactory.DefaultPassword, enableNotifications = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Users.InvalidEmail", await ReadErrorCodesAsync(response));
    }

    [Fact]
    public async Task Duplicate_email_is_still_a_409()
    {
        AuthenticatedClient existing = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await factory.CreateClient().PostAsJsonAsync("/users/register",
            new { email = existing.Email, password = BudgetBuddyFactory.DefaultPassword, enableNotifications = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_an_account_with_transactions_is_a_409()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid accountId = await user.Client.CreateAccountAsync();
        await user.Client.CreateTransactionAsync(accountId);

        HttpResponseMessage response = await user.Client.DeleteAsync($"/v1/accounts/{accountId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Accounts.HasDependents", await ReadTitleAsync(response));
        Assert.Equal(HttpStatusCode.OK, (await user.Client.GetAsync($"/v1/accounts/{accountId}")).StatusCode);
    }

    [Fact]
    public async Task Deleting_an_account_with_budget_items_is_a_409()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid accountId = await user.Client.CreateAccountAsync();
        await user.Client.CreateBudgetItemAsync(TestApi.SystemCategoryId, accountId);

        HttpResponseMessage response = await user.Client.DeleteAsync($"/v1/accounts/{accountId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Deleting_an_empty_account_succeeds()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid accountId = await user.Client.CreateAccountAsync();

        HttpResponseMessage response = await user.Client.DeleteAsync($"/v1/accounts/{accountId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.GetAsync($"/v1/accounts/{accountId}")).StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Deleting_a_category_in_use_is_a_409(bool usedByTransaction)
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid accountId = await user.Client.CreateAccountAsync();
        Guid categoryId = await user.Client.CreateCategoryAsync();
        if (usedByTransaction)
            await user.Client.CreateTransactionAsync(accountId, categoryId);
        else
            await user.Client.CreateBudgetItemAsync(categoryId, accountId);

        HttpResponseMessage response = await user.Client.DeleteAsync($"/v1/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Categories.InUse", await ReadTitleAsync(response));
    }

    [Fact]
    public async Task Unknown_account_and_category_ids_are_404_not_500()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid accountId = await user.Client.CreateAccountAsync();
        Guid unknown = Guid.NewGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.PostTransactionAsync(unknown)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.PostTransactionAsync(accountId, unknown)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.PostBudgetItemAsync(unknown, accountId)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await user.Client.PostBudgetItemAsync(TestApi.SystemCategoryId, unknown)).StatusCode);
    }

    [Fact]
    public async Task Updating_me_returns_the_full_profile()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage response = await user.Client.PutAsJsonAsync("/users/me",
            new { phoneNumber = "+15555550100", enableNotification = true });

        JsonElement body = await TestApi.ReadSuccessAsync<JsonElement>(response);
        Assert.Equal(user.Email, body.GetProperty("email").GetString());
        Assert.Equal("+15555550100", body.GetProperty("phoneNumber").GetString());
        Assert.True(body.GetProperty("enableNotifications").GetBoolean());
    }

    [Fact]
    public async Task Unhandled_exception_is_a_problem_details_500_without_internals()
    {
        using WebApplicationFactoryClient throwing = new(factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<IQueryHandler<GetAccountsQuery, GetAccountsResult>, ThrowingGetAccountsHandler>())));
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        throwing.Client.DefaultRequestHeaders.Authorization = user.Client.DefaultRequestHeaders.Authorization;

        HttpResponseMessage response = await throwing.Client.GetAsync("/v1/accounts");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        string body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Server failure", body);
        Assert.DoesNotContain(ThrowingGetAccountsHandler.SecretMessage, body);
        Assert.DoesNotContain("StackTrace", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Registration_is_rolled_back_when_role_assignment_fails()
    {
        using var isolated = new BudgetBuddyFactory();
        HttpClient client = isolated.CreateClient(); // starts the app, which seeds roles
        using (IServiceScope scope = isolated.Services.CreateScope())
        {
            RoleManager<ApplicationRole> roles = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
            await roles.DeleteAsync((await roles.FindByNameAsync(RoleTypes.Member))!);
        }
        string email = $"orphan-{Guid.NewGuid():N}@example.test";

        HttpResponseMessage response = await client.PostAsJsonAsync("/users/register",
            new { email, password = BudgetBuddyFactory.DefaultPassword, enableNotifications = false });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        using IServiceScope check = isolated.Services.CreateScope();
        UserManager<ApplicationUser> users = check.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Null(await users.FindByEmailAsync(email));
    }

    private static async Task<List<string>> ReadErrorCodesAsync(HttpResponseMessage response)
    {
        JsonElement problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        return [.. problem.GetProperty("errors").EnumerateArray().Select(e => e.GetProperty("code").GetString()!)];
    }

    private static async Task<string?> ReadTitleAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString();

    private sealed class ThrowingGetAccountsHandler : IQueryHandler<GetAccountsQuery, GetAccountsResult>
    {
        public const string SecretMessage = "connection string with password=hunter2";

        public Task<Result<GetAccountsResult>> Handle(GetAccountsQuery query, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(SecretMessage);
    }

    /// <summary>Owns a derived factory and its client so both are disposed together.</summary>
    private sealed class WebApplicationFactoryClient(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> derived) : IDisposable
    {
        public HttpClient Client { get; } = derived.CreateClient();

        public void Dispose()
        {
            Client.Dispose();
            derived.Dispose();
        }
    }
}
