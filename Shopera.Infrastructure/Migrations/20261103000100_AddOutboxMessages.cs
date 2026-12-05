using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shopera.Infrastructure.Persistence;

#nullable disable

namespace Shopera.Infrastructure.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261103000100_AddOutboxMessages")]
public sealed partial class AddOutboxMessages : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                AvailableOnUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ProcessedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                DeadLetteredOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                LockedUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                LockId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RetryCount = table.Column<int>(type: "int", nullable: false),
                LastError = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMessages", x => x.Id);
                table.CheckConstraint("CK_OutboxMessages_RetryCount_NonNegative", "[RetryCount] >= 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_Processing",
            table: "OutboxMessages",
            columns: new[] { "ProcessedOnUtc", "DeadLetteredOnUtc", "AvailableOnUtc", "LockedUntilUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_LockId",
            table: "OutboxMessages",
            column: "LockId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "OutboxMessages");
    }
}
