using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigiTask.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MakeDesignationFreeText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Designation",
                table: "Employees",
                newName: "DesignationId");

            migrationBuilder.AddColumn<string>(
                name: "Designation",
                table: "Employees",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(
                """
                UPDATE `Employees`
                SET `Designation` = CASE
                    WHEN NULLIF(TRIM(`DesignationName`), '') IS NOT NULL THEN TRIM(`DesignationName`)
                    WHEN `DesignationId` = 1 THEN 'Senior Software Developer'
                    WHEN `DesignationId` = 2 THEN 'Software Developer'
                    WHEN `DesignationId` = 3 THEN 'QA Tester'
                    WHEN `DesignationId` = 4 THEN 'UI/UX Designer'
                    WHEN `DesignationId` = 5 THEN 'Graphic Designer'
                    WHEN `DesignationId` = 6 THEN 'Video Editor'
                    WHEN `DesignationId` = 7 THEN 'Social Media Manager'
                    WHEN `DesignationId` = 8 THEN 'Executive'
                    WHEN `DesignationId` = 9 THEN 'Business Development Manager'
                    WHEN `DesignationId` = 10 THEN 'Business Executive'
                    WHEN `DesignationId` = 11 THEN 'Telecaller'
                    WHEN `DesignationId` = 12 THEN 'Accountant'
                    ELSE CAST(`DesignationId` AS CHAR)
                END;
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Designation",
                table: "Employees",
                type: "varchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(100)",
                oldMaxLength: 100,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.DropColumn(
                name: "DesignationId",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "DesignationName",
                table: "Employees");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Designation",
                table: "Employees",
                newName: "DesignationText");

            migrationBuilder.AddColumn<int>(
                name: "Designation",
                table: "Employees",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DesignationName",
                table: "Employees",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.Sql(
                """
                UPDATE `Employees`
                SET `Designation` = CASE LOWER(TRIM(`DesignationText`))
                    WHEN 'senior software developer' THEN 1
                    WHEN 'software developer' THEN 2
                    WHEN 'qa tester' THEN 3
                    WHEN 'ui/ux designer' THEN 4
                    WHEN 'graphic designer' THEN 5
                    WHEN 'video editor' THEN 6
                    WHEN 'social media manager' THEN 7
                    WHEN 'executive' THEN 8
                    WHEN 'business development manager' THEN 9
                    WHEN 'business executive' THEN 10
                    WHEN 'telecaller' THEN 11
                    WHEN 'accountant' THEN 12
                    ELSE 8
                END,
                `DesignationName` = CASE
                    WHEN LOWER(TRIM(`DesignationText`)) IN (
                        'senior software developer', 'software developer', 'qa tester',
                        'ui/ux designer', 'graphic designer', 'video editor',
                        'social media manager', 'executive', 'business development manager',
                        'business executive', 'telecaller', 'accountant'
                    ) THEN NULL
                    ELSE TRIM(`DesignationText`)
                END;
                """);

            migrationBuilder.AlterColumn<int>(
                name: "Designation",
                table: "Employees",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "DesignationText",
                table: "Employees");
        }
    }
}
