using SharedKernel;

namespace Domain.Models;

public enum TransactionType { Income = 0, Expense = 1 }

/// <summary>
/// In the end, it's all just money moving.
/// <para>
/// <see cref="Amount"/> is always positive; <see cref="TransactionType"/> says which way the
/// money moved. Use <see cref="SignedAmount"/> for any arithmetic on balances.
/// </para>
/// </summary>
public class Transaction : Entity
{
    public int Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public Guid? AccountId { get; private set; }
    public TransactionType TransactionType { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public DateOnly Date { get; private set; }
    public Guid? CategoryId { get; private set; }
    public Category? Category { get; private set; }

    /// <summary>The effect on the account balance: positive for Income, negative for Expense.</summary>
    public decimal SignedAmount => TransactionType == TransactionType.Income ? Amount : -Amount;

    public static Result<Transaction> Create(
        Guid ownerId,
        TransactionType transactionType,
        Guid accountId,
        string description,
        decimal amount,
        DateOnly date,
        Guid? categoryId)
    {
        Result valid = Validate(transactionType, amount);
        if (valid.IsFailure)
        {
            return Result.Failure<Transaction>(valid.Error);
        }

        return new Transaction
        {
            OwnerId = ownerId,
            TransactionType = transactionType,
            AccountId = accountId,
            Description = description,
            Amount = amount,
            Date = date,
            CategoryId = categoryId,
        };
    }

    public Result Update(
        TransactionType transactionType,
        Guid accountId,
        string description,
        decimal amount,
        DateOnly date,
        Guid? categoryId)
    {
        Result valid = Validate(transactionType, amount);
        if (valid.IsFailure)
        {
            return valid;
        }

        TransactionType = transactionType;
        AccountId = accountId;
        Description = description;
        Amount = amount;
        Date = date;
        CategoryId = categoryId;
        return Result.Success();
    }

    private static Result Validate(TransactionType transactionType, decimal amount)
    {
        if (!Enum.IsDefined(transactionType))
        {
            return Result.Failure(TransactionErrors.InvalidType(transactionType));
        }
        if (amount <= 0)
        {
            return Result.Failure(TransactionErrors.NonPositiveAmount);
        }
        return Result.Success();
    }
}

public static class TransactionErrors
{
    public static Error NotFound(int transactionId) => Error.NotFound(
        "Transactions.NotFound",
        $"The transaction with the Id = '{transactionId}' was not found");

    public static readonly Error NonPositiveAmount = Error.Problem(
        "Transactions.NonPositiveAmount",
        "Amount must be greater than zero. Use TransactionType to say whether money came in (Income) or went out (Expense).");

    public static Error InvalidType(TransactionType transactionType) => Error.Problem(
        "Transactions.InvalidType",
        $"'{(int)transactionType}' is not a valid TransactionType.");
}
