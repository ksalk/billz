using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Billz.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OptionalTextAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bills_amount_minor",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bill_occurrences_amount_paid_minor",
                table: "bill_occurrences");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bill_occurrences_paid_fields",
                table: "bill_occurrences");

            migrationBuilder.DropColumn(
                name: "amount_minor",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "amount_paid_minor",
                table: "bill_occurrences");

            migrationBuilder.AddColumn<string>(
                name: "amount",
                table: "bills",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "amount_paid",
                table: "bill_occurrences",
                type: "TEXT",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bills_amount",
                table: "bills",
                sql: "amount IS NULL OR (length(trim(amount, char(9) || char(10) || char(13) || ' ')) > 0 AND length(amount) <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bill_occurrences_amount_paid",
                table: "bill_occurrences",
                sql: "amount_paid IS NULL OR (length(trim(amount_paid, char(9) || char(10) || char(13) || ' ')) > 0 AND length(amount_paid) <= 100)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bill_occurrences_paid_fields",
                table: "bill_occurrences",
                sql: "(status = 'paid' AND paid_on IS NOT NULL) OR (status = 'skipped' AND paid_on IS NULL AND amount_paid IS NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bills_amount",
                table: "bills");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bill_occurrences_amount_paid",
                table: "bill_occurrences");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bill_occurrences_paid_fields",
                table: "bill_occurrences");

            migrationBuilder.DropColumn(
                name: "amount",
                table: "bills");

            migrationBuilder.DropColumn(
                name: "amount_paid",
                table: "bill_occurrences");

            migrationBuilder.AddColumn<long>(
                name: "amount_minor",
                table: "bills",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "amount_paid_minor",
                table: "bill_occurrences",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bills_amount_minor",
                table: "bills",
                sql: "amount_minor >= 0 AND amount_minor <= 9999999999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bill_occurrences_amount_paid_minor",
                table: "bill_occurrences",
                sql: "amount_paid_minor IS NULL OR (amount_paid_minor >= 0 AND amount_paid_minor <= 9999999999)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bill_occurrences_paid_fields",
                table: "bill_occurrences",
                sql: "(status = 'paid' AND paid_on IS NOT NULL AND amount_paid_minor IS NOT NULL) OR (status = 'skipped' AND paid_on IS NULL AND amount_paid_minor IS NULL)");
        }
    }
}
