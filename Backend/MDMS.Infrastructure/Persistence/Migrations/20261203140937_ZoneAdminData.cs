using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ZoneAdminData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Meters_CustomerAccounts_CustomerAccountId",
                table: "Meters");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerAccountId",
                table: "Meters",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "CustomerEmail",
                table: "Meters",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "CustomerName",
                table: "Meters",
                type: "character varying(160)",
                maxLength: 160,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "LastReadingKwh",
                table: "Meters",
                type: "numeric(14,3)",
                precision: 14,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastSyncAt",
                table: "Meters",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MeterType",
                table: "Meters",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "MonthlyUsageKwh",
                table: "Meters",
                type: "numeric(14,3)",
                precision: 14,
                scale: 3,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "ServiceAddress",
                table: "Meters",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TariffPlan",
                table: "Meters",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "ZoneId",
                table: "Meters",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Signal",
                table: "MeterReadings",
                type: "character varying(24)",
                maxLength: 24,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "AdministratorUserId",
                table: "Zones",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AlertThreshold",
                table: "Zones",
                type: "integer",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Zones",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EmailAlerts",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "MaintenanceWindow",
                table: "Zones",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "02:00–04:00");

            migrationBuilder.AddColumn<string>(
                name: "Region",
                table: "Zones",
                type: "character varying(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SyncInterval",
                table: "Zones",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "15 minutes");

            migrationBuilder.AddColumn<bool>(
                name: "SmsAlerts",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "WeeklyReport",
                table: "Zones",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.Sql(
                """
                UPDATE "Zones"
                SET "Code" = "ZoneCode",
                    "Region" = COALESCE("Location", ''),
                    "AdministratorUserId" = "AssignedAdminId";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Code",
                table: "Zones",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Region",
                table: "Zones",
                type: "character varying(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(160)",
                oldMaxLength: 160,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Zones",
                type: "character varying(160)",
                maxLength: 160,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(120)",
                oldMaxLength: 120);

            migrationBuilder.AddForeignKey(
                name: "FK_Zones_AspNetUsers_AdministratorUserId",
                table: "Zones",
                column: "AdministratorUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateTable(
                name: "ZoneAlerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Detail = table.Column<string>(type: "character varying(1200)", maxLength: 1200, nullable: false),
                    MeterNumber = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Location = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Severity = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneAlerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZoneAlerts_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ZoneMeterOperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    MeterId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneMeterOperations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZoneMeterOperations_Meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ZoneMeterOperations_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ZoneServiceAreas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneServiceAreas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZoneServiceAreas_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ZoneTeamMembers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Role = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    LastActiveAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    JoinedOn = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneTeamMembers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ZoneTeamMembers_AspNetUsers_ApplicationUserId",
                        column: x => x.ApplicationUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ZoneTeamMembers_Zones_ZoneId",
                        column: x => x.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Meters_ZoneId",
                table: "Meters",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_ZoneAlerts_ZoneId_Status",
                table: "ZoneAlerts",
                columns: new[] { "ZoneId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ZoneMeterOperations_MeterId",
                table: "ZoneMeterOperations",
                column: "MeterId");

            migrationBuilder.CreateIndex(
                name: "IX_ZoneMeterOperations_ZoneId_CreatedAt",
                table: "ZoneMeterOperations",
                columns: new[] { "ZoneId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Zones_AdministratorUserId",
                table: "Zones",
                column: "AdministratorUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zones_Code",
                table: "Zones",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ZoneServiceAreas_ZoneId_Name",
                table: "ZoneServiceAreas",
                columns: new[] { "ZoneId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ZoneTeamMembers_ApplicationUserId",
                table: "ZoneTeamMembers",
                column: "ApplicationUserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ZoneTeamMembers_ZoneId_Email",
                table: "ZoneTeamMembers",
                columns: new[] { "ZoneId", "Email" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Meters_CustomerAccounts_CustomerAccountId",
                table: "Meters",
                column: "CustomerAccountId",
                principalTable: "CustomerAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Meters_Zones_ZoneId",
                table: "Meters",
                column: "ZoneId",
                principalTable: "Zones",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Meters_CustomerAccounts_CustomerAccountId",
                table: "Meters");

            migrationBuilder.DropForeignKey(
                name: "FK_Meters_Zones_ZoneId",
                table: "Meters");

            migrationBuilder.DropTable(
                name: "ZoneAlerts");

            migrationBuilder.DropTable(
                name: "ZoneMeterOperations");

            migrationBuilder.DropTable(
                name: "ZoneServiceAreas");

            migrationBuilder.DropTable(
                name: "ZoneTeamMembers");

            migrationBuilder.DropIndex(
                name: "IX_Meters_ZoneId",
                table: "Meters");

            migrationBuilder.DropIndex(
                name: "IX_Zones_AdministratorUserId",
                table: "Zones");

            migrationBuilder.DropIndex(
                name: "IX_Zones_Code",
                table: "Zones");

            migrationBuilder.DropForeignKey(
                name: "FK_Zones_AspNetUsers_AdministratorUserId",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "CustomerEmail",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "CustomerName",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "LastReadingKwh",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "LastSyncAt",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "MeterType",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "MonthlyUsageKwh",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "ServiceAddress",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "TariffPlan",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "ZoneId",
                table: "Meters");

            migrationBuilder.DropColumn(
                name: "AdministratorUserId",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "AlertThreshold",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "EmailAlerts",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "MaintenanceWindow",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "Region",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "SyncInterval",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "SmsAlerts",
                table: "Zones");

            migrationBuilder.DropColumn(
                name: "WeeklyReport",
                table: "Zones");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Zones",
                type: "character varying(120)",
                maxLength: 120,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(160)",
                oldMaxLength: 160);
            migrationBuilder.DropColumn(
                name: "Signal",
                table: "MeterReadings");

            migrationBuilder.AlterColumn<Guid>(
                name: "CustomerAccountId",
                table: "Meters",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Meters_CustomerAccounts_CustomerAccountId",
                table: "Meters",
                column: "CustomerAccountId",
                principalTable: "CustomerAccounts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
