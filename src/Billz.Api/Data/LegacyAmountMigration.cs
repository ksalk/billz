using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;

namespace Billz.Api.Data;

internal static class LegacyAmountMigration
{
    private static readonly HashSet<string> ZeroDecimalCurrencies =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "BIF",
            "CLP",
            "DJF",
            "GNF",
            "ISK",
            "JPY",
            "KMF",
            "KRW",
            "PYG",
            "RWF",
            "UGX",
            "UYI",
            "VND",
            "VUV",
            "XAF",
            "XOF",
            "XPF",
        };

    private static readonly HashSet<string> ThreeDecimalCurrencies =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "BHD",
            "IQD",
            "JOD",
            "KWD",
            "LYD",
            "OMR",
            "TND",
        };

    private static readonly HashSet<string> FourDecimalCurrencies =
        new(StringComparer.OrdinalIgnoreCase) { "CLF", "UYW" };

    public static async Task PrepareBackfillAsync(BillzDbContext database, string currency)
    {
        var connection = database.Database.GetDbConnection();
        var shouldClose = connection.State != ConnectionState.Open;

        if (shouldClose)
        {
            await connection.OpenAsync();
        }

        try
        {
            if (!await HasLegacyAmountColumnsAsync(connection))
            {
                return;
            }

            var bills = new List<(long Id, long AmountMinor)>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = "SELECT id, amount_minor FROM bills";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    bills.Add((reader.GetInt64(0), reader.GetInt64(1)));
                }
            }

            var occurrences = new List<(long BillId, string DueDate, long AmountMinor)>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText =
                    "SELECT bill_id, due_date, amount_paid_minor "
                    + "FROM bill_occurrences WHERE amount_paid_minor IS NOT NULL";
                await using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    occurrences.Add(
                        (
                            reader.GetInt64(0),
                            Convert.ToString(reader.GetValue(1), CultureInfo.InvariantCulture)!,
                            reader.GetInt64(2)
                        )
                    );
                }
            }

            await using var transaction = await connection.BeginTransactionAsync();
            await ExecuteAsync(
                connection,
                transaction,
                "DROP TABLE IF EXISTS __legacy_amount_backfill"
            );
            await ExecuteAsync(
                connection,
                transaction,
                """
                CREATE TABLE __legacy_amount_backfill (
                    bill_id INTEGER NOT NULL,
                    due_date TEXT NULL,
                    amount TEXT NULL,
                    amount_paid TEXT NULL
                )
                """
            );

            await using (var insertBill = connection.CreateCommand())
            {
                insertBill.Transaction = transaction;
                insertBill.CommandText =
                    "INSERT INTO __legacy_amount_backfill (bill_id, due_date, amount, amount_paid) "
                    + "VALUES ($billId, NULL, $amount, NULL)";
                var billId = insertBill.CreateParameter();
                billId.ParameterName = "$billId";
                billId.DbType = DbType.Int64;
                insertBill.Parameters.Add(billId);
                var amount = insertBill.CreateParameter();
                amount.ParameterName = "$amount";
                amount.DbType = DbType.String;
                insertBill.Parameters.Add(amount);

                foreach (var (id, amountMinor) in bills)
                {
                    billId.Value = id;
                    amount.Value = FormatMinor(amountMinor, currency);
                    await insertBill.ExecuteNonQueryAsync();
                }
            }

            await using (var insertOccurrence = connection.CreateCommand())
            {
                insertOccurrence.Transaction = transaction;
                insertOccurrence.CommandText =
                    "INSERT INTO __legacy_amount_backfill (bill_id, due_date, amount, amount_paid) "
                    + "VALUES ($billId, $dueDate, NULL, $amountPaid)";
                var billId = insertOccurrence.CreateParameter();
                billId.ParameterName = "$billId";
                billId.DbType = DbType.Int64;
                insertOccurrence.Parameters.Add(billId);
                var dueDate = insertOccurrence.CreateParameter();
                dueDate.ParameterName = "$dueDate";
                dueDate.DbType = DbType.String;
                insertOccurrence.Parameters.Add(dueDate);
                var amountPaid = insertOccurrence.CreateParameter();
                amountPaid.ParameterName = "$amountPaid";
                amountPaid.DbType = DbType.String;
                insertOccurrence.Parameters.Add(amountPaid);

                foreach (var (id, date, amountMinor) in occurrences)
                {
                    billId.Value = id;
                    dueDate.Value = date;
                    amountPaid.Value = FormatMinor(amountMinor, currency);
                    await insertOccurrence.ExecuteNonQueryAsync();
                }
            }

            await transaction.CommitAsync();
        }
        finally
        {
            if (shouldClose)
            {
                await connection.CloseAsync();
            }
        }
    }

    public static int CurrencyFractionDigits(string currency)
    {
        if (ZeroDecimalCurrencies.Contains(currency))
        {
            return 0;
        }

        if (ThreeDecimalCurrencies.Contains(currency))
        {
            return 3;
        }

        return FourDecimalCurrencies.Contains(currency) ? 4 : 2;
    }

    public static string FormatMinor(long amountMinor, string currency)
    {
        var digits = CurrencyFractionDigits(currency);

        if (digits == 0)
        {
            return amountMinor.ToString(CultureInfo.InvariantCulture);
        }

        var factor = 1L;
        for (var index = 0; index < digits; index++)
        {
            factor *= 10;
        }

        var whole = amountMinor / factor;
        var fraction = (amountMinor % factor).ToString(
            $"D{digits}",
            CultureInfo.InvariantCulture
        );

        return $"{whole.ToString(CultureInfo.InvariantCulture)}.{fraction}";
    }

    private static async Task<bool> HasLegacyAmountColumnsAsync(
        System.Data.Common.DbConnection connection
    )
    {
        var hasBillAmount = false;
        var hasPaidAmount = false;

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"bills\")";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (string.Equals(reader.GetString(1), "amount_minor", StringComparison.Ordinal))
                {
                    hasBillAmount = true;
                }
            }
        }

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"bill_occurrences\")";
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                if (
                    string.Equals(
                        reader.GetString(1),
                        "amount_paid_minor",
                        StringComparison.Ordinal
                    )
                )
                {
                    hasPaidAmount = true;
                }
            }
        }

        return hasBillAmount && hasPaidAmount;
    }

    private static async Task ExecuteAsync(
        System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction,
        string sql
    )
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
