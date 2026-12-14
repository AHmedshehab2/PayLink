using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using PayLink.Infrastructure.Data;

#nullable disable

namespace PayLink.Infrastructure.Data.Migrations;

[DbContext(typeof(PayLinkDbContext))]
[Migration("202612140001_InitialPayments")]
public sealed class InitialPayments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Payments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "char(36)", nullable: false),
                CustomerId = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                IdempotencyKey = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                BillerCode = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                BillAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Fee = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                FailureReason = table.Column<string>(type: "varchar(512)", maxLength: 512, nullable: true),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                UpdatedAt = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Payments", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_Payments_CustomerId_IdempotencyKey",
            table: "Payments",
            columns: new[] { "CustomerId", "IdempotencyKey" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable(name: "Payments");
}
