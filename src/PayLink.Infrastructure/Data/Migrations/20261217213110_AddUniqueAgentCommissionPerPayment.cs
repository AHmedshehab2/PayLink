using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PayLink.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueAgentCommissionPerPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_promotions_biller_id",
                table: "promotions");

            migrationBuilder.DropIndex(
                name: "IX_ledger_entries_payment_id",
                table: "ledger_entries");

            migrationBuilder.CreateIndex(
                name: "IX_promotions_biller_id_is_active",
                table: "promotions",
                columns: new[] { "biller_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_ledger_entries_payment_id",
                table: "ledger_entries",
                column: "payment_id",
                unique: true,
                filter: "\"payment_id\" IS NOT NULL AND \"entry_type\" = 'Commission'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_promotions_biller_id_is_active",
                table: "promotions");

            migrationBuilder.DropIndex(
                name: "IX_ledger_entries_payment_id",
                table: "ledger_entries");

            migrationBuilder.CreateIndex(
                name: "IX_promotions_biller_id",
                table: "promotions",
                column: "biller_id");

            migrationBuilder.CreateIndex(
                name: "IX_ledger_entries_payment_id",
                table: "ledger_entries",
                column: "payment_id");
        }
    }
}
