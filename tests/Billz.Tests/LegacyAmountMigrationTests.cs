using System.Net.Http.Json;
using Billz.Api.Api.Bills;
using Billz.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Billz.Tests;

public class LegacyAmountMigrationTests
{
    [Theory]
    [InlineData("PLN", 350_000, "3500.00")]
    [InlineData("PLN", 1, "0.01")]
    [InlineData("JPY", 1234, "1234")]
    [InlineData("KWD", 1234, "1.234")]
    [InlineData("CLF", 123_450, "12.3450")]
    public void FormatsLegacyMinorUnitsUsingCurrencyDigits(
        string currency,
        long amountMinor,
        string expected
    )
    {
        Assert.Equal(expected, LegacyAmountMigration.FormatMinor(amountMinor, currency));
    }

    [Fact]
    public async Task MigrationPreservesLegacyBillAndPaidAmountsAsText()
    {
        var directory = Path.Combine(
            Path.GetTempPath(),
            $"billz-legacy-tests-{Guid.NewGuid():N}"
        );
        var databasePath = Path.Combine(directory, "billz.db");
        Directory.CreateDirectory(directory);

        try
        {
            var options = new DbContextOptionsBuilder<BillzDbContext>()
                .UseSqlite($"Data Source={databasePath}")
                .Options;

            await using (var legacyDatabase = new BillzDbContext(options))
            {
                var migrator = legacyDatabase.GetService<IMigrator>();
                await migrator.MigrateAsync("20261119000458_InitialCreate");
            }

            await using (var connection = new SqliteConnection($"Data Source={databasePath}"))
            {
                await connection.OpenAsync();
                await using var command = connection.CreateCommand();
                command.CommandText =
                    """
                    INSERT INTO bills
                        (id, name, amount_minor, frequency, interval, start_date, end_date, category, notes, created_at, updated_at)
                    VALUES
                        (1, 'Rent', 350000, 'monthly', 1, '2026-12-01', NULL, 'Home', NULL, 0, 0),
                        (2, 'Gym', 1234, 'monthly', 1, '2026-12-01', NULL, NULL, NULL, 0, 0);
                    INSERT INTO bill_occurrences
                        (bill_id, due_date, status, paid_on, amount_paid_minor, created_at, updated_at)
                    VALUES
                        (1, '2026-12-01', 'paid', '2026-12-02', 349900, 0, 0),
                        (2, '2026-12-01', 'skipped', NULL, NULL, 0, 0);
                    """;
                await command.ExecuteNonQueryAsync();
            }

            using var factory = new BillzWebApplicationFactory { DatabasePath = databasePath };
            var client = factory.CreateClient();

            var bills = await client.GetFromJsonAsync<List<BillResponse>>(
                "/api/bills",
                BillJson.Options
            );
            Assert.NotNull(bills);
            var rent = Assert.Single(bills, item => item.Name == "Rent");
            Assert.Equal("3500.00", rent.Amount);
            var gym = Assert.Single(bills, item => item.Name == "Gym");
            Assert.Equal("12.34", gym.Amount);

            var occurrences = await client.GetFromJsonAsync<List<OccurrenceResponse>>(
                "/api/occurrences?from=2026-12-01&to=2026-12-01",
                BillJson.Options
            );
            Assert.NotNull(occurrences);
            var paid = Assert.Single(occurrences, item => item.BillId == rent.Id);
            Assert.Equal("3499.00", paid.AmountPaid);
            var skipped = Assert.Single(occurrences, item => item.BillId == gym.Id);
            Assert.Null(skipped.AmountPaid);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private sealed record BillResponse(int Id, string Name, string? Amount);

    private sealed record OccurrenceResponse(int BillId, string? AmountPaid);
}
