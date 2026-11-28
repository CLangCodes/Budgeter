-- Read-only preview of the TransactionSignNormalization migration.
-- Run against a COPY of the database BEFORE upgrading, e.g.:
--   sqlite3 budget-buddy-copy.db < scripts/stage4-transaction-sign-audit.sql
--
-- Per account:
--   NegativeRowsBecomingIncome  rows rewritten to a positive Income amount (balance effect unchanged)
--   PositiveIncomeRows          rows whose balance effect flips from subtracting to adding
--   ZeroAmountRows              rows left as is; they must get a positive amount when next edited
--   InvalidTypeRows             rows whose TransactionTypeId is neither 0 (Income) nor 1 (Expense);
--                               the original seed migration wrote 2 for its demo expenses
--   OldBalance / NewBalance     balance under the old rule and the new one
--                               (REAL arithmetic, for preview only)
.headers on
.mode column
SELECT
    a."AccountId",
    a."NickName",
    COUNT(t."Id")                                                         AS "Transactions",
    COALESCE(SUM(t."Amount" LIKE '-%'), 0)                                AS "NegativeRowsBecomingIncome",
    COALESCE(SUM(t."Amount" NOT LIKE '-%' AND t."TransactionTypeId" = 0
                 AND CAST(t."Amount" AS REAL) > 0), 0)                    AS "PositiveIncomeRows",
    COALESCE(SUM(CAST(t."Amount" AS REAL) = 0), 0)                        AS "ZeroAmountRows",
    COALESCE(SUM(t."TransactionTypeId" NOT IN (0, 1)), 0)                 AS "InvalidTypeRows",
    a."StartingBalance" - COALESCE(SUM(CAST(t."Amount" AS REAL)), 0)      AS "OldBalance",
    a."StartingBalance" + COALESCE(SUM(
        CASE
            WHEN t."Amount" LIKE '-%'        THEN -CAST(t."Amount" AS REAL)  -- becomes +|Amount| Income
            WHEN t."TransactionTypeId" = 0   THEN  CAST(t."Amount" AS REAL)  -- Income adds
            ELSE                                  -CAST(t."Amount" AS REAL)  -- Expense subtracts
        END), 0)                                                          AS "NewBalance"
FROM "Accounts" a
LEFT JOIN "Transactions" t ON t."AccountId" = a."AccountId"
GROUP BY a."AccountId", a."NickName", a."StartingBalance"
ORDER BY a."NickName";
