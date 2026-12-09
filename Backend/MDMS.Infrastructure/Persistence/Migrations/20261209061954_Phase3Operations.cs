using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Phase3Operations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bills_CustomerAccountId_BillingMonth",
                table: "Bills");

            migrationBuilder.AddColumn<decimal>(
                name: "ConsumptionKwh",
                table: "Bills",
                type: "numeric(16,4)",
                precision: 16,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MeterId",
                table: "Bills",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeterNumber",
                table: "Bills",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "BulkCommandRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BulkCommandRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConsumptionAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: true),
                    MeterNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ConsumptionKwh = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    ThresholdKwh = table.Column<decimal>(type: "numeric(16,4)", precision: 16, scale: 4, nullable: false),
                    Period = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConsumptionAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConsumptionAlerts_CustomerAccounts_CustomerAccountId",
                        column: x => x.CustomerAccountId,
                        principalTable: "CustomerAccounts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MeterCommands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BulkCommandRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MeterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Result = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MeterCommands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MeterCommands_BulkCommandRequests_BulkCommandRequestId",
                        column: x => x.BulkCommandRequestId,
                        principalTable: "BulkCommandRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MeterCommands_Meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Bills_CustomerAccountId_BillingMonth",
                table: "Bills",
                columns: new[] { "CustomerAccountId", "BillingMonth" },
                unique: true,
                filter: "\"MeterId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_MeterId_BillingMonth",
                table: "Bills",
                columns: new[] { "MeterId", "BillingMonth" },
                unique: true,
                filter: "\"MeterId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BulkCommandRequests_CreatedAt",
                table: "BulkCommandRequests",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_ConsumptionAlerts_CustomerAccountId_CreatedAt",
                table: "ConsumptionAlerts",
                columns: new[] { "CustomerAccountId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ConsumptionAlerts_ZoneId_CreatedAt",
                table: "ConsumptionAlerts",
                columns: new[] { "ZoneId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MeterCommands_BulkCommandRequestId_MeterId",
                table: "MeterCommands",
                columns: new[] { "BulkCommandRequestId", "MeterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MeterCommands_MeterId",
                table: "MeterCommands",
                column: "MeterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConsumptionAlerts");

            migrationBuilder.DropTable(
                name: "MeterCommands");

            migrationBuilder.DropTable(
                name: "BulkCommandRequests");

            migrationBuilder.DropIndex(
                name: "IX_Bills_CustomerAccountId_BillingMonth",
                table: "Bills");

            migrationBuilder.DropIndex(
                name: "IX_Bills_MeterId_BillingMonth",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "ConsumptionKwh",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "MeterId",
                table: "Bills");

            migrationBuilder.DropColumn(
                name: "MeterNumber",
                table: "Bills");

            migrationBuilder.CreateIndex(
                name: "IX_Bills_CustomerAccountId_BillingMonth",
                table: "Bills",
                columns: new[] { "CustomerAccountId", "BillingMonth" },
                unique: true);
        }
    }
}
