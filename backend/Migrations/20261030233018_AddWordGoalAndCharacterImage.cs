using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace writing_app.Backend.Migrations
{
    /// <inheritdoc />
    public partial class AddWordGoalAndCharacterImage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "WordGoal",
                table: "Projects",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImagePath",
                table: "Characters",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "WordGoal",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "ImagePath",
                table: "Characters");
        }
    }
}
