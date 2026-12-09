using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.Persistence.Migrations
{
    public partial class EnterpriseDataModel : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                CREATE TABLE IF NOT EXISTS "Zones" (
                    "Id" uuid NOT NULL,
                    "ZoneCode" character varying(32) NOT NULL,
                    "Name" character varying(120) NOT NULL,
                    "Location" character varying(160),
                    "Pincode" character varying(16),
                    "Description" character varying(500),
                    "AssignedAdminId" uuid,
                    "Status" character varying(20) NOT NULL,
                    "CreatedAt" timestamp with time zone NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    CONSTRAINT "PK_Zones" PRIMARY KEY ("Id")
                );

                ALTER TABLE "Zones"
                    ADD COLUMN IF NOT EXISTS "ZoneCode" character varying(32),
                    ADD COLUMN IF NOT EXISTS "Location" character varying(160),
                    ADD COLUMN IF NOT EXISTS "Pincode" character varying(16),
                    ADD COLUMN IF NOT EXISTS "Description" character varying(500),
                    ADD COLUMN IF NOT EXISTS "AssignedAdminId" uuid,
                    ADD COLUMN IF NOT EXISTS "Status" character varying(20),
                    ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone;

                UPDATE "Zones" AS zone
                SET "ZoneCode" = COALESCE(
                        NULLIF(zone."ZoneCode", ''),
                        CASE
                            WHEN length(COALESCE(to_jsonb(zone)->>'Code', '')) BETWEEN 1 AND 32
                                THEN to_jsonb(zone)->>'Code'
                            ELSE 'LEGACY-' || substring(
                                replace(zone."Id"::text, '-', '') FROM 1 FOR 25)
                        END),
                    "Location" = COALESCE(
                        zone."Location",
                        NULLIF(to_jsonb(zone)->>'Region', '')),
                    "AssignedAdminId" = COALESCE(
                        zone."AssignedAdminId",
                        NULLIF(to_jsonb(zone)->>'AdministratorUserId', '')::uuid),
                    "Status" = COALESCE(NULLIF(zone."Status", ''), 'Active'),
                    "CreatedAt" = COALESCE(zone."CreatedAt", CURRENT_TIMESTAMP)
                WHERE zone."ZoneCode" IS NULL
                   OR zone."ZoneCode" = ''
                   OR zone."Status" IS NULL
                   OR zone."Status" = ''
                   OR zone."CreatedAt" IS NULL
                   OR (zone."Location" IS NULL AND to_jsonb(zone)->>'Region' IS NOT NULL)
                   OR (zone."AssignedAdminId" IS NULL
                       AND to_jsonb(zone)->>'AdministratorUserId' IS NOT NULL);

                ALTER TABLE "Zones"
                    ALTER COLUMN "ZoneCode" SET NOT NULL,
                    ALTER COLUMN "Status" SET NOT NULL,
                    ALTER COLUMN "CreatedAt" SET DEFAULT CURRENT_TIMESTAMP,
                    ALTER COLUMN "CreatedAt" SET NOT NULL;
                """);

            migrationBuilder.Sql(
                """
                ALTER TABLE "AspNetUsers"
                    ADD COLUMN IF NOT EXISTS "CreatedAt" timestamp with time zone,
                    ADD COLUMN IF NOT EXISTS "ZoneId" uuid;

                """);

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

            migrationBuilder.Sql(
                """
                CREATE INDEX IF NOT EXISTS "IX_AspNetUsers_ZoneId"
                    ON "AspNetUsers" ("ZoneId");
                """);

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

            migrationBuilder.Sql(
                """
                DO $migration$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_constraint
                        WHERE conname = 'FK_Zones_AspNetUsers_AssignedAdminId'
                          AND conrelid = '"Zones"'::regclass
                    ) THEN
                        ALTER TABLE "Zones"
                            ADD CONSTRAINT "FK_Zones_AspNetUsers_AssignedAdminId"
                            FOREIGN KEY ("AssignedAdminId")
                            REFERENCES "AspNetUsers" ("Id")
                            ON DELETE RESTRICT;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_constraint
                        WHERE conname = 'FK_AspNetUsers_Zones_ZoneId'
                          AND conrelid = '"AspNetUsers"'::regclass
                    ) THEN
                        ALTER TABLE "AspNetUsers"
                            ADD CONSTRAINT "FK_AspNetUsers_Zones_ZoneId"
                            FOREIGN KEY ("ZoneId")
                            REFERENCES "Zones" ("Id")
                            ON DELETE RESTRICT;
                    END IF;


                END
                $migration$;
                """);
            LinkEndUserTables(migrationBuilder);
        }

        internal static void LinkEndUserTables(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DO $migration$
                BEGIN
                    IF to_regclass('"CustomerAccounts"') IS NULL OR to_regclass('"Meters"') IS NULL THEN
                        RETURN;
                    END IF;
                    ALTER TABLE "CustomerAccounts"
                        ADD COLUMN IF NOT EXISTS "ZoneId" uuid;

                    ALTER TABLE "Meters"
                        ADD COLUMN IF NOT EXISTS "Address" character varying(250),
                        ADD COLUMN IF NOT EXISTS "InstalledOn" date,
                        ADD COLUMN IF NOT EXISTS "Status" character varying(20),
                        ADD COLUMN IF NOT EXISTS "Tariff" character varying(60);

                    UPDATE "Meters"
                    SET "Status" = CASE
                        WHEN "IsActive" THEN 'Active'
                        ELSE 'Deactivated'
                    END
                    WHERE "Status" IS NULL;

                    ALTER TABLE "Meters"
                        ALTER COLUMN "Status" TYPE character varying(20)
                            USING "Status"::character varying(20),
                        ALTER COLUMN "Status" SET NOT NULL;

                    WITH meter_zones AS (
                        SELECT "CustomerAccountId",
                               (array_agg(DISTINCT NULLIF(to_jsonb(meter)->>'ZoneId', '')::uuid))[1] AS "ZoneId"
                        FROM "Meters" AS meter
                        WHERE "CustomerAccountId" IS NOT NULL
                          AND NULLIF(to_jsonb(meter)->>'ZoneId', '') IS NOT NULL
                        GROUP BY "CustomerAccountId"
                        HAVING count(DISTINCT NULLIF(to_jsonb(meter)->>'ZoneId', '')::uuid) = 1
                    )
                    UPDATE "CustomerAccounts" AS account
                    SET "ZoneId" = meter_zones."ZoneId"
                    FROM meter_zones
                    WHERE account."Id" = meter_zones."CustomerAccountId"
                      AND account."ZoneId" IS NULL;

                    UPDATE "CustomerAccounts" AS account
                    SET "ZoneId" = (
                        SELECT zone."Id"
                        FROM "Zones" AS zone
                        WHERE lower(btrim(account."ZoneName")) IN (
                            lower(btrim(zone."Name")),
                            lower(btrim(zone."ZoneCode")),
                            lower(btrim(COALESCE(to_jsonb(zone)->>'Code', ''))),
                            lower(btrim(COALESCE(to_jsonb(zone)->>'Region', ''))),
                            lower(btrim(COALESCE(zone."Location", ''))))
                        ORDER BY zone."Id"
                        LIMIT 1)
                    WHERE account."ZoneId" IS NULL
                      AND (
                        SELECT count(*)
                        FROM "Zones" AS zone
                        WHERE lower(btrim(account."ZoneName")) IN (
                            lower(btrim(zone."Name")),
                            lower(btrim(zone."ZoneCode")),
                            lower(btrim(COALESCE(to_jsonb(zone)->>'Code', ''))),
                            lower(btrim(COALESCE(to_jsonb(zone)->>'Region', ''))),
                            lower(btrim(COALESCE(zone."Location", ''))))
                      ) = 1;

                    UPDATE "AspNetUsers" AS app_user
                    SET "ZoneId" = zone."Id"
                    FROM "Zones" AS zone
                    WHERE app_user."ZoneId" IS NULL
                      AND zone."AssignedAdminId" = app_user."Id";

                    UPDATE "AspNetUsers" AS app_user
                    SET "ZoneId" = account."ZoneId"
                    FROM "CustomerAccounts" AS account
                    WHERE app_user."ZoneId" IS NULL
                      AND account."ApplicationUserId" = app_user."Id"
                      AND account."ZoneId" IS NOT NULL;

                    CREATE INDEX IF NOT EXISTS "IX_CustomerAccounts_ZoneId" ON "CustomerAccounts" ("ZoneId");

                    IF NOT EXISTS (
                        SELECT 1
                        FROM pg_constraint
                        WHERE conname = 'FK_CustomerAccounts_Zones_ZoneId'
                          AND conrelid = '"CustomerAccounts"'::regclass
                    ) THEN
                        ALTER TABLE "CustomerAccounts"
                            ADD CONSTRAINT "FK_CustomerAccounts_Zones_ZoneId"
                            FOREIGN KEY ("ZoneId")
                            REFERENCES "Zones" ("Id")
                            ON DELETE RESTRICT;
                    END IF;

                    IF NOT EXISTS (
                        SELECT 1 FROM pg_constraint
                        WHERE conname = 'FK_Alerts_Meters_MeterId' AND conrelid = '"Alerts"'::regclass
                    ) THEN
                        ALTER TABLE "Alerts" ADD CONSTRAINT "FK_Alerts_Meters_MeterId"
                            FOREIGN KEY ("MeterId") REFERENCES "Meters" ("Id") ON DELETE RESTRICT;
                    END IF;
                END
                $migration$;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Zones_ZoneId",
                table: "AspNetUsers");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "CustomerAccounts" DROP CONSTRAINT IF EXISTS "FK_CustomerAccounts_Zones_ZoneId";""");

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
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_CustomerAccounts_ZoneId";""");

            migrationBuilder.DropColumn(name: "CreatedAt", table: "AspNetUsers");
            migrationBuilder.DropColumn(name: "ZoneId", table: "AspNetUsers");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "CustomerAccounts" DROP COLUMN IF EXISTS "ZoneId";""");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "Meters" DROP COLUMN IF EXISTS "Address";""");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "Meters" DROP COLUMN IF EXISTS "InstalledOn";""");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "Meters" DROP COLUMN IF EXISTS "Status";""");
            migrationBuilder.Sql("""ALTER TABLE IF EXISTS "Meters" DROP COLUMN IF EXISTS "Tariff";""");
        }
    }
}
