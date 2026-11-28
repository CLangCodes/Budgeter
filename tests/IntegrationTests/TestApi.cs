using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests;

/// <summary>Thin helpers over the public HTTP API so tests read as scenarios.</summary>
internal static class TestApi
{
    /// <summary>A seeded PFCv2 system category (INCOME_SALARY), visible to every user.</summary>
    public static readonly Guid SystemCategoryId = new("70666376-3200-0000-0000-000000000010");

    public static async Task<Guid> CreateAccountAsync(this HttpClient client, string nickName = "Checking")
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/v1/accounts", new
        {
            nickName,
            accountType = "Checking",
            startingBalance = 100m
        });
        return await ReadSuccessAsync<Guid>(response);
    }

    public static Task<HttpResponseMessage> PostTransactionAsync(
        this HttpClient client, Guid accountId, Guid? categoryId = null) =>
        client.PostAsJsonAsync("/v1/transactions", TransactionBody(accountId, categoryId));

    public static async Task<int> CreateTransactionAsync(
        this HttpClient client, Guid accountId, Guid? categoryId = null) =>
        await ReadSuccessAsync<int>(await client.PostTransactionAsync(accountId, categoryId));

    public static object TransactionBody(Guid accountId, Guid? categoryId = null) => new
    {
        transactionType = "Expense",
        accountId,
        description = "Groceries",
        amount = 12.34m,
        date = "2026-11-01",
        categoryId
    };

    public static async Task<Guid> CreateCategoryAsync(this HttpClient client, string name = "Custom")
    {
        HttpResponseMessage response = await client.PostAsJsonAsync("/v1/categories", CategoryBody(name));
        return await ReadSuccessAsync<Guid>(response);
    }

    public static object CategoryBody(string name = "Custom") => new
    {
        categoryGroupName = "MINE",
        categoryName = name,
        description = "A user-defined category"
    };

    public static Task<HttpResponseMessage> PostBudgetItemAsync(
        this HttpClient client, Guid categoryId, Guid? accountId) =>
        client.PostAsJsonAsync("/v1/budgets", BudgetItemBody(categoryId, accountId));

    public static async Task<Guid> CreateBudgetItemAsync(this HttpClient client, Guid categoryId, Guid? accountId) =>
        await ReadSuccessAsync<Guid>(await client.PostBudgetItemAsync(categoryId, accountId));

    public static object BudgetItemBody(Guid categoryId, Guid? accountId) => new
    {
        categoryId,
        accountId,
        budgetItemName = "Rent",
        description = "Monthly rent",
        recurrenceUnit = "Month",
        recurrenceInterval = 1,
        startTrackingDate = "2026-11-01",
        endDate = (string?)null,
        amount = 1000m
    };

    /// <summary>Reads <c>{ "<arrayProperty>": [ { "<idProperty>": ... } ] }</c> into a list of raw ids.</summary>
    public static async Task<List<string>> GetIdsAsync(
        this HttpClient client, string url, string arrayProperty, string idProperty)
    {
        HttpResponseMessage response = await client.GetAsync(url);
        JsonElement body = await ReadSuccessAsync<JsonElement>(response);
        return [.. body.GetProperty(arrayProperty).EnumerateArray()
            .Select(item => item.GetProperty(idProperty).ToString())];
    }

    public static async Task<T> ReadSuccessAsync<T>(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri} failed: " +
                $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
