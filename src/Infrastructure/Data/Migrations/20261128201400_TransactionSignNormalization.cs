using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class TransactionSignNormalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // New rule: Amount is always positive and TransactionType gives the direction.
            //
            // Under the old balance formula (StartingBalance - Sum(Amount)) a negative amount
            // was money coming in, whatever its type. So every negative row becomes a positive
            // Income row; its effect on the balance is unchanged.
            //
            // Positive Income rows are left as they are. The old formula subtracted them, which
            // was the bug; the new formula adds them, so those accounts' balances change.
            // Preview the effect with scripts/stage4-transaction-sign-audit.sql before upgrading.
            //
            // Amount is stored as decimal TEXT, so the sign is removed as text (exact; no
            // floating-point round trip). TransactionTypeId 0 = Income.
            migrationBuilder.Sql("""
                UPDATE "Transactions"
                SET "Amount" = substr("Amount", 2),
                    "TransactionTypeId" = 0
                WHERE "Amount" LIKE '-%';
                """);

            // The original seed migration (20261021022843_Transactions) numbered its demo rows
            // 1 = Income, 2 = Expense, while the code has always meant 0 = Income, 1 = Expense.
            // Any remaining type outside 0/1 (in practice the seeded Rent, Groceries and
            // Electric Bill, type 2) becomes Expense. The old formula already subtracted these
            // rows, so balances are unchanged; they simply become valid. The seeded "Paycheck"
            // keeps its stored type 1 (Expense) and can be edited to Income through the API.
            // Runs after the sign fix, so negative rows have already become Income.
            migrationBuilder.Sql("""
                UPDATE "Transactions"
                SET "TransactionTypeId" = 1
                WHERE "TransactionTypeId" NOT IN (0, 1);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Not reversible: after Up, a former negative row is indistinguishable from an
            // Income row that was entered positive. Rolling back leaves amounts positive,
            // which the old code reads with the old (buggy) sign rule. Restore from a backup
            // if the original signs are needed.
        }
    }
}
