using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigiTask.Infrastructure.Migrations
{
    public partial class AddSubTaskDeadlineHasTime : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DeadlineHasTime",
                table: "SubTasks",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeadlineHasTime",
                table: "SubTasks");
        }
    }
}
