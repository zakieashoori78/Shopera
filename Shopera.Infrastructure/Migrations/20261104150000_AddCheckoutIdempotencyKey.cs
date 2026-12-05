using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shopera.Infrastructure.Migrations;

public partial class AddCheckoutIdempotencyKey : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CheckoutRequestKey",
            table: "Orders",
            type: "nvarchar(128)",
            maxLength: 128,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Orders_UserId_CheckoutRequestKey",
            table: "Orders",
            columns: new[] { "UserId", "CheckoutRequestKey" },
            unique: true,
            filter: "[CheckoutRequestKey] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Orders_UserId_CheckoutRequestKey",
            table: "Orders");

        migrationBuilder.DropColumn(
            name: "CheckoutRequestKey",
            table: "Orders");
    }
}
