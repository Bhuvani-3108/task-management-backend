using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigiTask.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddColumnIfMissing(
                migrationBuilder,
                "ClearedAt",
                "datetime(6) NULL");

            AddColumnIfMissing(
                migrationBuilder,
                "IsCleared",
                "tinyint(1) NOT NULL DEFAULT 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DropColumnIfPresent(migrationBuilder, "ClearedAt");
            DropColumnIfPresent(migrationBuilder, "IsCleared");
        }

        private static void AddColumnIfMissing(
            MigrationBuilder migrationBuilder,
            string columnName,
            string columnDefinition)
        {
            ExecuteColumnCommand(
                migrationBuilder,
                columnName,
                shouldExist: false,
                $"ALTER TABLE `Notifications` ADD COLUMN `{columnName}` {columnDefinition}");
        }

        private static void DropColumnIfPresent(
            MigrationBuilder migrationBuilder,
            string columnName)
        {
            ExecuteColumnCommand(
                migrationBuilder,
                columnName,
                shouldExist: true,
                $"ALTER TABLE `Notifications` DROP COLUMN `{columnName}`");
        }

        private static void ExecuteColumnCommand(
            MigrationBuilder migrationBuilder,
            string columnName,
            bool shouldExist,
            string command)
        {
            var existenceCheck = shouldExist ? "EXISTS" : "NOT EXISTS";
            var escapedCommand = command.Replace("'", "''");

            migrationBuilder.Sql(
                $"SET @migrationSql = IF({existenceCheck} (SELECT 1 FROM information_schema.columns WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Notifications' AND COLUMN_NAME = '{columnName}'), '{escapedCommand}', 'DO 0');");
            migrationBuilder.Sql("PREPARE migration_command FROM @migrationSql;");
            migrationBuilder.Sql("EXECUTE migration_command;");
            migrationBuilder.Sql("DEALLOCATE PREPARE migration_command;");
        }
    }
}
