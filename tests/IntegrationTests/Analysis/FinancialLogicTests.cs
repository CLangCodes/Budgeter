using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests.Analysis;

/// <summary>
/// Stage 4: balances, categorical spending and forecasts give correct numbers.
/// Dates are relative to the server's "today" (UTC), as the API computes them.
/// </summary>
public sealed class FinancialLogicTests(BudgetBuddyFactory factory) : IClassFixture<BudgetBuddyFactory>
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    [Fact]
    public async Task Balance_adds_income_and_subtracts_expenses()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync(); // starting balance 100
        await user.Client.CreateTransactionAsync(account, type: "Expense", amount: 12.34m);
        await user.Client.CreateTransactionAsync(account, type: "Income", amount: 50m);

        JsonElement balance = await TestApi.ReadSuccessAsync<JsonElement>(
            await user.Client.GetAsync($"/v1/accounts/{account}/balance"));

        Assert.Equal(137.66m, balance.GetProperty("balance").GetDecimal());
    }

    [Fact]
    public async Task Balance_is_as_of_today_and_matches_the_forecast_start()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync(); // starting balance 100
        await user.Client.CreateTransactionAsync(account, amount: 10m, date: Today);             // counts
        await user.Client.CreateTransactionAsync(account, amount: 30m, date: Today.AddDays(1));  // scheduled: not yet

        JsonElement balance = await TestApi.ReadSuccessAsync<JsonElement>(
            await user.Client.GetAsync($"/v1/accounts/{account}/balance"));
        List<(int Day, decimal Spending, decimal Balance)> forecast = await GetForecastAsync(user, account, query: "");

        Assert.Equal(90m, balance.GetProperty("balance").GetDecimal());
        Assert.Equal((0, 0m, 90m), forecast[0]);   // forecast starts from the same figure
        Assert.Equal((1, 30m, 60m), forecast[1]);  // and applies the scheduled expense tomorrow
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task Non_positive_transaction_amounts_are_rejected(decimal amount)
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();
        int existing = await user.Client.CreateTransactionAsync(account);

        HttpResponseMessage create = await user.Client.PostTransactionAsync(account, amount: amount);
        HttpResponseMessage update = await user.Client.PutAsJsonAsync(
            $"/v1/transactions/{existing}", TestApi.TransactionBody(account, amount: amount));

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
    }

    [Fact]
    public async Task Undefined_numeric_transaction_type_is_rejected()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();

        HttpResponseMessage response = await user.Client.PostTransactionAsync(account, type: 5);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Categorical_spending_totals_expenses_by_category()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();
        Guid groceries = await user.Client.CreateCategoryAsync("Groceries");
        Guid twin = await user.Client.CreateCategoryAsync("Groceries"); // same name, different category
        DateOnly inRange = Today.AddDays(-3);
        await user.Client.CreateTransactionAsync(account, groceries, amount: 10m, date: inRange);
        await user.Client.CreateTransactionAsync(account, groceries, amount: 15.5m, date: inRange);
        await user.Client.CreateTransactionAsync(account, twin, amount: 4m, date: inRange);
        await user.Client.CreateTransactionAsync(account, categoryId: null, amount: 5m, date: inRange);
        await user.Client.CreateTransactionAsync(account, groceries, type: "Income", amount: 100m, date: inRange); // not spending
        await user.Client.CreateTransactionAsync(account, groceries, amount: 999m, date: Today.AddDays(-60)); // out of range

        HttpResponseMessage response = await user.Client.GetAsync($"/v1/analysis/{account}/categorical-spending");

        JsonElement body = await TestApi.ReadSuccessAsync<JsonElement>(response);
        var rows = body.GetProperty("spendingByCategory").EnumerateArray()
            .Select(r => (
                Id: r.GetProperty("categoryId").ValueKind == JsonValueKind.Null ? (Guid?)null : r.GetProperty("categoryId").GetGuid(),
                Name: r.GetProperty("categoryName").GetString(),
                Total: r.GetProperty("totalAmount").GetDecimal()))
            .ToList();
        Assert.Equal(
            [(groceries, "Groceries", 25.5m), (null, "Uncategorized", 5m), (twin, "Groceries", 4m)],
            rows);
    }

    [Fact]
    public async Task Categorical_spending_rejects_end_before_start()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();

        HttpResponseMessage response = await user.Client.GetAsync(
            $"/v1/analysis/{account}/categorical-spending?startDate={Today:yyyy-MM-dd}&endDate={Today.AddDays(-1):yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Forecast_projects_forward_from_today_without_double_counting()
    {
        (AuthenticatedClient user, Guid account) = await SeedForecastAccountAsync();

        List<(int Day, decimal Spending, decimal Balance)> rows = await GetForecastAsync(user, account, query: "");

        Assert.Equal(
            [
                (0, 0m, 900m),      // starting balance: 1000 - 100 already spent; future rows not yet counted
                (3, 50m, 850m),     // future-dated expense
                (7, 25m, 825m),     // weekly budget item (past occurrences are not re-applied)
                (10, -20m, 845m),   // future-dated income
                (14, 25m, 820m),
                (21, 25m, 795m),
                (28, 25m, 770m),
            ],
            rows);
    }

    [Fact]
    public async Task Forecast_starting_in_the_future_carries_the_balance_forward()
    {
        (AuthenticatedClient user, Guid account) = await SeedForecastAccountAsync();

        List<(int Day, decimal Spending, decimal Balance)> rows = await GetForecastAsync(user, account,
            $"?startDate={Today.AddDays(10):yyyy-MM-dd}&endDate={Today.AddDays(20):yyyy-MM-dd}");

        Assert.Equal(
            [
                (10, 0m, 825m),     // days 3 and 7 applied silently before the window
                (10, -20m, 845m),
                (14, 25m, 820m),
            ],
            rows);
    }

    [Theory]
    [InlineData(0, -1)]      // end before start
    [InlineData(-30, -1)]    // entirely in the past
    [InlineData(0, 2000)]    // longer than five years
    public async Task Forecast_rejects_invalid_ranges(int startOffset, int endOffset)
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();

        HttpResponseMessage response = await user.Client.GetAsync(
            $"/v1/analysis/{account}/spending-forecast?startDate={Today.AddDays(startOffset):yyyy-MM-dd}&endDate={Today.AddDays(endOffset):yyyy-MM-dd}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Budget_item_with_out_of_range_recurrence_is_rejected()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();

        HttpResponseMessage hugeInterval = await user.Client.PostBudgetItemAsync(
            TestApi.SystemCategoryId, account, "Day", 1001, Today, 10m);
        HttpResponseMessage ancientStart = await user.Client.PostBudgetItemAsync(
            TestApi.SystemCategoryId, account, "Day", 1, new DateOnly(1800, 1, 1), 10m);

        Assert.Equal(HttpStatusCode.BadRequest, hugeInterval.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ancientStart.StatusCode);
    }

    /// <summary>
    /// Starting balance 1000 (set explicitly), a past expense of 100, a future expense of 50
    /// on day +3, a future income of 20 on day +10, and a weekly 25 budget item anchored two
    /// weeks ago (so it falls due on days +7, +14, +21, +28).
    /// </summary>
    private async Task<(AuthenticatedClient, Guid)> SeedForecastAccountAsync()
    {
        AuthenticatedClient user = await factory.RegisterAndLoginAsync();
        Guid account = await user.Client.CreateAccountAsync();
        HttpResponseMessage setBalance = await user.Client.PutAsJsonAsync(
            $"/v1/accounts/{account}/balance", new { updatedStartingBalance = 1000m });
        Assert.Equal(HttpStatusCode.NoContent, setBalance.StatusCode);
        await user.Client.CreateTransactionAsync(account, amount: 100m, date: Today.AddDays(-5));
        await user.Client.CreateTransactionAsync(account, amount: 50m, date: Today.AddDays(3));
        await user.Client.CreateTransactionAsync(account, type: "Income", amount: 20m, date: Today.AddDays(10));
        await TestApi.ReadSuccessAsync<Guid>(await user.Client.PostBudgetItemAsync(
            TestApi.SystemCategoryId, account, "Week", 1, Today.AddDays(-14), 25m, "Allowance"));
        return (user, account);
    }

    private static async Task<List<(int Day, decimal Spending, decimal Balance)>> GetForecastAsync(
        AuthenticatedClient user, Guid account, string query)
    {
        JsonElement body = await TestApi.ReadSuccessAsync<JsonElement>(
            await user.Client.GetAsync($"/v1/analysis/{account}/spending-forecast{query}"));
        return [.. body.GetProperty("forecasts").EnumerateArray().Select(r => (
            DateOnly.Parse(r.GetProperty("forecastDate").GetString()!).DayNumber - Today.DayNumber,
            r.GetProperty("forecastedSpending").GetDecimal(),
            r.GetProperty("newBalance").GetDecimal()))];
    }
}
