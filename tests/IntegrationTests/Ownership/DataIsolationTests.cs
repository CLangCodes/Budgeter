using System.Net;
using System.Net.Http.Json;

namespace IntegrationTests.Ownership;

/// <summary>
/// Stage 1: every user's financial data is private. Another user's rows must behave
/// exactly as if they did not exist: 404 on direct access, absent from lists, and
/// unusable as a reference when creating or updating.
/// </summary>
public sealed class DataIsolationTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    [Fact]
    public async Task Accounts_of_another_user_are_invisible_and_untouchable()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid accountId = await owner.Client.CreateAccountAsync();
        HttpClient b = intruder.Client;

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/v1/accounts/{accountId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/v1/accounts/{accountId}/balance")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/accounts/{accountId}",
            new { nickName = "Pwned", accountType = "Savings", startingBalance = 0m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/accounts/{accountId}/balance",
            new { updatedStartingBalance = 0m })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/v1/accounts/{accountId}")).StatusCode);
        Assert.DoesNotContain(accountId.ToString(), await b.GetIdsAsync("/v1/accounts", "accounts", "accountId"));

        // The owner's data is unchanged and still theirs.
        Assert.Contains(accountId.ToString(), await owner.Client.GetIdsAsync("/v1/accounts", "accounts", "accountId"));
        Assert.Equal(HttpStatusCode.OK, (await owner.Client.GetAsync($"/v1/accounts/{accountId}")).StatusCode);
    }

    [Fact]
    public async Task Transactions_of_another_user_are_invisible_and_untouchable()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid accountId = await owner.Client.CreateAccountAsync();
        int transactionId = await owner.Client.CreateTransactionAsync(accountId);
        HttpClient b = intruder.Client;
        Guid intruderAccount = await b.CreateAccountAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/v1/transactions/{transactionId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/transactions/{transactionId}",
            TestApi.TransactionBody(intruderAccount))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/v1/transactions/{transactionId}")).StatusCode);
        Assert.DoesNotContain(transactionId.ToString(),
            await b.GetIdsAsync("/v1/transactions", "transactionDetails", "id"));
        Assert.Empty(await b.GetIdsAsync($"/v1/transactions?accountId={accountId}", "transactionDetails", "id"));

        Assert.Equal(HttpStatusCode.OK, (await owner.Client.GetAsync($"/v1/transactions/{transactionId}")).StatusCode);
    }

    [Fact]
    public async Task Budget_items_of_another_user_are_invisible_and_untouchable()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid accountId = await owner.Client.CreateAccountAsync();
        Guid budgetItemId = await owner.Client.CreateBudgetItemAsync(TestApi.SystemCategoryId, accountId);
        HttpClient b = intruder.Client;

        // Current route shape is /{budgetItemId}/{accountId}; Stage 5 fixes it to /{budgetItemId}.
        Assert.Equal(HttpStatusCode.NotFound,
            (await b.GetAsync($"/v1/budgets/{budgetItemId}/{accountId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/budgets/{budgetItemId}",
            TestApi.BudgetItemBody(TestApi.SystemCategoryId, accountId: null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/v1/budgets/{budgetItemId}")).StatusCode);
        Assert.DoesNotContain(budgetItemId.ToString(),
            await b.GetIdsAsync("/v1/budgets", "budgetItems", "budgetItemId"));

        Assert.Equal(HttpStatusCode.OK,
            (await owner.Client.GetAsync($"/v1/budgets/{budgetItemId}/{accountId}")).StatusCode);
    }

    [Fact]
    public async Task Custom_categories_are_private_while_system_categories_are_shared()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid categoryId = await owner.Client.CreateCategoryAsync();
        HttpClient b = intruder.Client;

        List<string> visibleToIntruder = await b.GetIdsAsync("/v1/categories/", "categories", "categoryId");
        Assert.DoesNotContain(categoryId.ToString(), visibleToIntruder);
        Assert.Contains(TestApi.SystemCategoryId.ToString(), visibleToIntruder);
        Assert.Equal(127, visibleToIntruder.Count); // exactly the seeded PFCv2 set

        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/v1/categories/{categoryId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/categories/{categoryId}",
            TestApi.CategoryBody("Pwned"))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.DeleteAsync($"/v1/categories/{categoryId}")).StatusCode);

        List<string> visibleToOwner = await owner.Client.GetIdsAsync("/v1/categories/", "categories", "categoryId");
        Assert.Contains(categoryId.ToString(), visibleToOwner);
        Assert.Contains(TestApi.SystemCategoryId.ToString(), visibleToOwner);
    }

    [Fact]
    public async Task System_categories_remain_read_only_for_everyone()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();

        HttpResponseMessage update = await user.Client.PutAsJsonAsync(
            $"/v1/categories/{TestApi.SystemCategoryId}", TestApi.CategoryBody("Renamed"));
        HttpResponseMessage delete = await user.Client.DeleteAsync($"/v1/categories/{TestApi.SystemCategoryId}");

        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, delete.StatusCode);
    }

    [Fact]
    public async Task Another_users_account_or_category_cannot_be_referenced()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid ownerAccount = await owner.Client.CreateAccountAsync();
        Guid ownerCategory = await owner.Client.CreateCategoryAsync();
        HttpClient b = intruder.Client;
        Guid intruderAccount = await b.CreateAccountAsync();
        int intruderTransaction = await b.CreateTransactionAsync(intruderAccount);
        Guid intruderBudgetItem = await b.CreateBudgetItemAsync(TestApi.SystemCategoryId, intruderAccount);

        // Creating against someone else's account or category.
        Assert.Equal(HttpStatusCode.NotFound, (await b.PostTransactionAsync(ownerAccount)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PostTransactionAsync(intruderAccount, ownerCategory)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PostBudgetItemAsync(TestApi.SystemCategoryId, ownerAccount)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PostBudgetItemAsync(ownerCategory, intruderAccount)).StatusCode);

        // Moving one's own rows onto someone else's account or category.
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/transactions/{intruderTransaction}",
            TestApi.TransactionBody(ownerAccount))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/transactions/{intruderTransaction}",
            TestApi.TransactionBody(intruderAccount, ownerCategory))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.PutAsJsonAsync($"/v1/budgets/{intruderBudgetItem}",
            TestApi.BudgetItemBody(TestApi.SystemCategoryId, ownerAccount))).StatusCode);

        // The owner's account gained nothing.
        Assert.Empty(await owner.Client.GetIdsAsync(
            $"/v1/transactions?accountId={ownerAccount}", "transactionDetails", "id"));
    }

    [Fact]
    public async Task Analysis_of_another_users_account_is_not_found()
    {
        AuthenticatedClient owner = await factory.RegisterAndLoginAsync();
        AuthenticatedClient intruder = await factory.RegisterAndLoginAsync();
        Guid accountId = await owner.Client.CreateAccountAsync();

        Assert.Equal(HttpStatusCode.NotFound,
            (await intruder.Client.GetAsync($"/v1/analysis/{accountId}/categorical-spending")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await intruder.Client.GetAsync($"/v1/analysis/{accountId}/spending-forecast")).StatusCode);
    }
}
