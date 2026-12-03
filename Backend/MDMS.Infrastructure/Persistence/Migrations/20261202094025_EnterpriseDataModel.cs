using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.Persistence.Migrations
{
    public partial class EnterpriseDataModel : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Zones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ZoneCode = table.Column<string>(
                        type: "character varying(32)",
                        maxLength: 32,
                        nullable: false),
                    Name = table.Column<string>(
                        type: "character varying(120)",
                        maxLength: 120,
                        nullable: false),
                    Location = table.Column<string>(
                        type: "character varying(160)",
                        maxLength: 160,
                        nullable: true),
                    Pincode = table.Column<string>(
                        type: "character varying(16)",
                        maxLength: 16,
                        nullable: true),
                    Description = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: true),
                    AssignedAdminId = table.Column<Guid>(
                        type: "uuid",
                        nullable: true),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zones", zone => zone.Id);
                    table.ForeignKey(
                        name: "FK_Zones_AspNetUsers_AssignedAdminId",
                        column: zone => zone.AssignedAdminId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreatedAt",
                table: "AspNetUsers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ZoneId",
                table: "AspNetUsers",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ZoneId",
                table: "CustomerAccounts",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "Meters",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "InstalledOn",
                table: "Meters",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "Meters",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Tariff",
                table: "Meters",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.Sql(
                """
                UPDATE "Meters"
                SET "Status" = CASE
                    WHEN "IsActive" THEN 'Active'
                    ELSE 'Deactivated'
                END
                WHERE "Status" IS NULL;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Meters",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "Alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AlertCode = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false),
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    MeterId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: false),
                    Message = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false),
                    Severity = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alerts", alert => alert.Id);
                    table.ForeignKey(
                        name: "FK_Alerts_Meters_MeterId",
                        column: alert => alert.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Alerts_Zones_ZoneId",
                        column: alert => alert.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LogCode = table.Column<string>(
                        type: "character varying(64)",
                        maxLength: 64,
                        nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserDisplayName = table.Column<string>(
                        type: "character varying(150)",
                        maxLength: 150,
                        nullable: false),
                    Action = table.Column<string>(
                        type: "character varying(120)",
                        maxLength: 120,
                        nullable: false),
                    Resource = table.Column<string>(
                        type: "character varying(160)",
                        maxLength: 160,
                        nullable: false),
                    Status = table.Column<string>(
                        type: "character varying(20)",
                        maxLength: 20,
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", log => log.Id);
                    table.ForeignKey(
                        name: "FK_AuditLogs_AspNetUsers_UserId",
                        column: log => log.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "EnterpriseSettings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MeterReadingsRetentionMonths = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    BillsRetentionYears = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    AutoLogoutMinutes = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    AuditLogRetentionDays = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    TimeZone = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: false),
                    DefaultLanguage = table.Column<string>(
                        type: "character varying(16)",
                        maxLength: 16,
                        nullable: false),
                    Currency = table.Column<string>(
                        type: "character varying(3)",
                        maxLength: 3,
                        nullable: false),
                    EmailNotificationsEnabled = table.Column<bool>(
                        type: "boolean",
                        nullable: false),
                    SmsNotificationsEnabled = table.Column<bool>(
                        type: "boolean",
                        nullable: false),
                    PushNotificationsEnabled = table.Column<bool>(
                        type: "boolean",
                        nullable: false),
                    CriticalAlertsOnly = table.Column<bool>(
                        type: "boolean",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnterpriseSettings", settings => settings.Id);
                });

            migrationBuilder.CreateTable(
                name: "Notifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(
                        type: "character varying(80)",
                        maxLength: 80,
                        nullable: false),
                    Message = table.Column<string>(
                        type: "character varying(500)",
                        maxLength: 500,
                        nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(
                        type: "timestamp with time zone",
                        nullable: false,
                        defaultValueSql: "CURRENT_TIMESTAMP"),
                    IsRead = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notifications", notification => notification.Id);
                    table.ForeignKey(
                        name: "FK_Notifications_AspNetUsers_UserId",
                        column: notification => notification.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserNotificationPreferences",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmailEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    SmsEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    PushEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CriticalAlertsOnly = table.Column<bool>(
                        type: "boolean",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey(
                        "PK_UserNotificationPreferences",
                        preference => preference.UserId);
                    table.ForeignKey(
                        name: "FK_UserNotificationPreferences_AspNetUsers_UserId",
                        column: preference => preference.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ZoneSettings",
                columns: table => new
                {
                    ZoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    HighConsumptionThresholdKwh = table.Column<decimal>(
                        type: "numeric(14,3)",
                        precision: 14,
                        scale: 3,
                        nullable: false),
                    LowConsumptionThresholdKwh = table.Column<decimal>(
                        type: "numeric(14,3)",
                        precision: 14,
                        scale: 3,
                        nullable: false),
                    AbnormalReadingFrequencyMinutes = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    InactiveMeterDurationHours = table.Column<int>(
                        type: "integer",
                        nullable: false),
                    EmailNotificationsEnabled = table.Column<bool>(
                        type: "boolean",
                        nullable: false),
                    SmsNotificationsEnabled = table.Column<bool>(
                        type: "boolean",
                        nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ZoneSettings", settings => settings.ZoneId);
                    table.ForeignKey(
                        name: "FK_ZoneSettings_Zones_ZoneId",
                        column: settings => settings.ZoneId,
                        principalTable: "Zones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_ZoneId",
                table: "AspNetUsers",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_AlertCode",
                table: "Alerts",
                column: "AlertCode",
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_Alerts_MeterId",
                table: "Alerts",
                column: "MeterId");
            migrationBuilder.CreateIndex(
                name: "IX_Alerts_Severity_Status",
                table: "Alerts",
                columns: new[] { "Severity", "Status" });
            migrationBuilder.CreateIndex(
                name: "IX_Alerts_ZoneId_CreatedAt",
                table: "Alerts",
                columns: new[] { "ZoneId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_LogCode",
                table: "AuditLogs",
                column: "LogCode",
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");
            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId_Status_Timestamp",
                table: "AuditLogs",
                columns: new[] { "UserId", "Status", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_CustomerAccounts_ZoneId",
                table: "CustomerAccounts",
                column: "ZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_UserId_IsRead_CreatedAt",
                table: "Notifications",
                columns: new[] { "UserId", "IsRead", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Zones_AssignedAdminId",
                table: "Zones",
                column: "AssignedAdminId",
                unique: true);
            migrationBuilder.CreateIndex(
                name: "IX_Zones_ZoneCode",
                table: "Zones",
                column: "ZoneCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Zones_ZoneId",
                table: "AspNetUsers",
                column: "ZoneId",
                principalTable: "Zones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddForeignKey(
                name: "FK_CustomerAccounts_Zones_ZoneId",
                table: "CustomerAccounts",
                column: "ZoneId",
                principalTable: "Zones",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Zones_ZoneId",
                table: "AspNetUsers");
            migrationBuilder.DropForeignKey(
                name: "FK_CustomerAccounts_Zones_ZoneId",
                table: "CustomerAccounts");

            migrationBuilder.DropTable(name: "Alerts");
            migrationBuilder.DropTable(name: "AuditLogs");
            migrationBuilder.DropTable(name: "EnterpriseSettings");
            migrationBuilder.DropTable(name: "Notifications");
            migrationBuilder.DropTable(name: "UserNotificationPreferences");
            migrationBuilder.DropTable(name: "ZoneSettings");
            migrationBuilder.DropTable(name: "Zones");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_ZoneId",
                table: "AspNetUsers");
            migrationBuilder.DropIndex(
                name: "IX_CustomerAccounts_ZoneId",
                table: "CustomerAccounts");

            migrationBuilder.DropColumn(name: "CreatedAt", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "ZoneId", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "ZoneId", table: "CustomerAccounts");
            migrationBuilder.DropColumn(name: "Address", table: "Meters");
            migrationBuilder.DropColumn(name: "InstalledOn", table: "Meters");
            migrationBuilder.DropColumn(name: "Status", table: "Meters");
            migrationBuilder.DropColumn(name: "Tariff", table: "Meters");
        }
    }
}
