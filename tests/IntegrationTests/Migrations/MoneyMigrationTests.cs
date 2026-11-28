using Domain.Models;
using Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace IntegrationTests.Migrations;

/// <summary>
/// Stage 4: upgrading a database created before this stage keeps every value. Builds the
/// schema as of the last Stage 2 migration, writes rows exactly as the old code stored them
/// (REAL starting balances, signed TEXT amounts), then applies the remaining migrations.
/// Also runs the read-only audit script against the pre-upgrade data, since that is what
/// operators will run before upgrading.
/// </summary>
public sealed class MoneyMigrationTests : IDisposable
{
    private const string LastMigrationBeforeStage4 = "20261128194019_RefreshTokenSessions";

    private static readonly Guid Owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid AccountA = Guid.Parse("AAAAAAAA-0000-0000-0000-000000000001");
    private static readonly Guid AccountB = Guid.Parse("AAAAAAAA-0000-0000-0000-000000000002");
    private static readonly Guid AccountC = Guid.Parse("AAAAAAAA-0000-0000-0000-000000000003");
    private static readonly Guid AccountD = Guid.Parse("AAAAAAAA-0000-0000-0000-000000000004");

    /// <summary>Seeded by migration 20261107220938_AccountTransactions; owns the demo rows.</summary>
    private static readonly Guid SeededDefaultAccount = Guid.Parse("00000000-0000-0000-0000-000000000001");

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"budget-buddy-migration-{Guid.NewGuid():N}.db");

    [Fact]
    public async Task Upgrade_preserves_balances_and_normalizes_signs()
    {
        await MigrateAsync(LastMigrationBeforeStage4);
        await SeedLegacyRowsAsync();

        await MigrateAsync(target: null);

        await using BBDbContext context = CreateContext();
        Dictionary<Guid, decimal> startingBalances = await context.Accounts
            .ToDictionaryAsync(a => a.AccountId, a => a.StartingBalance);
        Assert.Equal(100.25m, startingBalances[AccountA]);
        Assert.Equal(0.1m, startingBalances[AccountB]);
        Assert.Equal(1234567.89m, startingBalances[AccountC]);
        Assert.Equal(-50.5m, startingBalances[AccountD]);

        // Only this test's rows: earlier migrations also seed demo rows on a "Default Account".
        var transactions = await context.Transactions
            .Where(t => t.AccountId == AccountA)
            .OrderBy(t => t.Id)
            .Select(t => new { t.Description, t.Amount, t.TransactionType })
            .ToListAsync();
        Assert.Equal(
            [
                ("expense-entered-negative", 25.50m, TransactionType.Income),
                ("income-entered-negative", 3m, TransactionType.Income),
                ("income-positive", 40m, TransactionType.Income),
                ("expense-positive", 10m, TransactionType.Expense),
                ("zero", 0m, TransactionType.Expense),
            ],
            transactions.Select(t => (t.Description, t.Amount, t.TransactionType)));

        // The original seed migration's demo rows use 1/2 numbering: type 2 becomes Expense,
        // so every row is valid and that account's balance is exactly what it was before.
        var seeded = await context.Transactions
            .Where(t => t.AccountId == SeededDefaultAccount)
            .OrderBy(t => t.Id)
            .Select(t => new { t.Description, t.TransactionType })
            .ToListAsync();
        Assert.Equal(
            [
                ("Paycheck", TransactionType.Expense),      // stored as 1; left as is
                ("Rent", TransactionType.Expense),          // was 2
                ("Groceries", TransactionType.Expense),     // was 2
                ("Electric Bill", TransactionType.Expense), // was 2
            ],
            seeded.Select(t => (t.Description, t.TransactionType)));
        Assert.All(await context.Transactions.Select(t => t.TransactionType).ToListAsync(),
            type => Assert.True(Enum.IsDefined(type)));
        Account defaultAccount = await context.Accounts.Include(x => x.Transactions)
            .SingleAsync(x => x.AccountId == SeededDefaultAccount);
        Assert.Equal(0m - 2500m - 1200m - 85.42m - 64.10m, defaultAccount.Balance); // same as under the old rule

        // Negative rows keep their effect; positive Income now adds instead of subtracting.
        Account a = await context.Accounts.Include(x => x.Transactions).SingleAsync(x => x.AccountId == AccountA);
        Assert.Equal(100.25m + 25.50m + 3m + 40m - 10m, a.Balance);
    }

    [Fact]
    public async Task Audit_script_previews_the_upgrade()
    {
        await MigrateAsync(LastMigrationBeforeStage4);
        await SeedLegacyRowsAsync();

        string script = File.ReadAllText(FindRepoFile("scripts/stage4-transaction-sign-audit.sql"));
        string sql = string.Join('\n', script.Split('\n').Where(line => !line.TrimStart().StartsWith('.')));

        await using var connection = new SqliteConnection($"Data Source={_path}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await using SqliteDataReader reader = await command.ExecuteReaderAsync();

        var rows = new Dictionary<string, (long Negative, long PositiveIncome, long Zero, long InvalidType, double Old, double New)>();
        while (await reader.ReadAsync())
        {
            rows[reader.GetString(reader.GetOrdinal("NickName"))] = (
                reader.GetInt64(reader.GetOrdinal("NegativeRowsBecomingIncome")),
                reader.GetInt64(reader.GetOrdinal("PositiveIncomeRows")),
                reader.GetInt64(reader.GetOrdinal("ZeroAmountRows")),
                reader.GetInt64(reader.GetOrdinal("InvalidTypeRows")),
                reader.GetDouble(reader.GetOrdinal("OldBalance")),
                reader.GetDouble(reader.GetOrdinal("NewBalance")));
        }

        (long negative, long positiveIncome, long zero, _, double oldBalance, double newBalance) = rows["A"];
        Assert.Equal(2, negative);
        Assert.Equal(1, positiveIncome);
        Assert.Equal(1, zero);
        Assert.Equal(3, rows["Default Account"].InvalidType); // the seeded type-2 demo rows
        Assert.Equal(78.75, oldBalance, precision: 6);   // 100.25 - (-25.5 - 3 + 40 + 10 + 0)
        Assert.Equal(158.75, newBalance, precision: 6);  // 100.25 + 25.5 + 3 + 40 - 10
        // Accounts without transactions are listed too.
        Assert.All(new[] { "B", "C", "D" }, name => Assert.Equal(0, rows[name].Negative));
    }

    private async Task MigrateAsync(string? target)
    {
        await using BBDbContext context = CreateContext();
        await context.GetService<IMigrator>().MigrateAsync(target);
    }

    /// <summary>Rows as the pre-Stage-4 code wrote them: REAL balances, signed decimal TEXT amounts.</summary>
    private async Task SeedLegacyRowsAsync()
    {
        await using var connection = new SqliteConnection($"Data Source={_path}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT INTO "Accounts" ("AccountId", "AccountType", "CreatedAt", "NickName", "OwnerId", "StartingBalance", "UpdatedAt") VALUES
                ('{AccountA}', 'Checking', '2026-01-01', 'A', '{Owner}', 100.25, '2026-01-01'),
                ('{AccountB}', 'Savings',  '2026-01-01', 'B', '{Owner}', 0.1, '2026-01-01'),
                ('{AccountC}', 'Savings',  '2026-01-01', 'C', '{Owner}', 1234567.89, '2026-01-01'),
                ('{AccountD}', 'Cash',     '2026-01-01', 'D', '{Owner}', -50.5, '2026-01-01');
            INSERT INTO "Transactions" ("AccountId", "Amount", "CategoryId", "Date", "Description", "OwnerId", "TransactionTypeId") VALUES
                ('{AccountA}', '-25.50', NULL, '2026-01-02', 'expense-entered-negative', '{Owner}', 1),
                ('{AccountA}', '-3',     NULL, '2026-01-03', 'income-entered-negative',  '{Owner}', 0),
                ('{AccountA}', '40',     NULL, '2026-01-04', 'income-positive',          '{Owner}', 0),
                ('{AccountA}', '10',     NULL, '2026-01-05', 'expense-positive',         '{Owner}', 1),
                ('{AccountA}', '0',      NULL, '2026-01-06', 'zero',                     '{Owner}', 1);
            """.ToUpperInvariantGuids();
        await command.ExecuteNonQueryAsync();
    }

    private BBDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<BBDbContext>().UseSqlite($"Data Source={_path}").Options);

    private static string FindRepoFile(string relative)
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, relative);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        throw new FileNotFoundException($"Could not find {relative} above {AppContext.BaseDirectory}");
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        try { File.Delete(_path); } catch (IOException) { /* best effort */ }
    }
}

internal static class GuidSqlExtensions
{
    /// <summary>EF stores Guids as uppercase TEXT; match that so lookups by Guid find the rows.</summary>
    public static string ToUpperInvariantGuids(this string sql) =>
        System.Text.RegularExpressions.Regex.Replace(
            sql,
            "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}",
            m => m.Value.ToUpperInvariant());
}
