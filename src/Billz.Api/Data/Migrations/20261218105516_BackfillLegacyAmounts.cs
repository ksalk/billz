using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billz.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BackfillLegacyAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS "__legacy_amount_backfill" (
                    "bill_id" INTEGER NOT NULL,
                    "due_date" TEXT NULL,
                    "amount" TEXT NULL,
                    "amount_paid" TEXT NULL
                );

                UPDATE "bills"
                SET "amount" = (
                    SELECT "amount" FROM "__legacy_amount_backfill"
                    WHERE "bill_id" = "bills"."id" AND "due_date" IS NULL
                )
                WHERE EXISTS (
                    SELECT 1 FROM "__legacy_amount_backfill"
                    WHERE "bill_id" = "bills"."id" AND "due_date" IS NULL
                );

                UPDATE "bill_occurrences"
                SET "amount_paid" = (
                    SELECT "amount_paid" FROM "__legacy_amount_backfill"
                    WHERE "bill_id" = "bill_occurrences"."bill_id"
                        AND "due_date" = "bill_occurrences"."due_date"
                        AND "due_date" IS NOT NULL
                )
                WHERE EXISTS (
                    SELECT 1 FROM "__legacy_amount_backfill"
                    WHERE "bill_id" = "bill_occurrences"."bill_id"
                        AND "due_date" = "bill_occurrences"."due_date"
                        AND "due_date" IS NOT NULL
                );

                DROP TABLE IF EXISTS "__legacy_amount_backfill";
                """
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
