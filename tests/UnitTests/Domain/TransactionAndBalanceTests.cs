using Domain.Models;

namespace UnitTests.Domain;

/// <summary>Stage 4: Amount is positive, TransactionType gives the direction, balances follow.</summary>
public sealed class TransactionAndBalanceTests
{
    private static readonly DateOnly Day = new(2026, 6, 15);

    private static Transaction Tx(TransactionType type, decimal amount, DateOnly? date = null) =>
        Transaction.Create(Guid.NewGuid(), type, Guid.NewGuid(), "t", amount, date ?? Day, null).Value;

    [Theory]
    [InlineData(TransactionType.Income, 40, 40)]
    [InlineData(TransactionType.Expense, 40, -40)]
    public void SignedAmount_follows_the_type(TransactionType type, decimal amount, decimal expected)
    {
        Assert.Equal(expected, Tx(type, amount).SignedAmount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.01)]
    [InlineData(-25)]
    public void Create_rejects_non_positive_amounts(decimal amount)
    {
        var result = Transaction.Create(Guid.NewGuid(), TransactionType.Expense, Guid.NewGuid(), "t", amount, Day, null);

        Assert.True(result.IsFailure);
        Assert.Equal(TransactionErrors.NonPositiveAmount, result.Error);
    }

    [Fact]
    public void Create_rejects_undefined_transaction_types()
    {
        var result = Transaction.Create(Guid.NewGuid(), (TransactionType)5, Guid.NewGuid(), "t", 10m, Day, null);

        Assert.True(result.IsFailure);
        Assert.Equal("Transactions.InvalidType", result.Error.Code);
    }

    [Fact]
    public void Update_validates_and_leaves_the_transaction_unchanged_on_failure()
    {
        Transaction transaction = Tx(TransactionType.Expense, 10m);

        var result = transaction.Update(TransactionType.Income, Guid.NewGuid(), "changed", 0m, Day, null);

        Assert.True(result.IsFailure);
        Assert.Equal(TransactionType.Expense, transaction.TransactionType);
        Assert.Equal(10m, transaction.Amount);
    }

    [Fact]
    public void Balance_adds_income_and_subtracts_expenses()
    {
        Account account = Account.Create(Guid.NewGuid(), "Checking", AccountType.Checking, 100m, Day);
        account.Transactions.Add(Tx(TransactionType.Expense, 12.34m));
        account.Transactions.Add(Tx(TransactionType.Income, 50m));
        account.Transactions.Add(Tx(TransactionType.Expense, 0.66m));

        Assert.Equal(137m, account.Balance);
    }

    [Fact]
    public void Balance_is_exact_for_decimal_amounts()
    {
        Account account = Account.Create(Guid.NewGuid(), "Checking", AccountType.Checking, 0.1m, Day);
        account.Transactions.Add(Tx(TransactionType.Income, 0.2m));

        Assert.Equal(0.3m, account.Balance); // 0.1 + 0.2 != 0.3 in floating point
    }

    [Fact]
    public void BalanceAsOf_ignores_later_transactions()
    {
        Account account = Account.Create(Guid.NewGuid(), "Checking", AccountType.Checking, 100m, Day);
        account.Transactions.Add(Tx(TransactionType.Expense, 10m, Day.AddDays(-1)));
        account.Transactions.Add(Tx(TransactionType.Expense, 20m, Day));
        account.Transactions.Add(Tx(TransactionType.Expense, 40m, Day.AddDays(1)));

        Assert.Equal(70m, account.BalanceAsOf(Day));
        Assert.Equal(30m, account.Balance);
    }
}
